# Third-party notices

BBCR-Genetics+ is an unofficial fan mod. It is **not affiliated with, endorsed
by, or sponsored by Basically Games**.

## Game

**Baldi's Basics Classic Remastered** and all of its code, art, audio and
trademarks are © Basically Games. The mod ships no game files: it is a
BepInEx plugin that patches the player's own, legally obtained copy at
runtime. A few `Reskin\` textures (the GOATAMETER stamina overlay and the
authentic-HUD border) are edited versions of the game's own UI sprites and are
meant only to be used with that copy.

## Bundled runtime (`dist\`, only shipped in the `-full` release zip)

The `-full` zip is a drop-in package that bundles the upstream BepInEx 5
release (plus the mod). These components keep their own licenses; see their
repositories for the license texts:

| Component | Upstream | License |
|---|---|---|
| BepInEx 5.4.23.6 | https://github.com/BepInEx/BepInEx | LGPL-2.1 |
| Doorstop loader (`winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`) | https://github.com/NeighTools/UnityDoorstop (as packaged by BepInEx) | see upstream |
| HarmonyX / `0Harmony*.dll`, `BepInEx.Harmony.dll`, `HarmonyXInterop.dll` | https://github.com/BepInEx/HarmonyX | MIT |
| MonoMod (`MonoMod.Utils.dll`, `MonoMod.RuntimeDetour.dll`) | https://github.com/MonoMod/MonoMod | MIT |
| Mono.Cecil (`Mono.Cecil*.dll`) | https://github.com/jbevain/cecil | MIT |

The `-full` zip is an unmodified copy of the official BepInEx 5.4.23.6 x64
release (`BepInEx_win_x64_5.4.23.6.zip`) with the mod added under
`BepInEx\plugins\BBCR.GeneticsPlus\`.

## Development-only

`_tools\` (vendored Roslyn compiler, BepInEx reference assemblies) is not
committed and not distributed.

## Scope of the mod's license

The MIT license in `LICENSE` covers the mod's own source code (`src\`) and
scripts (`build.ps1`, `package.ps1`). It does not cover *Baldi's Basics Classic
Remastered* or its assets, which remain the property of Basically Games, nor
the bundled third-party runtime components under `dist\BepInEx\` (listed
above).