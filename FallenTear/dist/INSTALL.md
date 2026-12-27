# Fallen Tear: The Ascension - ultrawide and minimap

## Quick install

1. Close the game. Back up your saves and any existing mods. If you already have a loader or winhttp.dll, use the manual instructions below.
2. Extract [FallenTear-v1.0.zip](https://github.com/kirankunigiri/ultrawide-game-patches/releases/download/fallentear-v1.0/FallenTear-v1.0.zip) beside FallenTear.exe. The new winhttp.dll should be next to the executable.
3. Start the game. Allow extra time and internet access on first launch while BepInEx retrieves Unity libraries and generates interop assemblies.

Tested on Windows x64, game 1.0.4, Unity 2022.3.5f1, BepInEx Unity IL2CPP x64 build 794. Only 5120x1440 was tested in game.

## Configuration

Choose the monitor resolution in the game's video settings. The plugin reads the actual window size, including 5120x1440 (32:9) or 3440x1440 (21:9 class, untested). Both features start enabled every launch.

- F7 toggles between full width and centered 16:9.
- F8 shows or hides the minimap below the item counters.
- F9 cycles normal, close and wide minimap zoom.
- Add `--raoah-debug` to the launch arguments for the first plugin error per session. Off by default.

## Uninstall

Close the game and remove `BepInEx/plugins/Raoah.dll`. To disable a dedicated loader, rename the bundle's winhttp.dll to winhttp.dll.disabled. Keep shared loader files if you use other mods.

## Manual install

On a compatible BepInEx Unity IL2CPP x64 installation, copy only [Raoah.dll](BepInEx/plugins/Raoah.dll) into BepInEx/plugins. Avoid overwriting another loader or proxy DLL. A Mono loader will not work.

## Troubleshooting

- Black bars remaining? Check the selected window size, try F7 and look for Raoah Wide & Map in BepInEx/LogOutput.log.
- The minimap requires active gameplay, a visible currency HUD, a mapped level and readable exploration data. It hides in menus. Try F8 after loading.
- For errors, reproduce once with `--raoah-debug`, inspect BepInEx/LogOutput.log and remove the flag. Game updates may require a rebuild.
- If you see unfinished scenery beyond the normal frame, use F7. See [notes](../notes.md) for test coverage.
