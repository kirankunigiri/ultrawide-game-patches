# ultrawide-game-patches

Patches and tools to make games render and behave correctly at ultrawide /
super-ultrawide resolutions (21:9, 32:9) - full-width gameplay with correctly
sized and positioned UI.

Each game lives in its own top-level folder with a consistent layout.

## Folder structure (per game)

```
<Game>/
  dist/      Files you copy directly into the game's install folder, plus an INSTALL.md
             guide. For a runtime mod this is the built mod itself; for a binary patch
             it is just the guide, since the patch is applied from src/.
  src/       Source needed to produce the fix that isn't a plain drop-in - e.g. a
             patcher program you run against your own game files, the mod source, or
             the script that builds the game's one-zip release.
  notes.md   Full technical write-up: how the fix works, every change and why, how to
             adapt it (other resolutions/monitors), caveats, and troubleshooting.
```

> Modified game binaries are **not** committed (they're copyrighted, and version/
> resolution-specific). Where a fix is a binary patch, `src/` ships the patcher so you
> apply it to your own legally-owned copy. Mods we wrote ourselves *are* shipped built
> in `dist/`, since they are our own code and touch nothing shipped by the publisher.

## Conventions

- **Silent by default.** Fixes write no logs, log files or debug output unless you turn on
  their debug switch (each game's `INSTALL.md` names it). Only turn it on while
  troubleshooting. Third-party loaders (UE4SS, MelonLoader) still keep their own logs.
  Gecko Gods predates this rule and still writes its messages to MelonLoader's log.
- **Your resolution is a setting.** Fixes default to 32:9 (5120×1440) but take your
  resolution or aspect ratio as a setting, so 21:9 works too.
- **One-zip installs where possible.** When a fix needs a mod loader, its release on the
  [Releases page](https://github.com/kirankunigiri/ultrawide-game-patches/releases) bundles
  the exact tested loader build, already configured, plus the mod: extract and play.
- **No game files in the repo** (see above).

Adding or changing a fix (people or AI agents): follow [AGENTS.md](AGENTS.md).

## Game List

| Game | Fix type | Target tested |
|------|----------|---------------|
| [Bastion](Bastion/) | Binary patch (Mono.Cecil) | 5120×1440 (32:9) |
| [Gecko Gods](GeckoGods/) | Runtime mod (MelonLoader / Unity IL2CPP) | 5120×1440 (32:9) |
| [Fatal Claw](FatalClaw/) | Runtime mod (UE4SS Lua / Unreal Engine 4.27) | 5120×1440 (32:9) |
| [Ratchet & Clank: Rift Apart](RiftApart/) | Gameplay helper (external Python overlay): **new minimap**, **fixes shooting while sprinting**, **auto sprint / auto hover** | 5120×1440 (32:9) |
| [Super Smash Bros. Ultimate](SmashUltimate/) | Emulator exefs patch (Eden `.pchtxt`, game 13.0.2): **Vert+ / Hor+ camera and correctly shaped UI** for any aspect ratio, plus low-latency Eden settings | 2480×2248 (OPPO Find N6 inner screen, ~1.1:1) |
| [Super Mario Galaxy 2](SuperMarioGalaxy2/) | Dolphin preset (per-game INI + `[OnFrame]` patches, SB4E01): **full-screen Vert+ / Hor+ 3D with a correctly shaped UI**, tested Adreno 840 settings, Classic Controller support (spin on a button, full touch overlay), gamepad + touch/tilt pointer profiles | 2480×2248 (OPPO Find N6 inner screen, ~1.1:1) |
| [Naruto Shippuden: Clash of Ninja Revolution III](NarutoShippudenCoNR3/) | Dolphin preset (per-game INI + `[OnFrame]` patch, RNEEDA): **correctly shaped HUD and menus** on any screen shape (Widescreen Hack does the 3D) | 2480×2248 (OPPO Find N6 inner screen, ~1.1:1) |
| [Infinity Blade II & III](InfinityBlade/) | Android port build (patch to the open-source [ib-2-3-android](https://github.com/jelqedagain/ib-2-3-android) iOS runtime + same-size UnrealScript patches, served at runtime): **full-screen 3D on foldables and tablets**, IB2 HUD at the real screen edges | 2480×2248 (OPPO Find N6 inner screen, ~1.1:1) |
| [Fallen Tear: The Ascension](FallenTear/) | BepInEx IL2CPP plugin for **full-width gameplay and a fog-aware minimap** below the centered item counters | 5120x1440 (32:9) |

### Bastion - what's fixed (all at 32:9 / 5120×1440)

- **True native resolution** - adds 5120×1440 as a real render target (not upscaled from 1080p) via the exe's resolution table.
- **Full-width gameplay** - removes the letterbox-viewport overflow that cropped the screen, so the game renders across the entire 32:9 (hor+).
- **No cropped HUD** - HUD elements no longer fall off the top/bottom edges.
- **Correct HUD/text size** - fixes the oversized (2.67×) UI/text by switching UI scaling from width-based to height-based.
- **Centered HUD & menus** - HUD and menu screens are centered in a 16:9 band instead of stretched across the full width or clustered on the left.
- **Centered subtitles** - subtitle text is centered along with the rest of the UI (separate code path from the HUD).
- **Full-width parallax backdrop** - the scrolling background spans the entire 32:9 screen again instead of being squeezed into a 16:9 slice.
- **Borderless windowed baked in** - the exe launches in borderless windowed mode on its own (no launcher `.bat` or Steam launch options). Pass `--keep-fullscreen` to skip this.

Resolution-independent IL patches; only the resolution-table entry is per-resolution. Works on Steam copies too and does **not** touch the save path (Steam Cloud keeps working). See [Bastion/notes.md](Bastion/notes.md) for the technical write-up.

### Gecko Gods - what's fixed (all at 32:9 / 5120×1440)

- **Correct camera framing** - at 32:9 Unity's constant-vertical-FOV default blew the horizontal view out to ~128°, wrecking the composition. The mod rewrites the camera FOV each frame (measured 60.00 -> 32.20) so the game keeps its intended 16:9 horizontal framing while filling the ultrawide screen.
- **Survives Cinemachine** - the game re-sets FOV every frame, so the fix re-applies in `OnLateUpdate` rather than once.
- **Forced ultrawide resolution** - the game was launching 2560×1440 windowed (16:9); the mod puts it in 5120×1440 borderless automatically.
- **Menu / UI scaling** - all `CanvasScaler`s are normalized to match-height so menus keep their vertical framing and expand sideways.
- **Fully configurable** - target resolution, each individual fix, and borderless vs windowed are all togglable in `MelonPreferences.cfg`; no rebuild needed for other ultrawide resolutions.

Runtime mod, so **no game files are modified** and it is removed by deleting one DLL. Unity 6 / IL2CPP means the game's code is compiled and obfuscated, so the mod corrects Unity's own objects at runtime instead of patching game code. See [GeckoGods/notes.md](GeckoGods/notes.md), including the IL2CPP native-crash lesson in section 4.

### Fatal Claw - what's fixed (tested at 32:9 / 5120×1440, configurable for 21:9)

- **Full-width image** - removes the 16:9 pillarbox the game locks onto every camera, so it renders across the whole screen.
- **Correct field of view (Hor+)** - keeps the game's 16:9 vertical framing and shows more of the world to the sides, instead of the ~2x zoom you get from only removing the bars (gameplay camera 60 -> 98.2 degrees at 32:9).
- **Cutscenes and title intro** - the in-engine cutscenes and the animated title screen set the FOV every frame; every frame is converted, so they're no longer zoomed in.
- **Gate-teleport zoom, no flicker** - the gate's zoom-in and zoom-out are converted frame by frame and stay clean however many times you teleport.
- **No tint seam** - the darkening overlay in front of the gameplay camera is widened to cover the full screen instead of only the middle 16:9.
- **21:9 or 32:9** - set your resolution in `config.lua`; the FOV and overlay math follow your aspect ratio (only 32:9 tested in-game).

**Install: download one zip from [Releases](https://github.com/kirankunigiri/ultrawide-game-patches/releases/tag/fatalclaw-v1.0) and extract it into the game folder** ([FatalClaw/dist/INSTALL.md](FatalClaw/dist/INSTALL.md)). It bundles the exact UE4SS experimental build that was tested (the stable release can't identify this game's engine), already configured. Runtime mod (UE4SS Lua), so **no game files are modified** and it is removed by deleting one folder. Silent unless `Debug = true` in `config.lua`. See [FatalClaw/notes.md](FatalClaw/notes.md), including the gate-teleport flicker post-mortem in section 4.

### Ratchet & Clank: Rift Apart - what's added and fixed (tested at 32:9 / 5120×1440)

Not a rendering fix (the game already handles ultrawide): a gameplay helper that runs next to the game.

- **New minimap** - the game has none. A square HUD minimap (and a fullscreen map on backtick) using the game's own map art, your live position and facing, the explored areas from the game's fog of war, and the collectibles/objective from the pause map with their real icons. Hides itself in menus, cutscenes and store screens. Planets so far: Sargasso, Scarstu Debris Field, Savali, Blizar Prime.
- **Fixes shooting while sprinting** - pressing fire while sprinting could leave you unable to shoot for 1-3 seconds (the character flips between run and aim every frame). The helper detects that native state and clears it: steady fire about 15-30 ms after the click.
- **Auto sprint mode** (default) - sprint turns itself back on whenever you move, including after jumps and dashes, and is dropped while you fire or aim. **Normal mode** (F8) leaves sprint to you but keeps the shooting fix.
- **Auto hover mode (hover boots)** - the game only hovers while Shift is held; the helper turns Shift into a tap-to-start / tap-to-stop hover toggle. Aiming pauses hover; left click stays the hover boost.
- **Starts with the game** - optional auto-start that launches the helper whenever the game runs.

External Python program: reads game memory (read-only) and presses Shift for you, nothing injected and no game files modified. Game art is extracted once from your own install. Silent unless `--debug`. See [RiftApart/dist/INSTALL.md](RiftApart/dist/INSTALL.md) and [RiftApart/notes.md](RiftApart/notes.md).

### Super Smash Bros. Ultimate - what's fixed (tested at 2480×2248 / OPPO Find N6, Eden on Android)

- **Fills any screen with correct proportions** - patches the game's own projection builder (7 instructions), so the 3D picture fits your screen shape instead of a letterboxed or squished 16:9 frame. Use with Eden's per-game "Stretch to window".
- **Vert+ on narrow screens** - on foldables/4:3/16:10 you keep the stock 16:9 left-right view and get extra view above and below, instead of the cramped, zoomed-in view other aspect mods give (they keep vertical FOV, so a 1.1:1 screen loses ~38% of the sides).
- **Hor+ on wide screens** - on 21:9/32:9 the same generator keeps the vertical view and widens the sides (32:9 needs exactly x0.5; generated but not yet tested in-game).
- **UI keeps its shape** - a second patch in the SDK's `nn::ui2d::DrawInfo::SetProjectionMtx` (the one place every UI projection is stored, for pictures and text) squeezes menus, text and the fight HUD back to 16:9 in a band across the screen, and clips UI to the stock 16:9 frame so elements the game parks just off-screen stay hidden. Fighter name tags stay lined up with the fighters.
- **Game camera logic untouched** - only the final projection matrix changes; the camera's framing, zoom and stage logic still think it's 16:9, so it plays like stock.
- **Your screen is a setting** - `make_vertplus.py` writes the patch for any phone or monitor: `--width W --height H`, `--aspect 20:9`, or `--from-adb` to read the connected phone's screen.
- **Lower input delay on Android** - documented and scripted Eden settings (VSync Mailbox, async presentation off, async GPU off) plus the ColorOS refresh-rate trap that held Eden at 60 Hz; measured display path ~9 ms at 120 Hz.

Static `.pchtxt` patch for Smash Ultimate **13.0.2 only**; no game files are modified, toggle it in Eden's Add-ons. The fight HUD sits at the bottom of the 16:9 band rather than the screen edge. See [SmashUltimate/dist/INSTALL.md](SmashUltimate/dist/INSTALL.md) and [SmashUltimate/notes.md](SmashUltimate/notes.md) (disassembly, every mod tried, how the UI fix was found, and the latency findings).

### Super Mario Galaxy 2 - what's fixed (tested at 2480×2248 / OPPO Find N6, Dolphin on Android)

- **Fills any screen with correct proportions** - a patch scales the game's gameplay-camera projection on its way to the GPU (found by disassembling the game), so the 3D fits your screen shape: extra view above and below on narrow screens (Vert+), at the sides on wide ones (Hor+). Use with "Stretch to Window".
- **Storybook scenes intact** - the one draw pass that renders the storybook page and its narration text is left stock (Dolphin's own Widescreen Hack, and a first camera patch, made that text and the A prompt disappear). The star pointer still lines up.
- **UI keeps its shape, nothing clipped** - a second patch sets the game's per-layout scale: on narrow screens the UI is squeezed into a centered 16:9 band (y = aspect/(16/9)); on wide screens it narrows x like gamemasterplc's 21:9 code.
- **Works with save states** - both are Dolphin `[OnFrame]` patches, re-applied every frame, not Gecko codes (which save states roll back).
- **Your screen is a setting** - `make_preset.py` writes the whole per-game preset for any screen: `--width W --height H`, `--aspect 20:9`, or `--from-adb`.
- **Runs clean at 60 FPS on an Adreno 840** - Dolphin 2609-83+ (Adreno 8xx color fix), Vulkan (OpenGL flickers when moving), 2x internal resolution, Hybrid Ubershaders, no shader precompile at boot, graphics mods off (the Bloom Blurred mod draws a seam).
- **Classic Controller, spin on a button** - includes the Classic Controller patch from [Galaxy-2-Patch](https://github.com/Wii-Patches/Galaxy-2-Patch) (quatric, MIT) as Dolphin patches, so Dolphin's emulated Wii Remote + Classic Controller works: spin on x instead of a shake, a full touch overlay, button prompts instead of shake icons. The star pointer stays on the touchscreen. Includes a tested touch layout.
- **Star pointer exactly under your finger** - patches out the game's pointer smoothing and ships calibrated IR settings (measured by injecting taps and locating the star in screenshots), so the touch pointer lands where you touch instead of trailing or overshooting toward the edges.
- **Gamepad profiles** - Classic Controller, or Wii Remote + Nunchuk with the star pointer on the touchscreen (overlay buttons hidden), on the phone's gyro (absolute; R3 recenters) or on the right stick. Generic Wii Remote + Nunchuk profiles.
- **Stays in landscape on Android 16 foldables** - documented per-app override for Android 16 ignoring Dolphin's orientation lock on large screens.

Drop-in per-game settings file, no game files modified. **USA (SB4E01) only**; Hor+ screens are generated but not yet tested in-game. See [SuperMarioGalaxy2/dist/INSTALL.md](SuperMarioGalaxy2/dist/INSTALL.md), [SuperMarioGalaxy2/notes.md](SuperMarioGalaxy2/notes.md), and the reusable method for other Wii games in [docs/wii-dolphin-fullscreen-guide.md](docs/wii-dolphin-fullscreen-guide.md).

### Naruto Shippuden: Clash of Ninja Revolution III - what's fixed (tested at 2480×2248 / OPPO Find N6, Dolphin on Android)

- **HUD and menus keep their shape on any screen** - one patch on the SDK's orthographic-matrix builder (`C_MTXOrtho`) widens the game's 16:9 2D spaces to your screen shape, so health bars, portraits, timer, menus and text are no longer stretched. Dolphin's Widescreen Hack keeps doing the 3D.
- **Battle HUD stays at the top** - the battle HUD layout is widened from its top edge, so it sits where it did before the fix instead of drifting toward the center.
- **Full-screen effects untouched** - fades and effect layers (a different 2D shape) still cover the whole picture; widening them left seams.
- **Works with save states** - a Dolphin `[OnFrame]` patch, re-applied every frame.
- **Your screen is a setting** - `make_preset.py` writes the per-game preset for any screen: `--width W --height H`, `--aspect 21:9`, or `--from-adb`.

Drop-in per-game settings file, no game files modified. **USA (RNEEDA) only**; Hor+ screens are generated but not yet tested in-game. See [NarutoShippudenCoNR3/dist/INSTALL.md](NarutoShippudenCoNR3/dist/INSTALL.md) and [NarutoShippudenCoNR3/notes.md](NarutoShippudenCoNR3/notes.md).

### Infinity Blade II & III - what's fixed (tested at 2480×2248 / OPPO Find N6, Android port)

- **Fills squarer screens** - on foldable inner screens, tablets and 4:3 the games showed a 16:9 (IB2) or 3:2 (IB3) picture with black bars above and below. Three limits from the iPhone/iPad era caused it (the port's emulated screen, the HUD layout script and the camera), and all three are lifted, but only on screens squarer than 3:2. Every other screen behaves like the official port.
- **Vert+, not zoom** - the camera keeps its 3:2 field of view and gains height, so you see the full original width plus more above and below, instead of a zoomed-in, cropped view.
- **IB2 HUD at the real screen edges** - health, buttons and touch zones cover the whole screen, move circles and blocking line up, and menu backdrops are scaled to cover the taller view.
- **IB3 without the iPad masks** - the 3D view and in-engine cutscenes fill the screen; IB3's own iPad HUD band stays (its full-screen layout misplaces the move circles), and the black iPad bars and the band-sized exploring vignette are removed.
- **Your screen is read automatically** - the shape comes from the window when the game starts; no setting (IB2's Settings > Screen = 16:9 turns it off).
- **No game files modified** - patched copies of the game's script package are made from your own `.ipa` at launch, by pattern; if a pattern isn't found, that game keeps its stock layout.

APKs on [Releases](https://github.com/kirankunigiri/ultrawide-game-patches/releases/tag/infinityblade-v1.0) (built by `src/build.sh` from the port at a pinned commit plus one patch). They are signed with our key, so the official app has to be uninstalled first - back up saves in the app. You still need your own `.ipa`. Only 2480x2248 has been tested in-game, with the Community Patch `.ipa`s; pre-rendered videos and IB2's in-engine cutscenes stay 16:9. See [InfinityBlade/dist/INSTALL.md](InfinityBlade/dist/INSTALL.md) and [InfinityBlade/notes.md](InfinityBlade/notes.md) (the three limits, the bytecode patches, and why patched UnrealScript must keep its in-memory size).

### Fallen Tear: The Ascension - what's fixed (tested at 5120x1440 / 32:9)

- **Wider gameplay** keeps the same vertical view and shows more scenery on both sides.
- **Centered HUD** keeps the item counters and the new player-centered minimap inside the original 16:9 region. The minimap updates exploration fog and nearby markers during play and hides at shrines and in menus.
- **Free travel** covers shrine teleports and custom destinations on the connected map. Cross-region travel is experimental.
- **Hold to sprint** resumes running on landing, even at zero stamina. A fresh press still dashes when available.
- **Pause and stats screens** keep their native layout with dimmed side areas.

[Download v1.3](https://github.com/kirankunigiri/ultrawide-game-patches/releases/download/fallentear-v1.3/FallenTear-v1.3.zip) for Windows x64. All features start enabled. See [installation and controls](FallenTear/dist/INSTALL.md) and [technical notes](FallenTear/notes.md).
