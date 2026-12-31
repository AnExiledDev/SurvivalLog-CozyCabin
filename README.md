# Cozy Cabin

Adds a set of cabin furniture to Survival Log. Two of the pieces heat your home.

- **Stone Fireplace**: a big fireplace with a wooden mantel. It burns fuel and heats a room more than any heater in the game.
- **Wall Heater**: an electric heater that hangs on the wall and takes no floor space.
- **Rocking Chair**: a wooden chair that rocks while you relax in it.
- **Log Sofa**: a two-seat sofa made of logs, with thick cushions. You can relax or nap on it.
- **Fur Rug**: a thick rug you can walk over.

Each piece has its own model and icon. You can craft all of them except the fireplace in any of the game's 8 colors, or dye them later like other furniture.

## The heaters

These are the default settings, and you can change every number.

| Heater | Heat | Runs on |
| --- | --- | --- |
| Electric Heater | 1 | 8 power |
| Heating Stove | 1 | Fuel, burn rate 50 |
| Air Conditioner | 2 | Power |
| Wall Heater | 1 | 10 power |
| Stone Fireplace | 3 | Fuel, burn rate 75 |

- Heaters in the same room add up. The game only counts them indoors, in the sunroom and in the basement.
- The fireplace needs no power. It has 8 fuel slots like the Heating Stove and burns the same things, but the same fuel lasts two thirds as long.
- The fire only shows while the fireplace is lit. The flames sink as the last two hours of fuel burn down, and the embers glow for a while after it goes out.
- The Wall Heater glows only while it is on and has power.

## The seats

| Piece | What you can do | What it gives |
| --- | --- | --- |
| Rocking Chair | Relax for an hour, once a day | 5 Morale and 10 Stamina |
| Log Sofa | Relax for an hour, once a day | 3 Morale and 12 Stamina |
| Log Sofa | Nap | 7 Stamina every half hour (a Sofa gives 6) |

## Where they go

The Wall Heater hangs on a wall spot. The Rocking Chair goes on a small spot. The Stone Fireplace, the Log Sofa and the Fur Rug each take a medium floor spot, like a Sofa. With Floor Plan 0.8.5 or newer you can put the rug anywhere on the floor.

## Getting them

- **Craft them** at the workbench. Each recipe shows once you reach its Production level.
- **Buy them** before the disaster, in the furniture shops that sell the Sofa and the Yoga Mat.

| Piece | Production level | Materials | Shop price | In each shop |
| --- | --- | --- | --- | --- |
| Stone Fireplace | 4 | 3 Wood Strip, 2 Wooden Plank, 2 Iron Rod, 2 Fine Sheet Metal, 2 Iron Parts | 160 | 1 |
| Wall Heater | 3 | 1 Fine Sheet Metal, 1 Iron Rod, 2 Electronic Components, 2 Electrical Wire | 40 | 2 |
| Rocking Chair | 3 | 3 Wood Strip, 1 Wooden Plank, 1 Bandage | 50 | 1 |
| Log Sofa | 3 | 3 Wood Strip, 3 Wooden Plank, 3 Bandage | 80 | 1 |
| Fur Rug | 2 | 4 Bandage, 2 Waste Plastic | 40 | 1 |

You can change all of this. Taking a piece down gives back about half of its materials by default.

**Test buttons**: with Cheat Menu installed, its Mod tests tab gets two buttons. **Show pieces** lists the numbers each piece is using. **Unlock the recipes now** unlocks all the recipes right away.

## Settings

Settings live in `BepInEx\config\com.dev.survivallog.cozycabin.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, or edit the file while the game is closed. See [CONFIG.md](CONFIG.md) for every setting.

## Save safety

The game saves each piece as regular furniture, and the mod turns it back when the save loads. Without the mod the save still loads, and you find these in their place:

| Piece | Without the mod |
| --- | --- |
| Stone Fireplace | Heating Stove |
| Wall Heater | Electric Heater |
| Rocking Chair, Log Sofa | Sofa |
| Fur Rug | Yoga Mat |

## Uninstall

A package from this mod in a bag or in storage would be lost without the mod, so do this first:

1. Turn on `UninstallPrep` (on the Mods screen, or in the config file while the game is closed).
2. Load your save. Every package from the mod, wherever it is, becomes the package of the regular furniture in the table above, and the shops stop selling the set. `BepInEx\LogOutput.log` says what was changed.
3. Save the game. Do steps 2 and 3 for each save you want to keep, then quit.

Then delete `CozyCabin.dll` from the `BepInEx\plugins` folder. To remove its settings too, also delete `com.dev.survivallog.cozycabin.cfg` from `BepInEx\config`.

All five pieces have a Christmas look. It works like the Christmas looks in the game: pick it in the Renovation tab of Planning Mode. You need the game's free Christmas DLC, Survival Log: Christmas at World's End, and to claim its Christmas Furniture Skins in your save.

The mod comes in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The furniture's names and descriptions follow the game's language pack. The game has no French pack, so French covers only the mod's settings, once you pick it in Exiled's Toolkit's `Language` setting.

## Requirements

- Survival Log 1.3.26018.
- BepInEx for Survival Log.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.55.0 or newer. Cozy Cabin does not load without it. It applies settings changed on the Mod Manager's Mods screen without a restart.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file. What each piece is made from and what it gives back when taken down show as item cards with the item's picture and name: pick an item from a list and set how many, with no item ids to look up.
- Optional: [Floor Plan](https://www.nexusmods.com/survivallog/mods/158) 0.8.5 or newer. With it, you can put the Fur Rug anywhere on the floor.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `CozyCabin-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-CozyCabin/releases/latest) and extract it into the game folder too. It puts `CozyCabin.dll` in `BepInEx/plugins`.

## Configuration

See [CONFIG.md](CONFIG.md).

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). When reporting a bug, attach `BepInEx\LogOutput.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

## License

MIT
