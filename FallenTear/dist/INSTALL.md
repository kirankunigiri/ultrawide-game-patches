# Fallen Tear: The Ascension - ultrawide and minimap

## Quick install

1. Close the game. Back up your saves and any existing mods. If you already have a loader or winhttp.dll, use the manual instructions below.
2. Extract [FallenTear-v1.3.zip](https://github.com/kirankunigiri/ultrawide-game-patches/releases/download/fallentear-v1.3/FallenTear-v1.3.zip) beside FallenTear.exe. The new winhttp.dll should be next to the executable.
3. Start the game. Allow extra time and internet access on first launch while BepInEx retrieves Unity libraries and generates interop assemblies.

Tested on Windows x64, game 1.0.4, Unity 2022.3.5f1, BepInEx Unity IL2CPP x64 build 794. Only 5120x1440 was tested in game.

## Configuration

Choose the monitor resolution in the game's video settings. The plugin reads the actual window size, including 5120x1440 (32:9) or 3440x1440 (21:9 class, untested). All features start enabled every launch.

- F7 toggles between full width and centered 16:9.
- F8 shows or hides the minimap below the item counters.
- F9 cycles normal, close and wide minimap zoom.
- Add `--raoah-debug` to the launch arguments for the first plugin error per session. Off by default.

## Travel and sprint

- Use the normal shrine teleport action for free travel. For a custom destination, center the connected area map on a point and hold Xbox Y, PlayStation Triangle or keyboard T for about one second. Moving the cursor resets the hold.
- On a pin, the game keeps its normal controls, including hold to delete. Release the button and move away before starting a teleport.
- Custom travel searches for nearby clear ground. If no platform is found, try another point. Cross-region travel is experimental and can bypass story triggers. Keep a save backup.
- Tap Dash for the normal dash. Keep holding it to sprint while moving, including after landing or when stamina runs out. Dash costs and cooldowns still apply.

## Uninstall

Close the game and remove `BepInEx/plugins/Raoah.dll`. To disable a dedicated loader, rename the bundle's winhttp.dll to winhttp.dll.disabled. Keep shared loader files if you use other mods.

## Manual install

On a compatible BepInEx Unity IL2CPP x64 installation, copy only [Raoah.dll](BepInEx/plugins/Raoah.dll) into BepInEx/plugins. Avoid overwriting another loader or proxy DLL. A Mono loader will not work.

## Troubleshooting

- Black bars remaining? Check the selected window size, try F7 and look for Raoah Wide & Map in BepInEx/LogOutput.log.
- The minimap requires active gameplay, a visible currency HUD, a mapped level and readable exploration data. It hides in menus. Try F8 after loading.
- For errors, reproduce once with `--raoah-debug`, inspect BepInEx/LogOutput.log and remove the flag. Game updates may require a rebuild.
- If you see unfinished scenery beyond the normal frame, use F7. See [notes](../notes.md) for test coverage.
