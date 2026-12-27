# BBCR-Genetics+ — v1.0.0

First public release. A monochrome, "Baldi's Genetics+" UI and character reskin
for **Baldi's Basics Classic Remastered** (BepInEx 5, Mono, Windows).

Everything is data-driven: the plugin reads loose PNGs from
`BepInEx\plugins\BBCR.GeneticsPlus\Reskin\` and every feature has a toggle in
`BepInEx\config\bbcr.geneticsplus.cfg`.

## Highlights

- **Title screen** — custom artwork, grayscale PLAY!/X buttons, "Version 1.1"
  and "©2022 Basically Games" removed, swapped on the first frame so the
  original title never flashes after the warning screen.
- **Monochrome menus** — chalkboard main menu, style select, mode select,
  options, how to play, credits, loading screen and pause menu are desaturated
  to match the title screen (the launcher → warning screen is left untouched).
- **GOATAMETER** — the STAMINOMETER label redrawn in both the classic HUD
  (`Reskin\hud\staminometer.png`) and the authentic HUD border
  (`Reskin\hud\authentic_border.png`).
- **Raw Milk** — B-soda becomes a cup of Raw Milk: new icon + pickup sprite,
  white goop projectile instead of blue, item title renamed to "Raw Milk", and
  every B-soda machine is a Raw Milk dispenser (in-stock and out-of-stock art).
- **Protein Bar / Nothingburger** — the Zesty energy bar keeps its vanilla UI
  and is renamed "Protein Bar"; the empty item slot reads "Nothingburger".
- **Height Boosters** — Big Ol' Boots gets a new item icon, world pickup
  sprite and use animation (`Reskin\items\Itm_Boots.png`: a pair of black
  height-booster insoles, cut out of the supplied product photo with a clean
  transparent background; the slide-in/slide-out animation now shows the new
  art too) and is renamed "Height Boosters" in the item bar (`Itm_Boots =
  Height Boosters` in `names.cfg`); the item's mechanics are untouched.
- **Sketch poster** — the hand-drawn "what" pencil-face poster is replaced
  by `Reskin\posters\sketch_poster.png`: a pencil-style sketch of the reskinned
  creature drawn on the vanilla poster's own 8-colour beige-paper palette with
  the same blue-grey wash and dithered shading (`World.ReskinSketchPoster`).
- **School rules poster** — the wall posters are replaced with a custom poster
  image.
- **Trenbolone Acetate notebooks** — notebook pickups and map icons become
  Trenbolone vials, the math minigame is skipped (the notebook is counted
  immediately, and the quarter after the 1st, the chase/spoop-mode start after
  the 2nd and the `Level_1_End` midi after the 7th still trigger), and the HUD
  counter reads `0/7 Trenbolone`.
- **Baldi states** — normal look below 2 notebooks, chase look (idle + hammer
  hit) at 2+ notebooks; the intro Happy Baldi is reskinned too.
- **Baldi speed scaling** — with the math minigame gone vanilla leaves Baldi at
  his base speed, so his speed now scales with the collected notebooks: 8.48
  at 2 notebooks (0.53 × the player's 16 sprint), +0.544 per notebook up to
  11.20 at 7 notebooks (0.70 × sprint), with the vanilla anger/slap cadence
  speeding up along the way (`Baldi.ScaleSpeedWithNotebooks` /
  `ChaseStartSpeedFraction` / `MaxSpeedFraction`).
- **Game-over screen** — the black caught-by-Baldi screen gets a rope image and
  an "Its Over!" caption that fades in, then holds 5 s before returning to the
  main menu.
- **All-notebooks darkness + flashlight** — after the 7th Trenbolone vial the
  school turns very dark (`Darkness.DarkBrightness` 0.12 of vanilla brightness)
  and an always-on flashlight cone in front of the player lights the way
  (`FlashlightBrightness` 0.55, 6 tiles long, 60° wide; not an item).
- **No red tint on the exit sequence** — the red lighting/skybox tint that
  built up as the elevators closed after all notebooks (`ElevatorClosed` +
  the gradual `LightChanger` sweep + the dark-red `standardDarkLevel` on the
  3rd elevator) is reverted (`Ending.RemoveRedTint`).
- **Math chalkboard reworded** — the classroom chalkboard (`Chk_Mathh`) now
  reads "Mog = More Mog =" with the same smaller "Mog" texts and the
  `Mog^Mog^Mog^…` superscript chain in the exact same layout/fonts
  (`World.ReskinMathChalkboard` / `World.MathChalkboardWord`, default `Mog`).
- **Detention chalkboard redrawn** — the "EVERYONE GETS DETENTION!!! I QUIT"
  chalkboard (`Chk_SoLong`) is replaced by `Reskin\posters\quit_chalkboard.png`
  reading "EVERYONE GETS MOGGED!!! I QUIT", rebuilt from the original board's
  own hand-drawn chalk glyphs so the style matches (`World.ReskinQuitChalkboard`).
- **Baldi teacher poster reskinned** — the "Baldi" poster in the principal's
  office now shows the current Baldi's face (the head of the mod's Baldi sprite)
  instead of the old portrait (`Reskin\posters\baldi_poster.png`) and its
  description reads "Baldi has changed from his past self. He seems so...
  sinister." (`World.ReskinBaldiPoster` / `World.BaldiPosterDescription`).
- **Voice clip replacements + new cue** — voice clips are replaced by loose
  audio files and one new cue is added: the title-screen greeting ("Welcome to
  Baldi's Basics in Education and Learning! That's me!", `BAL_MenuIntro`) uses
  `Reskin\audio\menu_greeting.mp3`; the goodbye played when the X exit button
  is pressed (`BAL_ThanksForPlaying`, `MainMenu.Quit`) uses
  `Reskin\audio\menu_exit.mp3`; Happy Baldi's first greeting in Classic story
  mode ("Oh, hi! Welcome to my schoolhouse!", `BAL_OhHi`) uses
  `Reskin\audio\classic_greeting.mp3`; the quarter giveaway after the 1st
  notebook in Classic story mode (the six `BAL_GetPrize1..6` lines) is
  replaced by the single `Reskin\audio\quarter.mp3`
  (`ClassicGameManager.SpawnQuarter` prefix queues one SoundObject with the
  new clip, no subtitles; Demo style keeps the vanilla lines); the locked
  yellow-door line ("You need to collect two notebooks before you can use
  these doors.", `BAL_Doors`) uses `Reskin\audio\doors.mp3`; and a new cue,
  `Reskin\audio\second_notebook.mp3`, plays when the 2nd notebook is collected
  (`ClassicGameManager.ActivateSpoopMode` postfix, 2D one-shot at Voice
  volume); and the all-seven-notebooks speech ("Congratulations! You found all
  seven notebooks! … Find a way out before I catch you! Hahahaaaaaa!",
  `BAL_AllNotebooksNull` / `BAL_AllNotebooksNorm`, played when the 7th notebook
  is collected) uses `Reskin\audio\all_notebooks.mp3`, and the screen shakes
  during the last second of that speech (`GameCamera.LateUpdate` postfix
  offsetting the main camera with Perlin noise; HUD stays still). All files
  are decoded at startup through Unity's audio loader into mod-owned `AudioClip.Create`
  clips, peak-normalised to 0.9 because the supplied clips are encoded much
  quieter than the game's voice lines (greeting 0.050 → ×17.87; exit 0.033 →
  ×26.93; classic greeting 0.135 → ×6.68; quarter 0.235 → ×3.83; doors 0.077 →
  ×11.75; second notebook 0.146 → ×6.15; all notebooks 0.369 → ×3.17, i.e.
  the 0.9 peak normalisation plus a ×1.3 loudness boost for the all-notebooks
  speech), and the
  six replacements are swapped in
  `LocalizationManager.GetLocalizedAudioClip`; subtitles, timing, the title
  music and the "wait for audio before quitting" flow stay vanilla.
  `Menu.ReskinMenuGreeting` / `MenuGreetingFile`, `Menu.ReskinMenuExit` /
  `MenuExitFile`, `Story.ReskinClassicGreeting` / `ClassicGreetingFile`,
  `Story.ReskinQuarter` / `QuarterFile`, `Story.ReskinDoors` / `DoorsFile`,
  `Story.SecondNotebookCue` / `SecondNotebookCueFile`,
  `Story.ReskinAllNotebooks` / `AllNotebooksFile`.
- **Jump rope minigame: Space bar jump + fixed instructions** — Playtime's
  jump rope minigame used to say "Press A to jump!" (the gamepad button name
  returned by `InputManager.GetInputButtonName("Interact")` for the localized
  `Hud_Playtime_Instructions` text) while actually jumping on the `Interact`
  action (left mouse button / gamepad A); the keyboard "A" key did nothing.
  The instructions now read "Time to jump rope!\nPress Space to jump!" and
  the jump input in `Jumprope.Update` is the Space bar
  (`Minigames.JumpRopeSpaceJump`; left mouse no longer jumps; item use and
  other `Interact` actions unchanged).
- **Look-back mechanic removed** — holding the LookBack button (Space by
  default) no longer turns the camera around; `Gameplay.RemoveLookBack`
  reports the `LookBack` action as never pressed, so the view stays forward
  (this also stops Space-bar jumps from triggering a look-back).

## Downloads

| Asset | Use |
|---|---|
| `BBCR.GeneticsPlus-v1.0.0-full.zip` | Complete drop-in (bundles BepInEx 5.4.23.6 x64). Extract into the game folder. |
| `BBCR.GeneticsPlus-v1.0.0.zip` | Mod only — requires BepInEx 5.4.23.6 x64 already installed. |
| `SHA256SUMS.txt` | SHA-256 checksums for both zips. |

## Install

1. Close the game.
2. Extract the zip into your game folder (`...\steamapps\common\Baldi's Basics Classic Remastered\`).
3. Launch the game normally.

Full instructions are in `INSTALL.txt` and `README.md` inside each zip.

## Requirements

- Baldi's Basics Classic Remastered (Steam, Windows; Unity 2020.3, Mono)
- BepInEx 5.4.23.6 x64 (bundled in the `-full` zip)

## Notes

- Unofficial fan mod — not affiliated with or endorsed by Basically Games.
  The mod ships no game files; it patches your own copy at runtime.
- Full feature/config documentation and build instructions are in `README.md`.
- Known limitation: other NPC reskins assign one sprite to every SpriteRenderer
  on the NPC (per-renderer support pending); the `RemoveNotebookMinigame`
  quarter/spoop calls mirror what vanilla's minigame code would do, including
  its behaviour if Happy Baldi's optional countdown already destroyed him.
