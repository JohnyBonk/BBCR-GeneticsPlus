BBCR-Genetics+ - asset folder
=============================

Drop PNG files here. Names are matched case-insensitively and must match the
in-game key (without the .png extension).

items\<ItemKey>.png
    Item slot icon. 128x128 works well. Check BepInEx\LogOutput.log for the
    exact ItemKey list printed at startup.

items\backgrounds\<backgroundName>.png
    Slot background image (uses the RawImage object's GameObject name).

characters\<Character>.png
    NPC sprite (Bald? etc.). Must be a single sprite; the mod assigns it
    to every SpriteRenderer on the NPC.

items\names.cfg
    Optional "ItemKey = Custom Name" overrides for the item title text.

audio\menu_greeting.mp3
    Main-menu greeting voice clip. Replaces Baldi's "Welcome to Baldi's Basics
    in Education and Learning! That's me!" line when the title screen loads.
    .mp3, .ogg and .wav work. Path can be changed with MenuGreetingFile in
    BepInEx\config\bbcr.geneticsplus.cfg.

audio\menu_exit.mp3
    Title-screen exit goodbye voice clip. Replaces the "Thanks for playing!"
    line played when the X (exit) button is pressed, before the game closes.
    .mp3, .ogg and .wav work. Path can be changed with MenuExitFile in
    BepInEx\config\bbcr.geneticsplus.cfg.

audio\classic_greeting.mp3
    Classic story mode greeting. Replaces Happy Baldi's first line ("Oh, hi!
    Welcome to my schoolhouse!") when a Classic story level starts.
    .mp3, .ogg and .wav work. Path can be changed with ClassicGreetingFile in
    BepInEx\config\bbcr.geneticsplus.cfg.

audio\quarter.mp3
    Classic story mode quarter giveaway. Replaces the six-line "You did
    great! Come here and get your prize!" sequence played after the 1st
    notebook. .mp3, .ogg and .wav work. Path can be changed with QuarterFile in
    BepInEx\config\bbcr.geneticsplus.cfg.

audio\doors.mp3
    Classic story mode locked-door line. Replaces "You need to collect two
    notebooks before you can use these doors." played when touching the yellow
    doors with fewer than 2 notebooks. .mp3, .ogg and .wav work. Path can be
    changed with DoorsFile in BepInEx\config\bbcr.geneticsplus.cfg.

audio\second_notebook.mp3
    New cue played when the 2nd notebook is collected (the moment the chase /
    spoop mode starts). .mp3, .ogg and .wav work. Path can be changed with
    SecondNotebookCueFile in BepInEx\config\bbcr.geneticsplus.cfg.

audio\all_notebooks.mp3
    Classic story mode all-7-notebooks speech. Replaces Baldi's "Congratulations!
    You found all seven notebooks! ... Find a way out before I catch you!
    Hahahaaaaaa!" when the 7th notebook is collected. .mp3, .ogg and .wav work.
    Path can be changed with AllNotebooksFile in BepInEx\config\bbcr.geneticsplus.cfg.

After changing files, restart the game.
