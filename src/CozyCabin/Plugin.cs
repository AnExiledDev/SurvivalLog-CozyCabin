using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using HarmonyLib;
using CozyCabin.Adapters;
using CozyCabin.Core;

namespace CozyCabin;

[BepInPlugin(Guid, "Cozy Cabin", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.cozycabin";
    private const string Version = "0.3.0";

    /// <summary>Exiled's Toolkit: applies each setting as soon as it changes, and reads the game's singletons safely.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.55.0";

    public override void Load()
    {
        _uninstallPrep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove Cozy Cabin, then load your save. Every package from this mod becomes the package of a regular piece of furniture, in your bags, in storage, on the floor and anywhere else in the save: a Heating Stove for the Stone Fireplace, an Electric Heater for the Wall Heater, a Sofa for the Rocking Chair and the Log Sofa, and a Yoga Mat for the Fur Rug. The shops also stop selling this mod's furniture. Furniture you have placed or packed up is always saved as those regular pieces, so it is already safe. Then save the game, quit, and remove CozyCabin.dll. LogOutput.log lists what was changed. Turning this off again does not change the packages back.\n" +
            "移除木屋暖居模组之前请先打开此项，然后读取存档。背包、储物、地上以及存档里其他地方的本模组包裹都会变成普通家具的包裹：石砌壁炉变成暖炉，壁挂电暖器变成电暖器，摇椅和原木沙发变成沙发，毛皮地毯变成瑜伽垫。商店也不再出售本模组的家具。已摆放和已打包的家具本来就按这些普通家具保存，不受影响。然后存档、退出游戏，再删除 CozyCabin.dll。改了哪些东西写在 LogOutput.log 里。再关掉此项，包裹也不会变回来。");

        _returnPercent = Config.Bind("Dismantle", "ReturnPercent", MaterialList.DefaultReturnPercent, new ConfigDescription(
            "How much of its materials a piece gives back when you take it down, as a percent of its recipe. 50 is about half, like other furniture in the game. 0 gives nothing back and 100 gives back everything. The total is rounded down, but it is always at least one item unless this is 0. A piece whose Returns list is filled in gives back that list instead.\n" +
            "拆除本模组的家具时返还多少材料，按配方的百分比计。50 约为一半，和普通家具一样。0 什么都不返还，100 全部返还。总数向下取整，但只要不是 0，至少返还一件。填了 Returns 清单的家具按清单返还。",
            new AcceptableValueRange<int>(0, 100)));
        foreach (var kind in PieceRows.All) BindSettings(kind);

        // The Mod Manager asks right after it writes a value, before the live watch has copied it over, so read the
        // config itself.
        ModManagerAnswers.Settings = () => PieceRows.All.Select(kind => _reads[kind]()).ToList();
        LiveSettings.Watch(_uninstallPrep, isOn =>
        {
            UninstallPrep.Set(isOn);
            if (isOn) Log.LogInfo("Uninstall prep is on: load a save to turn the mod's packages into stock ones");
        });

        var tables = new PieceTables(message => Log.LogInfo(message));
        var hooks = new PatchKit(new Harmony(Guid), Warn);

        SavePatches.Apply(hooks);
        TableWakes.Apply(hooks);
        ShopStock.Apply(hooks);
        UninstallPrep.Apply(hooks);
        OffPieces.Apply(hooks);
        PieceModel.Apply(hooks, message => Log.LogInfo(message));
        PieceRigs.Apply(hooks, message => Log.LogError(message));

        PieceTicker.Log = message => Log.LogError(message);
        UninstallPrep.Log = message => Log.LogInfo(message);
        OffPieces.Log = message => Log.LogInfo(message);

        var iconPlaced = false;

        PieceTicker.Check = now =>
        {
            // The icons' folder is only known once the game runs.
            if (!iconPlaced)
            {
                iconPlaced = true;
                PieceIcon.Place();
            }

            PieceIcon.Report(message => Log.LogInfo(message));
            PieceRigs.Animate();
            tables.Tick(now);
            UninstallPrep.Tick();
        };
        AddComponent<PieceTicker>();
        Log.LogInfo($"Cozy Cabin {Version} loaded");
    }

    /// <summary>A hook that could not be placed is an error, so the Mod Manager can show the mod may need an update.</summary>
    private void Warn(string message)
    {
        if (HookFailure.Is(message)) Log.LogError(message);
        else Log.LogWarning(message);
    }

    /// <summary>One section of settings per piece. Every one applies live: the piece's rows are rewritten when one changes.</summary>
    private void BindSettings(PieceKind kind)
    {
        var section = kind.Section;
        var name = kind.Name;
        var chinese = kind.Title.Zh;
        var defaults = kind.Defaults;
        var listTags = new[] { "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={MaterialList.MostKinds}", $"ModManager.MaxCount={MaterialList.MostOfOne}" };

        var heat = kind.Glows
            ? Config.Bind(section, "HeatOutput", defaults.Heat, new ConfigDescription(
                $"How much the {name} warms its room while it runs. The Electric Heater and the Heating Stove give 1 and the Air Conditioner 2. Heaters in the same room add up.\n" +
                $"{chinese}运行时为所在房间升温多少。电暖器和暖炉是 1，空调是 2。同一房间的供暖效果会叠加。",
                new AcceptableValueRange<int>(0, 10)))
            : null;
        var power = kind.UsesPower
            ? Config.Bind(section, "PowerCost", defaults.PowerUse, new ConfigDescription(
                $"Power the {name} draws while it is on. The Electric Heater draws 8.\n" +
                $"{chinese}开启时的耗电量。电暖器耗电 8。",
                new AcceptableValueRange<int>(1, 50)))
            : null;
        var burn = kind.BurnsFuel
            ? Config.Bind(section, "BurnRate", defaults.BurnRate, new ConfigDescription(
                $"How fast the {name} burns fuel. The Heating Stove burns 50. At twice the number the same fuel lasts half as long.\n" +
                $"{chinese}烧燃料的速度。暖炉是 50。数值翻倍，同样的燃料只能烧一半时间。",
                new AcceptableValueRange<float>(5f, 500f)))
            : null;
        var canRelax = kind.Buttons.Any(button => !button.IsNap);
        var minutes = canRelax
            ? Config.Bind(section, "RelaxMinutes", defaults.RelaxMinutes, new ConfigDescription(
                $"How long one Relax in the {name} takes, in minutes of game time.\n" +
                $"在{chinese}上放松一次要多久，按游戏内的分钟算。",
                new AcceptableValueRange<int>(10, 240)))
            : null;
        var morale = canRelax
            ? Config.Bind(section, "RelaxMorale", defaults.RelaxMorale, new ConfigDescription(
                $"How much Morale you get when you finish a Relax in the {name}.\n" +
                $"在{chinese}上放松完增加多少心态。",
                new AcceptableValueRange<int>(0, 100)))
            : null;
        var stamina = canRelax
            ? Config.Bind(section, "RelaxStamina", defaults.RelaxStamina, new ConfigDescription(
                $"How much Stamina you get when you finish a Relax in the {name}.\n" +
                $"在{chinese}上放松完恢复多少精力。",
                new AcceptableValueRange<int>(0, 100)))
            : null;
        var perDay = canRelax
            ? Config.Bind(section, "RelaxPerDay", defaults.RelaxPerDay, new ConfigDescription(
                $"How many times a day you can Relax in a {name}. Every {name} you own shares this count. 0 means no limit.\n" +
                $"每天可以在{chinese}上放松几次。所有{chinese}共用这个次数。0 表示不限次数。",
                new AcceptableValueRange<int>(0, 20)))
            : null;
        var nap = kind.Buttons.Any(button => button.IsNap)
            ? Config.Bind(section, "NapStamina", defaults.NapStamina, new ConfigDescription(
                $"How much Stamina each half hour of a Nap on the {name} gives. The Sofa gives 6.\n" +
                $"在{chinese}上小睡时，每半小时恢复多少精力。沙发是 6。",
                new AcceptableValueRange<float>(0f, 50f)))
            : null;
        var materials = Config.Bind(section, PieceChoices.MaterialsKey, defaults.Materials, new ConfigDescription(
            $"What crafting a {name} Package takes, written as item id:count pairs split by commas. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use (an unknown item, a dye, or the same materials as another recipe) falls back to the default, and LogOutput.log says why.\n" +
            $"制作{chinese}包裹所需的材料，写成「物品id:数量」，用逗号隔开。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单（物品不存在、含有染料，或和别的配方材料相同）会改用默认值，原因写在 LogOutput.log 里。",
            null, listTags.Append($"ModManager.Makes={kind.Ids.Item}").ToArray<object>()));
        var returns = Config.Bind(section, PieceChoices.ReturnsKey, defaults.Returns, new ConfigDescription(
            $"What a {name} gives back when you take it down, written like Materials. Left blank, it gives back the share of its materials set by ReturnPercent (under Dismantle). {MaterialList.NoItems} gives nothing back. A list gives back exactly what it names, and it can name any items. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. If the list cannot be read or names an item that does not exist, the piece gives back the ReturnPercent share instead, and LogOutput.log says why.\n" +
            $"拆除{chinese}时返还的物品，写法和 Materials 一样。留空时按 Dismantle 下的 ReturnPercent 返还一部分材料。写 {MaterialList.NoItems} 什么都不返还。写清单就照清单返还，可以是任何物品。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。清单无法读取或里面有不存在的物品时，会改按 ReturnPercent 返还，原因写在 LogOutput.log 里。",
            null, listTags.Concat(new[] { "ModManager.AutoWhenBlank", $"ModManager.ReturnsOf={PieceChoices.MaterialsKey}" }).ToArray<object>()));
        var level = Config.Bind(section, "CraftLevel", defaults.CraftLevel, new ConfigDescription(
            $"The Production level you need to craft the {name}. Its recipe shows at the workbench once you reach it.\n" +
            $"制作{chinese}需要的生产等级。达到后配方就会出现在工作台。",
            new AcceptableValueRange<int>(PieceRows.LowestCraftLevel, PieceRows.TopCraftLevel)));
        var price = Config.Bind(section, "ShopPrice", defaults.ShopPrice, new ConfigDescription(
            $"What the furniture shops ask for a {name} before the disaster. {PriceNote(kind).En}\n" +
            $"灾难前家具店卖{chinese}的价格。{PriceNote(kind).Zh}",
            new AcceptableValueRange<int>(0, 9999)));
        var stock = Config.Bind(section, "ShopStock", defaults.ShopStock, new ConfigDescription(
            $"How many {name}s each furniture shop has for sale before the disaster. These are the shops that sell the Sofa and the Yoga Mat. 0 takes them off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours.\n" +
            $"灾难前每家家具店有几件{chinese}出售，也就是出售沙发和瑜伽垫的那些商店。0 表示不卖。商店已有的存货比这个数多时，会减到这个数。已经买下的不受影响。",
            new AcceptableValueRange<int>(0, 20)));

        // Uninstall prep holds the stock at 0, so the shops stop listing the piece.
        PieceSettings Read() => new(
            materials.Value, level.Value, price.Value, _uninstallPrep!.Value ? 0 : stock.Value, _returnPercent!.Value, returns.Value,
            heat?.Value ?? 0, power?.Value ?? 0, burn?.Value ?? 0f,
            minutes?.Value ?? 0, morale?.Value ?? 0, stamina?.Value ?? 0, perDay?.Value ?? 0, nap?.Value ?? 0f);

        _reads[kind] = Read;

        var watched = new ConfigEntryBase?[] { heat, power, burn, minutes, morale, stamina, perDay, nap, materials, returns, level, price, stock, _uninstallPrep, _returnPercent };

        LiveSettings.Watch(() =>
        {
            CurrentSettings.Set(kind, Read());
            TableWakes.Wake();
        }, watched.OfType<ConfigEntryBase>().ToArray());
    }

    /// <summary>A price to compare with, from the same shops.</summary>
    private static Phrase PriceNote(PieceKind kind) => kind == PieceRows.FurRug
        ? new Phrase("The Yoga Mat costs 30 there.", "瑜伽垫在那里卖 30。")
        : new Phrase("The Sofa costs 20 there.", "沙发在那里卖 20。");

    private ConfigEntry<bool>? _uninstallPrep;
    private ConfigEntry<int>? _returnPercent;
    private readonly System.Collections.Generic.Dictionary<PieceKind, System.Func<PieceSettings>> _reads = new();
}
