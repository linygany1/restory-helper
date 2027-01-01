# Restory Helper

[Русский](README.md) · **English**

Unofficial mod for **ReStory: Chill Electronics Repairs** (Steam, Windows). The mod's own texts are in Russian only; part names follow the game language.

## Features

- **Notepad.** Missing and broken parts are underlined. A click opens the in-game computer on the right page, with the part or lot first in the list and framed in orange.
- **Shop or flea market.** The mod compares shop prices with flea market lots and opens the cheaper option. The comparison is shown at the bottom, and a click opens the other one.
- **Already owned parts.** If the part is in stock, on the desk, in the ultrasonic bath or on its way, the mod says so. Click again or Shift+click to buy anyway.
- **Stock.** The "Склад" button or **F8** lists the devices you can fully assemble with their sale price, and the nearly complete ones with the cost of the missing parts.

The mod never buys anything by itself and does not change game files or saves.

## Installation

1. Close the game.
2. Download [BepInEx 5](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) (`BepInEx_win_x64_5.4.23.6.zip`) and unpack it into the game folder, next to `Restory.exe`.
3. Download `RestoryHelper-1.0.0.zip` from [Releases](../../releases/latest) and unpack it into the same folder. You should get `BepInEx\plugins\RestoryHelper.dll`.
4. Start the game and load a save.

Settings are in `BepInEx\config\local.restory.helper.cfg` after the first start. By default the mod sees the real condition of parts inside flea market lots; set `PeekInsideLots = false` to play fair.

Checked on 27 December 2026 with Steam build 27629546. To uninstall, delete `BepInEx\plugins\RestoryHelper.dll`.

## Building

Needs .NET SDK 8 or newer and the game with BepInEx 5 installed: `.\build.ps1 -Install`. No game files are in this repository; the script makes the compile-time copies from your own game.

Not affiliated with the developers or publisher of ReStory.
