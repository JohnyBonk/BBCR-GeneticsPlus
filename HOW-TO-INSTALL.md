# How to download and install BBCR-Genetics+ (players)

A step-by-step guide for playing the mod. You need your own copy of
**Baldi's Basics Classic Remastered** on Windows.

## 1. Download the mod from GitHub

1. Open the repository page: <https://github.com/JohnyBonk/BBCR-GeneticsPlus>
2. On the right side of the page, find the **Releases** section and click the
   latest release — **BBCR-Genetics+ v1.0.0** (or go straight to
   <https://github.com/JohnyBonk/BBCR-GeneticsPlus/releases/latest>).
3. Scroll down to **Assets** and download the zip you need:
   - **`BBCR.GeneticsPlus-v1.0.0-full.zip`** (≈2.9 MB) — **recommended**. The
     complete package: the mod + BepInEx 5.4.23.6 (the mod loader). Nothing
     else to install.
   - `BBCR.GeneticsPlus-v1.0.0.zip` (≈2.2 MB) — mod only, for players who
     already have BepInEx 5.4.23.6 x64 installed in their game folder.
   - `SHA256SUMS.txt` — optional checksum file (see step 7).

Do **not** use the green *Code → Download ZIP* button on the repo main page:
that downloads the source code, not the installable mod.

## 2. Close the game

Make sure Baldi's Basics Classic Remastered is not running.

## 3. Open your game folder

- **Steam**: Library → right-click **Baldi's Basics Classic Remastered** →
  **Manage → Browse local files**.
- Default location:
  `C:\Program Files (x86)\Steam\steamapps\common\Baldi's Basics Classic Remastered\`
- This is the folder that contains **`BALDI.exe`**.

## 4. Install the full package (recommended)

1. Open `BBCR.GeneticsPlus-v1.0.0-full.zip`.
2. Select **everything inside** the zip (`winhttp.dll`,
   `doorstop_config.ini`, `.doorstop_version`, the `BepInEx` folder, and the
   text files) and extract/drag it into the game folder from step 3.
3. When you are done, next to `BALDI.exe` you should see:

   ```
   BALDI.exe
   winhttp.dll
   doorstop_config.ini
   .doorstop_version
   BepInEx\
     core\
     plugins\
       BBCR.GeneticsPlus\
         BBCR.GeneticsPlus.dll
         Reskin\
   ```

If you end up with an extra nested folder (for example
`BepInEx\plugins\BepInEx\...` or a folder named after the zip), move the files
so they sit directly next to `BALDI.exe`.

## 5. Start the game

Launch the game normally (Steam, or double-click `BALDI.exe`).
The first start takes a few seconds longer while BepInEx loads, then the mod
is active automatically — there is nothing to enable in a menu.

You should immediately notice the reskinned title screen; in game you'll see
"GOATAMETER", "Trenbolone" notebooks, "Raw Milk", "Height Boosters", etc.

## 6. Check it worked

Open `BepInEx\LogOutput.log` in the game folder (Notepad). It should contain:

```
[Info   :BBCR-Genetics+] BBCR-Genetics+ 1.0.0 initialised. ...
[Info   :BBCR-Genetics+] Harmony patch applied: ...
```

(more than 30 `Harmony patch applied` lines = all features loaded).

## 7. Optional: verify the download

Open `SHA256SUMS.txt` from the release and compare the line for your zip with:

```powershell
certutil -hashfile BBCR.GeneticsPlus-v1.0.0-full.zip SHA256
```

The two hashes must match exactly.

## 8. Settings (optional)

On first launch the mod creates
`BepInEx\config\bbcr.geneticsplus.cfg`. Open it with Notepad, change
`true`/`false` for any feature you want (`ReskinTitleScreen`,
`DarkenAfterAllNotebooks`, `JumpRopeSpaceJump`, `RemoveLookBack`, …), save
and restart the game.

## 9. Uninstall

- Remove everything: delete `winhttp.dll`, `doorstop_config.ini`,
  `.doorstop_version` and the `BepInEx\` folder from the game folder.
- Keep other BepInEx mods: just delete `BepInEx\plugins\BBCR.GeneticsPlus\`
  (and `BepInEx\config\bbcr.geneticsplus.cfg`).

## Mod-only install (if you already have BepInEx 5.4.23.6 x64)

1. Download `BBCR.GeneticsPlus-v1.0.0.zip` from the release.
2. Extract it into the game folder and merge folders — it contains
   `BepInEx\plugins\BBCR.GeneticsPlus\` with the DLL and the `Reskin\` assets.
3. Start the game.

If you don't have BepInEx yet, use the **full** package above instead (it
includes BepInEx).

## Troubleshooting

- **Nothing changed in game** — you probably extracted the zip in the wrong
  place. `winhttp.dll` and `BepInEx\` must be directly next to `BALDI.exe`.
  Also check `BepInEx\LogOutput.log` exists and mentions `BBCR-Genetics+`.
- **Antivirus warns about `winhttp.dll`** — that is BepInEx's standard
  "doorstop" loader file (part of BepInEx 5, not written by this mod). Allow
  it if your AV quarantined it, otherwise BepInEx cannot load.
- **Game won't start / still vanilla** — delete `BepInEx\` and try extracting
  the full zip again, making sure the folder structure matches step 4.
