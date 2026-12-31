# Keller's Compass for SPT 5.0

A slim compass strip at the top of the screen. The number under it is the direction you are facing, from 000 to 359.
Call that number out, and anyone else with the mod can turn until they read the same one.

- **F7** shows or hides it.
- **F12** opens the settings menu: size, width, opacity, position, background shade and the key.
- It hides in the inventory, in menus and when you die.

## Install

Unzip into the SPT folder, so that this file exists, then restart the game:

    BepInEx\plugins\KellersCompass\KellersCompass.dll

To uninstall, delete the `KellersCompass` folder.

## Playing with Fika

- Everyone who wants the compass installs it. The server needs nothing, and players without it can still join.
- It sends nothing over the network. North comes from the map, so the same direction has the same number for everyone.
- If the host uses Fika's lists of required and optional mods, `com.keller24.kellerscompass` has to be added to the optional list.
- A bearing is a direction from where you stand. Two players far apart see the same target at different bearings.

## Build

You need the .NET 10 SDK and your own SPT 5.0 install that has been started at least once with its mods. The project
uses the files in that install, and none of them are included here. Point it at your SPT folder:

    dotnet build Client -c Release -p:SptDir=D:\SPT
    dotnet run --project Tests -c Release

## Credits

Written with the help of AI (Claude).

## License

MIT. See [LICENSE](LICENSE).
