# Cozy Cabin settings

Settings live in `BepInEx\config\com.dev.survivallog.cozycabin.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

Each piece has its own section. On the Mod Manager's Mods screen (0.14.0 or newer), `Materials` and `Returns` show as item cards you pick from every item in the game, and the screen says when a piece cannot use a list.

## Fireplace

| Setting | Default | What it does |
| --- | --- | --- |
| `HeatOutput` | `3` | How much the Stone Fireplace warms its room while it runs. The Electric Heater and the Heating Stove give 1 and the Air Conditioner 2. Heaters in the same room add up. Any value from `0` to `10`. |
| `BurnRate` | `75` | How fast the Stone Fireplace burns fuel. The Heating Stove burns 50. At twice the number the same fuel lasts half as long. Any value from `5` to `500`. |
| `Materials` | `20376:3, 20106:2, 20361:2, 20360:2, 20362:2` | What crafting a Stone Fireplace Package takes, written as item id:count pairs split by commas. 20376 is Wood Strip, 20106 Wooden Plank, 20361 Iron Rod, 20360 Fine Sheet Metal and 20362 Iron Parts. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What a Stone Fireplace gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `4` | The Production level you need to craft the Stone Fireplace. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `160` | What the furniture shops ask for a Stone Fireplace before the disaster. The Sofa costs 20 there. Any value from `0` to `9999`. |
| `ShopStock` | `1` | How many each furniture shop has for sale before the disaster. These are the shops that sell the Sofa and the Yoga Mat. `0` takes them off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## WallHeater

| Setting | Default | What it does |
| --- | --- | --- |
| `HeatOutput` | `1` | How much the Wall Heater warms its room while it runs. The Electric Heater and the Heating Stove give 1 and the Air Conditioner 2. Heaters in the same room add up. Any value from `0` to `10`. |
| `PowerCost` | `10` | Power the Wall Heater draws while it is on. The Electric Heater draws 8. Any value from `1` to `50`. |
| `Materials` | `20360:1, 20361:1, 20210:2, 20372:2` | What crafting a Wall Heater Package takes, written as item id:count pairs split by commas. 20360 is Fine Sheet Metal, 20361 Iron Rod, 20210 Electronic Components and 20372 Electrical Wire. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What a Wall Heater gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `3` | The Production level you need to craft the Wall Heater. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `40` | What the furniture shops ask for a Wall Heater before the disaster. The Sofa costs 20 there. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. These are the shops that sell the Sofa and the Yoga Mat. `0` takes them off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## RockingChair

| Setting | Default | What it does |
| --- | --- | --- |
| `RelaxMinutes` | `60` | How long one Relax in the Rocking Chair takes, in minutes of game time. Any value from `10` to `240`. |
| `RelaxMorale` | `5` | How much Morale you get when you finish a Relax. Any value from `0` to `100`. |
| `RelaxStamina` | `10` | How much Stamina you get when you finish a Relax. Any value from `0` to `100`. |
| `RelaxPerDay` | `1` | How many times a day you can Relax in a Rocking Chair. Every Rocking Chair you own shares this count. `0` means no limit. Any value from `0` to `20`. |
| `Materials` | `20376:3, 20106:1, 20214:1` | What crafting a Rocking Chair Package takes, written as item id:count pairs split by commas. 20376 is Wood Strip, 20106 Wooden Plank and 20214 Bandage. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What a Rocking Chair gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `3` | The Production level you need to craft the Rocking Chair. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `50` | What the furniture shops ask for a Rocking Chair before the disaster. The Sofa costs 20 there. Any value from `0` to `9999`. |
| `ShopStock` | `1` | How many each furniture shop has for sale before the disaster. These are the shops that sell the Sofa and the Yoga Mat. `0` takes them off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## LogSofa

| Setting | Default | What it does |
| --- | --- | --- |
| `RelaxMinutes` | `60` | How long one Relax in the Log Sofa takes, in minutes of game time. Any value from `10` to `240`. |
| `RelaxMorale` | `3` | How much Morale you get when you finish a Relax. Any value from `0` to `100`. |
| `RelaxStamina` | `12` | How much Stamina you get when you finish a Relax. Any value from `0` to `100`. |
| `RelaxPerDay` | `1` | How many times a day you can Relax in a Log Sofa. Every Log Sofa you own shares this count. `0` means no limit. Any value from `0` to `20`. |
| `NapStamina` | `7` | How much Stamina each half hour of a Nap on the Log Sofa gives. The Sofa gives 6. Any value from `0` to `50`. |
| `Materials` | `20376:3, 20106:3, 20214:3` | What crafting a Log Sofa Package takes, written as item id:count pairs split by commas. 20376 is Wood Strip, 20106 Wooden Plank and 20214 Bandage. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What a Log Sofa gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `3` | The Production level you need to craft the Log Sofa. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `80` | What the furniture shops ask for a Log Sofa before the disaster. The Sofa costs 20 there. Any value from `0` to `9999`. |
| `ShopStock` | `1` | How many each furniture shop has for sale before the disaster. These are the shops that sell the Sofa and the Yoga Mat. `0` takes them off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## FurRug

| Setting | Default | What it does |
| --- | --- | --- |
| `NapStamina` | `6` | How much Stamina each half hour of a Nap on the Fur Rug gives. The Sofa gives 6. Any value from `0` to `50`. |
| `Materials` | `20214:4, 20003:2` | What crafting a Fur Rug Package takes, written as item id:count pairs split by commas. 20214 is Bandage and 20003 Waste Plastic. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What a Fur Rug gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `2` | The Production level you need to craft the Fur Rug. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `40` | What the furniture shops ask for a Fur Rug before the disaster. The Yoga Mat costs 30 there. Any value from `0` to `9999`. |
| `ShopStock` | `1` | How many each furniture shop has for sale before the disaster. These are the shops that sell the Sofa and the Yoga Mat. `0` takes them off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## Dismantle

| Setting | Default | What it does |
| --- | --- | --- |
| `ReturnPercent` | `50` | How much of its materials a piece gives back when you take it down, as a percent of its recipe. `50` is about half, like other furniture in the game. `0` gives nothing back and `100` gives back everything. The total is rounded down, but it is always at least one item unless this is `0`. A piece whose `Returns` is filled in gives back that list instead. Any value from `0` to `100`. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove the mod, then load your save. Every package from the mod, in bags, in storage, on the floor and anywhere else in the save, becomes the package of a regular piece of furniture: a Heating Stove for the Stone Fireplace, an Electric Heater for the Wall Heater, a Sofa for the Rocking Chair and the Log Sofa, and a Yoga Mat for the Fur Rug. The shops also stop selling the set. Placed and packed pieces are always saved as that regular furniture, so they are already safe. Then save the game, quit, and remove `CozyCabin.dll`. `BepInEx\LogOutput.log` says what was changed. Turning it off again does not change the packages back. |
