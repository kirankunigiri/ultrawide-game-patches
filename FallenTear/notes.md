# Fallen Tear: The Ascension - technical notes

## Target and scope

Game 1.0.4 for Windows x64 (local metadata dated December 9, 2026), Unity 2022.3.5f1 IL2CPP. Tested at 5120x1440 with BepInEx Unity IL2CPP x64 6.0.0-be.794+54792c7. See [installation](dist/INSTALL.md).

## Why the camera needs a separate fix

At 5120x1440 the game already creates a 5120x1440 window. The main and background cameras use a normalized viewport starting at x=0.25 with width 0.5 and an aspect of 16:9. Changing resolution alone leaves both side bars intact.

In LateUpdate the plugin checks the live window aspect, restores a full viewport for centered 16:9 output and sets the camera aspect to width divided by height. Keeping orthographic size preserves the vertical view. Only Camera and BGCamera are eligible. A separate distortion camera renders to a texture and must keep its own aspect. F7 restores the centered frame using a width fraction of (16/9) divided by the window aspect.

The HUD already uses a centered canvas. Rescaling it would move the counters and stretch menus. The plugin draws the minimap relative to the right edge of the centered region, using 1080p design units scaled by window height. During pause with the HUD inactive it shades the side regions to match the menu backdrop.

## Map and visibility

ConnectedAreaMap holds a dictionary of SpriteMapScale objects even when the map screen is closed. The map menu can report Misc during play, so use the level loader's CurrentGameArea. GetMapPosition converts the active form's world coordinates into sprite space. Draw the current area's sprites clipped around that point, flip the vertical coordinate for IMGUI, and center a diamond on the player.

The red channel of the matching FogOfWar2D texture measures exploration. Invert it for a dark overlay, refreshing each second and when sections change. Skip the minimap without a readable mask. The plugin never calls reveal, save or teleport methods. The currency container's actual visibility worked more reliably than IsHUDVisible. Hide the overlay during shrine interaction, pause and the detailed map.

## Configuration and coverage

Select a resolution in game, for example 5120x1440 or 3440x1440. Only the former was tested. F7 and F8 toggle the camera and minimap, both on at launch. F9 cycles 1x, 1.6x and 0.65x. The optional launch flag `--raoah-debug` enables one plugin warning per session. BepInEx maintains its own logs independently.

Checked gameplay at the Willow Alps checkpoint, D-pad Up shrine interaction, Hira stats and Options. The release zip was separately launched to the main menu on a clean copy. Other areas, cutscenes, packed or rotated map sprites and 21:9 remain unverified. Additional scenery can end abruptly outside the authored frame. The overlay shows the local map and player only.

## Rebuild and investigate updates

1. Back up saves. Launch once with the pinned loader to generate local interop assemblies and close the game.
2. With PowerShell and .NET 8 SDK installed, run `./src/build.ps1 -GameDir 'D:\Games\Fallen Tear'` from FallenTear. The script uses the local game's assemblies and writes the plugin to dist.
3. Run `./src/package.ps1` to bundle the plugin with the pinned loader, its LGPL license, matching loader source and a console-off configuration in src/out. No game files are distributed.
4. On game updates, compare the camera rect, aspect, render target and orthographic size with F7 on and off. Check active area IDs and compare known revealed and hidden texture samples at a checkpoint. Test a shrine and both menu tabs without moving to a new area. Keep diagnostic probes out of the release.
