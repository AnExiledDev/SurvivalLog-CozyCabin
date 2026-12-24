using ExiledToolkit.Kit;

namespace CozyCabin.Core;

/// <summary>Every line the mod shows a player, in English and Chinese.</summary>
public static class Texts
{
    /// <summary>A piece's package. {0} is the piece's name.</summary>
    public static readonly Phrase Package = new("{0} Package", "{0}包裹");

    /// <summary>A coloured package. {0} is the dye's colour, {1} the piece's name.</summary>
    public static readonly Phrase DyedPackage = new("{0} {1} Package", "{0}{1}包裹");

    // The unpack lines of a package. {0} is the package's name.
    public static readonly Phrase Unpack = new("Unpack {0}", "拆封 {0}");
    public static readonly Phrase Unpacking = new("Unpacking {0}...", "拆封 {0}中…");

    /// <summary>The Relax button on a seat, and the line shown while it runs.</summary>
    public static readonly Phrase Relax = new("Relax", "放松一下");
    public static readonly Phrase Relaxing = new("Relaxing...", "放松中…");

    public static class Fireplace
    {
        public static readonly Phrase Name = new("Stone Fireplace", "石砌壁炉");

        public static readonly Phrase Description = new(
            "A big stone fireplace with a wooden mantel. It burns fuel, needs no power, and keeps a room very warm.",
            "带木质壁炉架的大石砌壁炉。烧燃料，不用电，能让房间非常暖和。");
    }

    public static class WallHeater
    {
        public static readonly Phrase Name = new("Wall Heater", "壁挂电暖器");

        public static readonly Phrase Description = new(
            "An electric heater that hangs on the wall. Heats the room and takes no floor space.",
            "挂在墙上的电暖器，能给房间供暖，又不占地面。");
    }

    public static class RockingChair
    {
        public static readonly Phrase Name = new("Rocking Chair", "摇椅");

        public static readonly Phrase Description = new(
            "A wooden rocking chair with a soft cushion. It rocks while you relax in it.",
            "铺着软垫的木摇椅，坐上去放松时会轻轻摇晃。");
    }

    public static class LogSofa
    {
        public static readonly Phrase Name = new("Log Sofa", "原木沙发");

        public static readonly Phrase Description = new(
            "A two-seat sofa built from logs, with thick cushions. Good for relaxing or a nap.",
            "用原木搭的双人沙发，坐垫很厚，适合放松或打个盹。");
    }

    public static class FurRug
    {
        public static readonly Phrase Name = new("Fur Rug", "毛皮地毯");

        public static readonly Phrase Description = new(
            "A thick, soft fur rug. You can lie down on it for a nap.",
            "又厚又软的毛皮地毯，可以躺在上面打个盹。");
    }

    /// <summary>The game's eight dye colours, as its coloured packages name them.</summary>
    public static class DyeColours
    {
        public static readonly Phrase SageGreen = new("Sage Green", "鼠尾草绿");
        public static readonly Phrase Terracotta = new("Terracotta", "陶土橙");
        public static readonly Phrase CreamYellow = new("Cream Yellow", "奶油黄");
        public static readonly Phrase DuskBlue = new("Dusk Blue", "暮蓝");
        public static readonly Phrase CherryBlossom = new("Cherry Blossom", "樱花粉");
        public static readonly Phrase OatWhite = new("Oat White", "燕麦白");
        public static readonly Phrase MistPurple = new("Mist Purple", "雾紫");
        public static readonly Phrase OchreRed = new("Ochre Red", "赭红");
    }

    /// <summary>Why a list of item id:count pairs cannot be read. Each fills a slot in a line below.</summary>
    public static class ListProblems
    {
        public static readonly Phrase Empty = new("it lists no materials", "清单里没有材料");

        /// <summary>{0} is the pair as written.</summary>
        public static readonly Phrase NotAPair = new("'{0}' is not written as item id:count", "「{0}」没有写成「物品编号:数量」");

        /// <summary>{0} is the pair as written, {1} the most of one material.</summary>
        public static readonly Phrase OutOfRange = new("'{0}' needs an item id above 0 and a count from 1 to {1}", "「{0}」的物品编号要大于 0，数量要在 1 到 {1} 之间");

        /// <summary>{0} is the item id, {1} how many the list has in all, {2} the most of one material.</summary>
        public static readonly Phrase TooManyOfOne = new("item {0} is listed {1} times, more than {2}", "物品 {0} 一共列了 {1} 个，超过了 {2} 个");

        /// <summary>{0} is how many different materials the list has, {1} the most a recipe can show.</summary>
        public static readonly Phrase TooManyKinds = new("it lists {0} different materials, more than the {1} a recipe can show", "清单里有 {0} 种材料，超过了配方能显示的 {1} 种");
    }

    /// <summary>Mod Manager's notes on a piece's Materials setting when the piece can't use the list.</summary>
    public static class MaterialsNotes
    {
        public static readonly Phrase Empty = new("The list is empty, so the piece keeps its default materials.", "材料清单是空的，这件家具会改用默认材料。");

        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so the piece keeps its default materials.", "这份清单无法读取（{0}），这件家具会改用默认材料。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so the piece keeps its default materials.", "游戏里没有物品 {0}，这件家具会改用默认材料。");

        public static readonly Phrase Dye = new(
            "A dye cannot be one of the materials: picking a color adds one when crafting, so the piece keeps its default materials.",
            "染料不能作为材料：制作时选颜色会自动加上一份。这件家具会改用默认材料。");

        /// <summary>{0} is what the other recipe makes.</summary>
        public static readonly Phrase RecipeUses = new(
            "The game's {0} recipe takes exactly these materials. Two recipes cannot take the same materials, so this piece keeps its default materials.",
            "游戏里{0}的配方用的正是这些材料。两个配方不能用完全相同的材料，这件家具会改用默认材料。");

        public static readonly Phrase SomeRecipeUses = new(
            "A recipe the game already has takes exactly these materials. Two recipes cannot take the same materials, so this piece keeps its default materials.",
            "游戏里已有配方用的正是这些材料。两个配方不能用完全相同的材料，这件家具会改用默认材料。");

        /// <summary>{0} is the other piece.</summary>
        public static readonly Phrase OtherDefault = new(
            "These are the {0}'s default materials, which it keeps in case its own list cannot be used. Two recipes cannot take the same materials, so this piece keeps its default materials.",
            "这是{0}的默认材料，要留给它备用。两个配方不能用完全相同的材料，这件家具会改用默认材料。");

        /// <summary>{0} is the other piece.</summary>
        public static readonly Phrase OtherUses = new(
            "The {0} already takes exactly these materials. Two recipes cannot take the same materials, so this piece keeps its default materials.",
            "{0}已经用了完全相同的材料。两个配方不能用完全相同的材料，这件家具会改用默认材料。");
    }

    /// <summary>Mod Manager's notes on a piece's Returns setting.</summary>
    public static class ReturnsNotes
    {
        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so taking the piece down gives back its Return percent share.", "这份清单无法读取（{0}），拆除时改按「Return percent」返还。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so taking the piece down gives back its Return percent share.", "游戏里没有物品 {0}，拆除时改按「Return percent」返还。");

        /// <summary>Under a blank Returns. {0} is the Return percent.</summary>
        public static readonly Phrase Blank = new("Follows Return percent: {0}% of the materials.", "按「Return percent」返还材料的 {0}%。");
    }
}
