# BearSpearForSurvival

This mod for **The Long Dark** lets you craft a bear spear in Survival Mode and use it to fend off charging bears with the struggle mechanics from WINTERMUTE.

[Download BearSpearForSurvival.dll](../../raw/refs/heads/main/BearSpearForSurvival.dll) · Version 1.0.0

## Installation

1. Install MelonLoader and launch the game once. This mod was built with MelonLoader 0.7.2.
2. Copy `BearSpearForSurvival.dll` into the `Mods` folder. You only need the other files if you plan to build the mod from source.

Back up your save before launching the game with the mod for the first time.

## How to use the spear

Craft the spearhead at a forge, then assemble the spear at a workbench. Equip the spear, face the charging bear, and raise the spear before the bear reaches you. Once the spear connects, follow the on-screen prompts.

In a combat test, it took three successful struggles to kill a bear with 500 HP. The first two hits dealt 220 damage each. The first hit started a bleed-out timer of 300 in-game minutes. The second hit did not reset the timer.

## Building from source

You’ll need Windows, PowerShell 7 with Roslyn, the .NET 6 Runtime (x64), and a copy of the game with MelonLoader installed. Download the entire project, open a terminal in the project folder, and run the following command using the path to your game installation.

~~~powershell
pwsh -File .\Build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\TheLongDark"
~~~

The script creates `BearSpearForSurvival.dll` in the project folder. `Mod.cs` handles the crafting recipes, icon, and model. `Combat.cs` enables spear struggles and provides fallback settings for regular bears. The repository does not include the game libraries.

## License

The code in `Mod.cs`, `Combat.cs`, and `Build.ps1` is licensed under the [GNU General Public License version 3](LICENSE) (GPL-3.0-only). This license excludes the model (`World.bin`) and texture (`Spear.rgba`), including the copies embedded in the DLL.

Unofficial mod by Archi_ept.
