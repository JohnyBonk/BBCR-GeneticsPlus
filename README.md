# BBCR-Genetics+

A reskin mod for **Baldi's Basics Classic Remastered** (Windows, BepInEx 5).
Whole game turns into a monochrome "Baldi's Genetics+" theme: new Baldi
sprites, renamed items (Raw Milk, Height Boosters, Protein Bar, Nothingburger,
Trenbolone notebooks), new title screen and menus, GOATAMETER instead of
STAMINOMETER, a few posters and chalkboards redrawn, custom voice lines,
darkness with a flashlight after the 7th notebook, Space bar to jump rope,
no look-back.

## Install

1. Download `BBCR.GeneticsPlus-v1.0.0-full.zip` from the
   [latest release](https://github.com/JohnyBonk/BBCR-GeneticsPlus/releases/latest)
   (that one includes BepInEx, nothing else needed).
2. Extract it into your game folder, next to `BALDI.exe` (on Steam that's
   `...\steamapps\common\Baldi's Basics Classic Remastered\`).
3. Start the game.

If you already have BepInEx 5.4.23.6 installed, use
`BBCR.GeneticsPlus-v1.0.0.zip` instead.

A more detailed guide is in [HOW-TO-INSTALL.md](HOW-TO-INSTALL.md).

## Settings

Everything is on by default. You can toggle each feature in
`BepInEx\config\bbcr.geneticsplus.cfg` (created the first time you run the game):
item sprites and names, menus, voice lines, posters, Baldi speed, darkness and
flashlight, jump rope, look-back, and so on. `Enabled = false` turns the whole
mod off.

## Changing the art

Every sprite/audio file lives in
`BepInEx\plugins\BBCR.GeneticsPlus\Reskin\` as a plain PNG/MP3 with a
descriptive name (e.g. `items\Itm_Boots.png`, `audio\all_notebooks.mp3`,
`posters\baldi_poster.png`). Replace a file with your own (same name) and
restart the game. Names inside `names.cfg` and `README.txt` in that folder
list the keys.

## Building from source

Needs the game installed. `build.ps1` uses a vendored Roslyn compiler in
`_tools\`:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Deploy
powershell -ExecutionPolicy Bypass -File .\package.ps1 -Version 1.0.0
```

`package.ps1` writes the two release zips and `SHA256SUMS.txt` into `release\`.

## Credits

Unofficial fan mod, not affiliated with Basically Games. Code is MIT (see
`LICENSE`); the full zip bundles BepInEx 5.4.23.6 (see `THIRD_PARTY_NOTICES.md`).
