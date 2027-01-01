# Restory Helper

[Русский](README.md) · **English**

Unofficial mod for **ReStory: Chill Electronics Repairs** (Steam, Windows). It buys missing parts in a couple of clicks and shows what you can build for sale.

## Features

- **Notepad.** Missing and broken parts are underlined. A click opens the in-game computer on the right page, with the part or lot first in the list and framed in orange.
- **Shop or marketplace.** The mod compares shop prices with marketplace lots and opens the cheaper option. The comparison is shown at the bottom, and a click opens the other one.
- **Already owned parts.** If the part is in stock, on the desk, in the ultrasonic bath or on its way, the mod says so. Click again or Shift+click to buy anyway.
- **Stock.** The "Stock" button or **F8** lists the devices you can fully assemble with their sale price, and the nearly complete ones with the cost of the missing parts.

The mod never buys anything by itself and does not change game files or saves.

## Installation

1. Close the game.
2. Download [BepInEx 5](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) (`BepInEx_win_x64_5.4.23.6.zip`) and unpack it into the game folder, next to `Restory.exe`.
3. Download `RestoryHelper-1.1.0.zip` from [Releases](../../releases/latest) and unpack it into the same folder. You should get `BepInEx\plugins\RestoryHelper.dll`.
4. Start the game and load a save. The "Stock" button appears on the left.

Settings are in `BepInEx\config\local.restory.helper.cfg` after the first start. By default the mod sees the real condition of parts inside marketplace lots; set `PeekInsideLots = false` to play fair.

The mod is in Russian when the game is in Russian and in English for every other game language. To choose it yourself, set `Language` to `English` or `Russian`.

Updating from 1.0.0: close the game and unpack the new zip over the old one. Your settings are kept.

Checked on 1 January 2027 with game version 1.0.050r. To uninstall, delete `BepInEx\plugins\RestoryHelper.dll`.

## Building

Needs .NET SDK 8 or newer and the game with BepInEx 5 installed: `.\build.ps1 -Install`. No game files are in this repository; the script makes the compile-time copies from your own game.

Not affiliated with the developers or publisher of ReStory.
