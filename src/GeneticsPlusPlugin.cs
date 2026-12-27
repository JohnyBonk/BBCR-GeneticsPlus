using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BBCR.GeneticsPlus
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class GeneticsPlusPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "bbcr.geneticsplus";
        public const string PluginName = "BBCR-Genetics+";
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log;
        internal static GeneticsPlusPlugin Instance;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> ReskinItemIcons;
        internal static ConfigEntry<bool> ReskinSlotBackgrounds;
        internal static ConfigEntry<bool> ReskinItemTitles;
        internal static ConfigEntry<bool> ReskinCharacterSprites;
        internal static ConfigEntry<bool> ReskinTitleScreen;
        internal static ConfigEntry<bool> ReskinMenuScreens;
        internal static ConfigEntry<bool> ReskinMenuGreeting;
        internal static ConfigEntry<string> MenuGreetingFile;
        internal static ConfigEntry<bool> ReskinMenuExit;
        internal static ConfigEntry<string> MenuExitFile;
        internal static ConfigEntry<bool> ReskinClassicGreeting;
        internal static ConfigEntry<string> ClassicGreetingFile;
        internal static ConfigEntry<bool> ReskinQuarter;
        internal static ConfigEntry<string> QuarterFile;
        internal static ConfigEntry<bool> ReskinDoors;
        internal static ConfigEntry<string> DoorsFile;
        internal static ConfigEntry<bool> SecondNotebookCue;
        internal static ConfigEntry<string> SecondNotebookCueFile;
        internal static ConfigEntry<bool> ReskinAllNotebooks;
        internal static ConfigEntry<string> AllNotebooksFile;
        internal static ConfigEntry<bool> ReskinStaminometer;
        internal static ConfigEntry<bool> ReskinRawMilkMachine;
        internal static ConfigEntry<bool> ReskinRulePosters;
        internal static ConfigEntry<bool> ReskinMathChalkboard;
        internal static ConfigEntry<string> MathChalkboardWord;
        internal static ConfigEntry<bool> ReskinQuitChalkboard;
        internal static ConfigEntry<bool> ReskinBaldiPoster;
        internal static ConfigEntry<string> BaldiPosterDescription;
        internal static ConfigEntry<bool> ReskinSketchPoster;
        internal static ConfigEntry<bool> ReskinGameOverScreen;
        internal static ConfigEntry<float> GameOverRopeOpacity;
        internal static ConfigEntry<bool> ReskinNotebooks;
        internal static ConfigEntry<bool> RemoveNotebookMinigame;
        internal static ConfigEntry<string> NotebookCounterLabel;
        internal static ConfigEntry<bool> ScaleBaldiSpeed;
        internal static ConfigEntry<float> BaldiChaseStartSpeedFraction;
        internal static ConfigEntry<float> BaldiMaxSpeedFraction;
        internal static ConfigEntry<bool> DarkenAfterNotebooks;
        internal static ConfigEntry<float> DarkBrightness;
        internal static ConfigEntry<bool> FlashlightEnabled;
        internal static ConfigEntry<float> FlashlightBrightness;
        internal static ConfigEntry<float> FlashlightRange;
        internal static ConfigEntry<float> FlashlightHalfAngle;
        internal static ConfigEntry<bool> RemoveEndingRedTint;
        internal static ConfigEntry<bool> JumpRopeSpaceJump;
        internal static ConfigEntry<bool> RemoveLookBack;

        private Harmony _harmony;
        internal static AssetStore Assets;

        private HappyBaldi _trackedHappyBaldi;
        private Dictionary<string, Texture2D> _baldiStateTextures;
        private float _nextHappyScan;
        private UnityEngine.UI.Image _titleImage;
        private float _nextTitleScan;
        private Material _milkMachineMat;
        private Material _milkMachineOutMat;
        private float _nextMilkScan;
        private readonly List<Canvas> _menuCanvases = new List<Canvas>();
        private readonly HashSet<Canvas> _menuActive = new HashSet<Canvas>();
        private float _nextMenuRescan;
        private float _nextMenuSweep;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            Enabled = Config.Bind("General", "Enabled", true, "Master switch for all reskins.");
            ReskinItemIcons = Config.Bind("Items", "ReskinItemIcons", true,
                "Replace item slot icons with PNGs from Reskin/items/<item-key>.png.");
            ReskinSlotBackgrounds = Config.Bind("Items", "ReskinSlotBackgrounds", true,
                "Replace slot background images with PNGs from Reskin/items/backgrounds/<background-name>.png.");
            ReskinItemTitles = Config.Bind("Items", "ReskinItemTitles", true,
                "Replace item display names via Reskin/items/names.cfg (ItemKey = Custom Name).");
            ReskinCharacterSprites = Config.Bind("Characters", "ReskinCharacterSprites", true,
                "Replace NPC sprite textures with PNGs from Reskin/characters/<character-name>.png.");
            ReskinTitleScreen = Config.Bind("Menu", "ReskinTitleScreen", true,
                "Replace the title screen artwork with Reskin/menu/title.png and render the PLAY!/X buttons in grayscale.");
            ReskinMenuScreens = Config.Bind("Menu", "ReskinMenuScreens", true,
                "Render the other menu screens (chalkboard menu, style select, mode select, options, how to play, credits, loading screen, pause menu) in grayscale to match the title screen.");
            ReskinMenuGreeting = Config.Bind("Menu", "ReskinMenuGreeting", true,
                "Replace the voice clip that greets the player on the main menu (Baldi's 'Welcome to Baldi's Basics in Education and Learning! That's me!') with the audio file configured in MenuGreetingFile.");
            MenuGreetingFile = Config.Bind("Menu", "MenuGreetingFile", "audio\\menu_greeting.mp3",
                "Audio file used for the main-menu greeting. Relative paths are resolved against the Reskin folder. Supported formats: .mp3, .ogg, .wav.");
            ReskinMenuExit = Config.Bind("Menu", "ReskinMenuExit", true,
                "Replace the goodbye voice clip that plays when the player presses the X (exit) button on the title screen (Baldi's 'Thanks for playing!' line, SoundObject BAL_ThanksForPlaying) with the audio file configured in MenuExitFile.");
            MenuExitFile = Config.Bind("Menu", "MenuExitFile", "audio\\menu_exit.mp3",
                "Audio file used for the title-screen exit goodbye. Relative paths are resolved against the Reskin folder. Supported formats: .mp3, .ogg, .wav.");
            ReskinClassicGreeting = Config.Bind("Story", "ReskinClassicGreeting", true,
                "Replace the first greeting in Classic story mode (Happy Baldi's 'Oh, hi! Welcome to my schoolhouse!', SoundObject BAL_OhHi) with the audio file configured in ClassicGreetingFile.");
            ClassicGreetingFile = Config.Bind("Story", "ClassicGreetingFile", "audio\\classic_greeting.mp3",
                "Audio file used for the Classic story mode greeting. Relative paths are resolved against the Reskin folder. Supported formats: .mp3, .ogg, .wav.");
            ReskinQuarter = Config.Bind("Story", "ReskinQuarter", true,
                "Replace the quarter giveaway audio in Classic story mode (the six-line 'You did great! Come here and get your prize!' sequence Happy Baldi plays after the 1st notebook, SoundObjects BAL_GetPrize1..6) with the single audio file configured in QuarterFile.");
            QuarterFile = Config.Bind("Story", "QuarterFile", "audio\\quarter.mp3",
                "Audio file used for the Classic story mode quarter giveaway. Relative paths are resolved against the Reskin folder. Supported formats: .mp3, .ogg, .wav.");
            ReskinDoors = Config.Bind("Story", "ReskinDoors", true,
                "Replace the locked yellow-door line in Classic story mode (Baldi's 'You need to collect two notebooks before you can use these doors.', SoundObject BAL_Doors) with the audio file configured in DoorsFile.");
            DoorsFile = Config.Bind("Story", "DoorsFile", "audio\\doors.mp3",
                "Audio file used for the locked yellow-door line. Relative paths are resolved against the Reskin folder. Supported formats: .mp3, .ogg, .wav.");
            SecondNotebookCue = Config.Bind("Story", "SecondNotebookCue", true,
                "Play a new audio cue when the player collects the 2nd notebook (the moment the chase/spoop mode starts): the audio file configured in SecondNotebookCueFile.");
            SecondNotebookCueFile = Config.Bind("Story", "SecondNotebookCueFile", "audio\\second_notebook.mp3",
                "Audio file played as the 2nd-notebook cue. Relative paths are resolved against the Reskin folder. Supported formats: .mp3, .ogg, .wav.");
            ReskinAllNotebooks = Config.Bind("Story", "ReskinAllNotebooks", true,
                "Replace the all-seven-notebooks speech in Classic story mode (Baldi's 'Congratulations! You found all seven notebooks! ... Find a way out before I catch you! Hahahaaaaaa!', SoundObjects BAL_AllNotebooksNull / BAL_AllNotebooksNorm, key Vfx_BAL_AllNotebooks1) with the audio file configured in AllNotebooksFile.");
            AllNotebooksFile = Config.Bind("Story", "AllNotebooksFile", "audio/all_notebooks.mp3",
                "Audio file used for the all-seven-notebooks speech. Relative paths are resolved against the Reskin folder. Supported formats: .mp3, .ogg, .wav.");
            ReskinStaminometer = Config.Bind("Hud", "ReskinStaminometer", true,
                "Replace the STAMINOMETER label artwork with Reskin/hud/staminometer.png (classic HUD) and Reskin/hud/authentic_border.png (authentic HUD) so it reads GOATAMETER.");
            ReskinRawMilkMachine = Config.Bind("World", "ReskinRawMilkMachine", true,
                "Replace the BSODA vending machine graphics with Reskin/machines/rawmilk_machine.png (and rawmilk_machine_out.png when sold out).");
            ReskinRulePosters = Config.Bind("World", "ReskinRulePosters", true,
                "Replace the 'School Rules!' wall posters with Reskin/posters/school_rules.png.");
            ReskinMathChalkboard = Config.Bind("World", "ReskinMathChalkboard", true,
                "Replace the 'Math' wording on the math chalkboard poster (Chk_Mathh, the chalkboard in the classroom: 'Math = More Math =' plus the smaller 'Math' texts and the Math^Math superscript chain) with MathChalkboardWord, keeping the same layout, fonts and sizes.");
            MathChalkboardWord = Config.Bind("World", "MathChalkboardWord", "Mog",
                "Word that replaces every 'Math' on that chalkboard (default 'Mog' -> 'Mog = More Mog ='). Leave empty or 'Math' to keep the vanilla text.");
            ReskinQuitChalkboard = Config.Bind("World", "ReskinQuitChalkboard", true,
                "Replace the detention chalkboard poster (Chk_SoLong: 'EVERYONE GETS DETENTION!!! I QUIT') with Reskin/posters/quit_chalkboard.png, which redraws it in the same hand-drawn chalk style as 'EVERYONE GETS MOGGED!!! I QUIT'.");
            ReskinBaldiPoster = Config.Bind("World", "ReskinBaldiPoster", true,
                "Reskin the 'Baldi' teacher poster (BaldiPoster): replace the old Baldi portrait with Reskin/posters/baldi_poster.png (the current Baldi's face) and the description text with BaldiPosterDescription.");
            BaldiPosterDescription = Config.Bind("World", "BaldiPosterDescription", "Baldi has changed from his past self. He seems so... sinister.",
                "Description shown on the Baldi poster (vanilla: 'Great teacher due to his incredible hearing abilities! ...'). Leave empty to keep the vanilla description.");
            ReskinSketchPoster = Config.Bind("World", "ReskinSketchPoster", true,
                "Replace the hand-drawn sketch poster (the 256x256 'what' texture) with Reskin/posters/sketch_poster.png, a pencil-style sketch of the reskinned creature on the same beige paper/blue-grey wash look.");
            ReskinGameOverScreen = Config.Bind("GameOver", "ReskinGameOverScreen", true,
                "Replace the black game-over screen with a rope and an 'Its Over!' caption (Reskin/gameover/rope.png). The caption fades in; after it is fully visible the game waits 5 seconds before returning to the main menu.");
            GameOverRopeOpacity = Config.Bind("GameOver", "RopeOpacity", 0.8f,
                new ConfigDescription("Opacity of the rope image on the game-over screen (1 = same visibility as the source image).", new AcceptableValueRange<float>(0f, 1f)));
            ReskinNotebooks = Config.Bind("Notebooks", "ReskinNotebooks", true,
                "Replace the notebook pickup sprite (and its map icon) with Reskin/notebooks/trenbolone.png.");
            RemoveNotebookMinigame = Config.Bind("Notebooks", "RemoveNotebookMinigame", true,
                "Skip the math minigame when a notebook is picked up: clicking it just counts it as a collected notebook.");
            NotebookCounterLabel = Config.Bind("Notebooks", "CounterLabel", "Trenbolone",
                "Text shown after the notebook counter, e.g. '0/7 Trenbolone' (vanilla is 'Notebooks'). Leave empty to keep the vanilla text.");
            ScaleBaldiSpeed = Config.Bind("Baldi", "ScaleSpeedWithNotebooks", true,
                "Scale Baldi's speed with the collected notebooks (vanilla leaves him at base speed once the math minigame is skipped). Untouched below 2 notebooks; at 2 notebooks the chase-start speed applies, rising with every further notebook up to the max at 7.");
            BaldiChaseStartSpeedFraction = Config.Bind("Baldi", "ChaseStartSpeedFraction", 0.53f,
                new ConfigDescription("Baldi's speed at 2 notebooks (chase start) as a fraction of the player's sprint (run) speed. 0.53 = 8.48 when the player walks at 10 and sprints at 16.", new AcceptableValueRange<float>(0.05f, 2f)));
            BaldiMaxSpeedFraction = Config.Bind("Baldi", "MaxSpeedFraction", 0.70f,
                new ConfigDescription("Baldi's speed at 7 notebooks as a fraction of the player's sprint (run) speed (0.70 = 11.2 with the vanilla 16 sprint). Notebooks 2..7 interpolate linearly between the two fractions, i.e. +0.544 speed per collected notebook.", new AcceptableValueRange<float>(0.05f, 2f)));
            DarkenAfterNotebooks = Config.Bind("Darkness", "DarkenAfterAllNotebooks", true,
                "After the player collects all 7 notebooks the school goes very dark and a flashlight beam in front of the player helps them see. Implemented as a multiplier on the game's per-tile lightmap; the HUD is untouched.");
            DarkBrightness = Config.Bind("Darkness", "DarkBrightness", 0.12f,
                new ConfigDescription("Brightness of tiles outside the flashlight beam while the darkness is active (0 = pitch black, 1 = vanilla brightness).", new AcceptableValueRange<float>(0f, 1f)));
            FlashlightEnabled = Config.Bind("Darkness", "FlashlightEnabled", true,
                "Enable the flashlight: a cone of light in front of the player, always on while the darkness is active (not an item).");
            FlashlightBrightness = Config.Bind("Darkness", "FlashlightBrightness", 0.55f,
                new ConfigDescription("Brightness of tiles in the middle of the flashlight beam (0 = no light, 1 = vanilla brightness; below 1 so the beam is not fully bright).", new AcceptableValueRange<float>(0f, 1f)));
            FlashlightRange = Config.Bind("Darkness", "FlashlightRange", 6f,
                new ConfigDescription("How far the flashlight beam reaches, in tiles (one tile = 10 units).", new AcceptableValueRange<float>(1f, 20f)));
            FlashlightHalfAngle = Config.Bind("Darkness", "FlashlightHalfAngle", 30f,
                new ConfigDescription("Half angle of the flashlight cone in degrees (30 = a 60 degree wide beam).", new AcceptableValueRange<float>(5f, 80f)));
            RemoveEndingRedTint = Config.Bind("Ending", "RemoveRedTint", true,
                "Remove the red lighting/skybox tint that builds up after all notebooks are collected as the elevators close during the exit sequence.");
            JumpRopeSpaceJump = Config.Bind("Minigames", "JumpRopeSpaceJump", true,
                "Playtime's jump rope minigame: jump with the Space bar instead of the Interact button (left mouse / gamepad A) and change its instruction text from 'Press A to jump!' to 'Press Space to jump!'.");
            RemoveLookBack = Config.Bind("Gameplay", "RemoveLookBack", true,
                "Remove the look-back mechanic: holding the LookBack button no longer turns the camera around (the game stays in the forward view).");

            string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            Assets = new AssetStore(Path.Combine(pluginDir, "Reskin"));
            gameObject.AddComponent<DeathScreenController>();
            gameObject.AddComponent<DarknessController>();

            SceneManager.sceneLoaded += OnSceneLoaded;

            _harmony = new Harmony(PluginGuid);
            var patchTypes = new[]
            {
                typeof(HudManagerUpdateItemIconPatch),
                typeof(HudManagerSetItemSelectPatch),
                typeof(HudManagerAwakePatch),
                typeof(NpcAwakePatch),
                typeof(PickupStartPatch),
                typeof(PickupAssignItemPatch),
                typeof(BsodaUsePatch),
                typeof(RulesPosterPatch),
                typeof(GameOverEndGamePatch),
                typeof(GameOverReturnToMenuPatch),
                typeof(NotebookStartPatch),
                typeof(NotebookMapIconPatch),
                typeof(NoMathMinigamePatch),
                typeof(NotebookCounterLabelPatch),
                typeof(BaldiSpeedPatch),
                typeof(LightingUpdateDarknessPatch),
                typeof(ElevatorClosedRedTintPatch),
                typeof(EndingLightChangerPatch),
                typeof(ChalkboardMathTextPatch),
                typeof(QuitChalkboardPosterPatch),
                typeof(QuitChalkboardPosterRandomPatch),
                typeof(BaldiPosterTexturePatch),
                typeof(BaldiPosterDescriptionPatch),
                typeof(BootsUseAnimationPatch),
                typeof(SketchPosterPatch),
                typeof(VoiceOverridePatch),
                typeof(QuarterAudioPatch),
                typeof(SpoopCuePatch),
                typeof(GameCameraLateUpdatePatch),
                typeof(JumpRopeInstructionsPatch),
                typeof(JumpRopeSpaceJumpPatch),
                typeof(LookBackInputPatch),
            };
            foreach (Type patchType in patchTypes)
            {
                _harmony.PatchAll(patchType);
                Log.LogInfo($"Harmony patch applied: {patchType.Name}");
            }

            Log.LogInfo($"{PluginName} {PluginVersion} initialised. Reskin root: {Assets.Root}");
            Log.LogInfo($"Loaded {Assets.ItemCount} item sprite(s), {Assets.SlotBackgroundCount} slot background(s), {Assets.CharacterCount} character sprite(s).");
#if DEBUG_VIEW
            gameObject.AddComponent<DebugView>();
            Log.LogInfo("DEBUG_VIEW build: DebugView attached.");
#endif
        }

        private void Start()
        {
            VoiceOverrides.BeginLoad(this);
        }

        private void Update()
        {
            if (!Enabled.Value) return;
            if (ReskinCharacterSprites.Value) UpdateHappyBaldi();
            if (ReskinTitleScreen.Value) UpdateTitleScreen();
            if (ReskinRawMilkMachine.Value) UpdateRawMilkMachine();
            if (ReskinStaminometer.Value) StaminometerReskin.UpdateAuthenticBorder();
        }

        // LateUpdate so a menu canvas that was just switched on during this frame gets desaturated
        // before it is rendered for the first time.
        private void LateUpdate()
        {
            if (!Enabled.Value) return;
            if (ReskinMenuScreens.Value) UpdateMenuMonochrome();
        }

        private void UpdateMenuMonochrome()
        {
            if (Time.unscaledTime >= _nextMenuRescan)
            {
                _nextMenuRescan = Time.unscaledTime + 0.5f;
                CollectMenuCanvases();
            }
            bool sweep = Time.unscaledTime >= _nextMenuSweep;
            if (sweep) _nextMenuSweep = Time.unscaledTime + 0.1f;

            for (int i = 0; i < _menuCanvases.Count; i++)
            {
                Canvas canvas = _menuCanvases[i];
                if (canvas == null) continue;
                if (!canvas.gameObject.activeInHierarchy)
                {
                    _menuActive.Remove(canvas);
                    continue;
                }
                bool newlyActive = _menuActive.Add(canvas);
                if (!newlyActive && !sweep) continue;
                try
                {
                    MenuMonochromeReskin.Enforce(canvas);
                }
                catch (Exception ex)
                {
                    Log.LogWarning("[MenuMonochrome] enforce failed on '" + canvas.name + "': " + ex.Message);
                }
            }
        }

        private void CollectMenuCanvases()
        {
            _menuCanvases.Clear();
            Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas == null || !canvas.gameObject.scene.IsValid()) continue;
                if (MenuMonochromeReskin.IsTargetCanvas(canvas)) _menuCanvases.Add(canvas);
            }
        }

        private void UpdateRawMilkMachine()
        {
            Texture2D tex = Assets.RawMilkMachine;
            Texture2D texOut = Assets.RawMilkMachineOut;
            if (tex == null && texOut == null) return;

            bool normalOk = tex == null || _milkMachineMat != null;
            bool outOk = texOut == null || _milkMachineOutMat != null;
            if (normalOk && outOk)
            {
                if (tex != null && !ReferenceEquals(_milkMachineMat.mainTexture, tex)) SetMaterialTexture(_milkMachineMat, tex);
                if (texOut != null && !ReferenceEquals(_milkMachineOutMat.mainTexture, texOut)) SetMaterialTexture(_milkMachineOutMat, texOut);
                return;
            }

            if (Time.unscaledTime < _nextMilkScan) return;
            _nextMilkScan = Time.unscaledTime + 0.5f;

            Material[] materials = Resources.FindObjectsOfTypeAll<Material>();
            for (int i = 0; i < materials.Length; i++)
            {
                Material m = materials[i];
                if (m == null) continue;
                if (tex != null && _milkMachineMat == null && m.name == "BSODAMachine")
                {
                    _milkMachineMat = m;
                    SetMaterialTexture(m, tex);
                    Log.LogInfo("[RawMilkMachine] replaced BSODA machine texture");
                }
                else if (texOut != null && _milkMachineOutMat == null && m.name == "BSODAMachine_Out")
                {
                    _milkMachineOutMat = m;
                    SetMaterialTexture(m, texOut);
                    Log.LogInfo("[RawMilkMachine] replaced BSODA machine out-of-stock texture");
                }
            }
        }

        private static void SetMaterialTexture(Material m, Texture2D tex)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        private void UpdateHappyBaldi()
        {
            if (_trackedHappyBaldi != null) return;

            if (_baldiStateTextures == null)
            {
                Dictionary<string, Texture2D> states;
                if (!Assets.CharacterStateTextures.TryGetValue("Baldi", out states) || !states.ContainsKey("normal")) return;
                _baldiStateTextures = states;
            }

            if (Time.unscaledTime < _nextHappyScan) return;
            _nextHappyScan = Time.unscaledTime + 0.2f;

            HappyBaldi happy = FindObjectOfType<HappyBaldi>();
            if (happy == null) return;

            SpriteRenderer renderer = HarmonyReflection.GetField<SpriteRenderer>(happy, "sprite");
            if (renderer == null) renderer = happy.GetComponentInChildren<SpriteRenderer>(true);
            if (renderer == null) return;

            _trackedHappyBaldi = happy;
            HappyBaldiReskinController controller = happy.gameObject.AddComponent<HappyBaldiReskinController>();
            controller.Init(renderer, _baldiStateTextures);
            Log.LogInfo("[HappyBaldiReskin] attached to intro HappyBaldi");
        }

        private void UpdateTitleScreen()
        {
            Sprite sprite = Assets.TitleScreen;
            if (sprite == null) return;

            if (_titleImage != null)
            {
                if (!ReferenceEquals(_titleImage.sprite, sprite)) _titleImage.sprite = sprite;
                return;
            }

            if (Time.unscaledTime < _nextTitleScan) return;
            _nextTitleScan = Time.unscaledTime + 0.2f;
            ApplyTitleScreenIfPresent();
        }

        // Runs as soon as the new scene is loaded (before its first frame is rendered), so the
        // menu's fade/dither transition never captures the vanilla title artwork.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (DeathScreenController.Instance != null) DeathScreenController.Instance.NotifySceneLoaded();
            if (!Enabled.Value) return;
            if (ReskinTitleScreen.Value) ApplyTitleScreenIfPresent();
            if (ReskinMenuScreens.Value)
            {
                _menuCanvases.Clear();
                _menuActive.Clear();
                _nextMenuRescan = 0f;
            }
        }

        private void ApplyTitleScreenIfPresent()
        {
            Sprite sprite = Assets.TitleScreen;
            if (sprite == null) return;

            UnityEngine.UI.Image[] images = Resources.FindObjectsOfTypeAll<UnityEngine.UI.Image>();
            for (int i = 0; i < images.Length; i++)
            {
                UnityEngine.UI.Image image = images[i];
                if (image == null || image.name != "Image") continue;
                Transform parent = image.transform.parent;
                if (parent == null || parent.name != "Title" || parent.GetComponent<Canvas>() == null) continue;

                _titleImage = image;
                image.sprite = sprite;
                TitleScreenReskin.ApplyButtons(parent);
                TitleScreenReskin.HideCopyrightAndVersion(parent);
                Log.LogInfo($"[TitleReskin] applied '{sprite.name}' to title screen artwork");
                return;
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _harmony?.UnpatchSelf();
        }
    }

    internal sealed class AssetStore
    {
        public readonly string Root;
        public readonly string ItemsDir;
        public readonly string CharactersDir;
        public readonly string MenuDir;
        public readonly string MachinesDir;
        public readonly string HudDir;
        public readonly string PostersDir;
        public readonly string GameOverDir;
        public readonly string NotebooksDir;
        public readonly Sprite TitleScreen;
        public readonly Sprite BsodaSpray;
        public readonly Sprite GameOverRope;
        public readonly Texture2D RawMilkMachine;
        public readonly Texture2D RawMilkMachineOut;
        public readonly Texture2D Staminometer;
        public readonly Texture2D AuthenticBorder;
        public readonly Texture2D RulesPoster;
        public readonly Texture2D QuitChalkboard;
        public readonly Texture2D BaldiPoster;
        public readonly Texture2D SketchPoster;
        public readonly Texture2D NotebookVial;
        public readonly Texture2D NotebookVialIcon;
        public readonly Dictionary<string, Sprite> Items = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, Sprite> Characters = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, Sprite> SlotBackgrounds = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, string> ItemNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, Dictionary<string, Texture2D>> CharacterStateTextures = new Dictionary<string, Dictionary<string, Texture2D>>(StringComparer.OrdinalIgnoreCase);

        public int ItemCount => Items.Count;
        public int SlotBackgroundCount => SlotBackgrounds.Count;
        public int CharacterCount => Characters.Count;

        public AssetStore(string root)
        {
            Root = root;
            ItemsDir = Path.Combine(root, "items");
            CharactersDir = Path.Combine(root, "characters");
            MenuDir = Path.Combine(root, "menu");
            MachinesDir = Path.Combine(root, "machines");
            HudDir = Path.Combine(root, "hud");
            PostersDir = Path.Combine(root, "posters");
            GameOverDir = Path.Combine(root, "gameover");
            NotebooksDir = Path.Combine(root, "notebooks");

            LoadSpriteFolder(ItemsDir, Items, "item");
            LoadSpriteFolder(Path.Combine(ItemsDir, "backgrounds"), SlotBackgrounds, "slot background");
            LoadSpriteFolder(CharactersDir, Characters, "character");
            LoadCharacterStateFolders();
            LoadNameOverrides(Path.Combine(ItemsDir, "names.cfg"));
            TitleScreen = LoadSingleSprite(Path.Combine(MenuDir, "title.png"), "title screen artwork");
            BsodaSpray = LoadSingleSprite(Path.Combine(ItemsDir, "bsoda_spray.png"), "Bsoda spray sprite");
            RawMilkMachine = LoadSingleTexture(Path.Combine(MachinesDir, "rawmilk_machine.png"), "raw milk machine texture");
            RawMilkMachineOut = LoadSingleTexture(Path.Combine(MachinesDir, "rawmilk_machine_out.png"), "raw milk machine out-of-stock texture");
            Staminometer = LoadClampedTexture(Path.Combine(HudDir, "staminometer.png"), "staminometer HUD texture");
            AuthenticBorder = LoadClampedTexture(Path.Combine(HudDir, "authentic_border.png"), "authentic HUD border texture");
            RulesPoster = LoadSingleTexture(Path.Combine(PostersDir, "school_rules.png"), "school rules poster texture");
            QuitChalkboard = LoadSingleTexture(Path.Combine(PostersDir, "quit_chalkboard.png"), "quit chalkboard poster texture");
            BaldiPoster = LoadSingleTexture(Path.Combine(PostersDir, "baldi_poster.png"), "Baldi poster texture");
            SketchPoster = LoadSingleTexture(Path.Combine(PostersDir, "sketch_poster.png"), "sketch poster texture");
            GameOverRope = LoadSingleSprite(Path.Combine(GameOverDir, "rope.png"), "game-over rope sprite");
            NotebookVial = LoadClampedTexture(Path.Combine(NotebooksDir, "trenbolone.png"), "notebook (Trenbolone) texture");
            NotebookVialIcon = LoadClampedTexture(Path.Combine(NotebooksDir, "trenbolone_icon.png"), "notebook map icon texture");
        }

        private static Texture2D LoadClampedTexture(string file, string label)
        {
            if (!File.Exists(file)) return null;
            Texture2D tex = LoadTexture(file);
            if (tex != null) GeneticsPlusPlugin.Log.LogInfo($"Loaded {label} from {file}");
            return tex;
        }

        private static Texture2D LoadSingleTexture(string file, string label)
        {
            if (!File.Exists(file)) return null;
            Texture2D tex = LoadTexture(file);
            if (tex != null)
            {
                // Machine meshes use tiled UVs (outside 0..1) and poster quads rely on Repeat too; without it
                // those surfaces don't sample the texture correctly.
                tex.wrapMode = TextureWrapMode.Repeat;
                GeneticsPlusPlugin.Log.LogInfo($"Loaded {label} from {file}");
            }
            return tex;
        }

        private static Sprite LoadSingleSprite(string file, string label)
        {
            if (!File.Exists(file)) return null;
            Sprite sprite = LoadSprite(file);
            if (sprite != null) GeneticsPlusPlugin.Log.LogInfo($"Loaded {label} from {file}");
            return sprite;
        }

        private void LoadCharacterStateFolders()
        {
            if (!Directory.Exists(CharactersDir)) return;
            foreach (string dir in Directory.GetDirectories(CharactersDir))
            {
                string characterName = Path.GetFileName(dir);
                var states = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
                foreach (string file in Directory.GetFiles(dir, "*.png", SearchOption.TopDirectoryOnly))
                {
                    string stateKey = Path.GetFileNameWithoutExtension(file);
                    Texture2D tex = LoadTexture(file);
                    if (tex == null) continue;
                    states[stateKey] = tex;
                }
                if (states.Count == 0) continue;
                CharacterStateTextures[characterName] = states;
                GeneticsPlusPlugin.Log.LogInfo($"Loaded {states.Count} state sprite(s) for character '{characterName}' from {dir}");
            }
        }

        private void LoadSpriteFolder(string dir, Dictionary<string, Sprite> target, string label)
        {
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
                return;
            }

            foreach (string file in Directory.GetFiles(dir, "*.png", SearchOption.TopDirectoryOnly))
            {
                string key = Path.GetFileNameWithoutExtension(file);
                Sprite sprite = LoadSprite(file);
                if (sprite == null) continue;
                target[key] = sprite;
            }

            if (target.Count > 0)
                GeneticsPlusPlugin.Log.LogInfo($"Loaded {target.Count} {label} sprite(s) from {dir}");
        }

        private void LoadNameOverrides(string path)
        {
            if (!File.Exists(path)) return;
            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                if (key.Length > 0 && value.Length > 0)
                    ItemNames[key] = value;
            }
            if (ItemNames.Count > 0)
                GeneticsPlusPlugin.Log.LogInfo($"Loaded {ItemNames.Count} item name override(s) from {path}");
        }

        private static Texture2D LoadTexture(string file)
        {
            try
            {
                byte[] data = File.ReadAllBytes(file);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(data, false))
                {
                    GeneticsPlusPlugin.Log.LogWarning($"Could not decode image: {file}");
                    return null;
                }
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                tex.name = Path.GetFileNameWithoutExtension(file);
                return tex;
            }
            catch (Exception ex)
            {
                GeneticsPlusPlugin.Log.LogWarning($"Failed to load texture {file}: {ex.Message}");
                return null;
            }
        }

        private static Sprite LoadSprite(string file)
        {
            Texture2D tex = LoadTexture(file);
            if (tex == null) return null;
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = tex.name;
            return sprite;
        }
    }

    internal static class ItemLookup
    {
        public static ItemObject[] ItemsFor(HudManager hud)
        {
            int playerNumber = hud != null ? hud.hudNum : 0;
            CoreGameManager cgm = CoreGameManager.Instance;
            if (cgm == null) return null;
            PlayerManager pm = cgm.GetPlayer(playerNumber);
            if (pm == null || pm.itm == null) return null;
            return pm.itm.items;
        }

        public static string ItemKey(ItemObject item)
        {
            if (item == null) return null;
            if (!string.IsNullOrEmpty(item.nameKey)) return item.nameKey;
            return item.itemType.ToString();
        }

        public static Sprite ResolveItemSprite(ItemObject item)
        {
            if (item == null) return null;
            Sprite found;

            string nameKey = item.nameKey;
            if (!string.IsNullOrEmpty(nameKey) && GeneticsPlusPlugin.Assets.Items.TryGetValue(nameKey, out found))
                return found;

            string enumName = item.itemType.ToString();
            if (!string.IsNullOrEmpty(enumName) && GeneticsPlusPlugin.Assets.Items.TryGetValue(enumName, out found))
                return found;

            if (!string.IsNullOrEmpty(nameKey) && GeneticsPlusPlugin.Assets.Items.TryGetValue(Normalize(nameKey), out found))
                return found;

            return null;
        }

        private static readonly Dictionary<ItemObject, Sprite> LargeSpriteCache = new Dictionary<ItemObject, Sprite>();
        private static readonly Dictionary<string, Sprite> SizedSpriteCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        public static Sprite ResolveLargeSprite(ItemObject item, Sprite vanillaReference)
        {
            if (item == null) return null;
            Sprite source = ResolveItemSprite(item);
            if (source == null) return null;

            Sprite cached;
            if (LargeSpriteCache.TryGetValue(item, out cached) && cached != null) return cached;

            Sprite sized = BuildSizedSprite(source, vanillaReference, source.name + "_world");
            if (sized != null) LargeSpriteCache[item] = sized;
            return sized;
        }

        public static Sprite ResolveProjectileSprite(Sprite source, Sprite vanillaReference)
        {
            if (source == null) return null;
            string key = vanillaReference != null ? vanillaReference.name : "null";
            Sprite cached;
            if (SizedSpriteCache.TryGetValue(key, out cached) && cached != null) return cached;

            Sprite sized = BuildSizedSprite(source, vanillaReference, source.name + "_world");
            if (sized != null) SizedSpriteCache[key] = sized;
            return sized;
        }

        // Builds a sprite from our texture with the same world size as the vanilla sprite it replaces.
        public static Sprite BuildSizedSprite(Sprite source, Sprite vanillaReference, string name)
        {
            if (source == null || source.texture == null) return null;
            Texture2D tex = source.texture;
            float worldSize = 0f;
            if (vanillaReference != null)
            {
                Bounds b = vanillaReference.bounds;
                worldSize = Mathf.Max(b.size.x, b.size.y);
            }
            if (worldSize <= 0.001f) worldSize = 1f;
            float ppu = Mathf.Max(tex.width, tex.height) / worldSize;
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        public static void ApplyPickupSprite(Pickup pickup)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinItemIcons.Value) return;
            if (pickup == null || pickup.item == null || pickup.itemSprite == null) return;

            Sprite vanilla = pickup.itemSprite.sprite != null ? pickup.itemSprite.sprite : pickup.item.itemSpriteLarge;
            Sprite replacement = ResolveLargeSprite(pickup.item, vanilla);
            if (replacement != null) pickup.itemSprite.sprite = replacement;
        }

        private static string Normalize(string key)
        {
            if (string.IsNullOrEmpty(key)) return key;
            var sb = new System.Text.StringBuilder(key.Length);
            foreach (char c in key)
            {
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }
    }

    [HarmonyPatch(typeof(HudManager), "UpdateItemIcon")]
    internal static class HudManagerUpdateItemIconPatch
    {
        private static void Prefix(HudManager __instance, int value, ref Sprite sprite)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinItemIcons.Value) return;

            ItemObject[] items = ItemLookup.ItemsFor(__instance);
            if (items == null || value < 0 || value >= items.Length) return;

            Sprite replacement = ItemLookup.ResolveItemSprite(items[value]);
            if (replacement != null) sprite = replacement;
        }
    }

    [HarmonyPatch(typeof(HudManager), "SetItemSelect")]
    internal static class HudManagerSetItemSelectPatch
    {
        private static void Postfix(HudManager __instance, int value, string key)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinItemTitles.Value) return;

            TMP_Text title = HarmonyReflection.GetField<TMP_Text>(__instance, "itemTitle");
            if (title == null) return;

            ItemObject[] items = ItemLookup.ItemsFor(__instance);
            if (items != null && value >= 0 && value < items.Length && items[value] != null)
            {
                string itemKey = ItemLookup.ItemKey(items[value]);
                string custom;
                if (!string.IsNullOrEmpty(itemKey) && GeneticsPlusPlugin.Assets.ItemNames.TryGetValue(itemKey, out custom))
                {
                    title.text = custom;
                    return;
                }
            }

            string byKey;
            if (!string.IsNullOrEmpty(key) && GeneticsPlusPlugin.Assets.ItemNames.TryGetValue(key, out byKey))
                title.text = byKey;
        }
    }

    [HarmonyPatch(typeof(HudManager), "Awake")]
    internal static class HudManagerAwakePatch
    {
        private static void Postfix(HudManager __instance)
        {
            if (!GeneticsPlusPlugin.Enabled.Value) return;

            if (GeneticsPlusPlugin.ReskinSlotBackgrounds.Value)
            {
                RawImage[] backgrounds = HarmonyReflection.GetField<RawImage[]>(__instance, "itemBackgrounds");
                if (backgrounds != null)
                {
                    for (int i = 0; i < backgrounds.Length; i++)
                    {
                        RawImage bg = backgrounds[i];
                        if (bg == null || string.IsNullOrEmpty(bg.name)) continue;

                        Sprite replacement;
                        if (GeneticsPlusPlugin.Assets.SlotBackgrounds.TryGetValue(bg.name, out replacement))
                        {
                            bg.texture = replacement.texture;
                            bg.uvRect = new Rect(0f, 0f, 1f, 1f);
                        }
                    }
                }
            }

            if (GeneticsPlusPlugin.ReskinStaminometer.Value) StaminometerReskin.Apply(__instance);
        }
    }

    [HarmonyPatch(typeof(NPC), "Awake")]
    internal static class NpcAwakePatch
    {
        private static void Postfix(NPC __instance)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinCharacterSprites.Value) return;

            string characterKey = __instance.Character.ToString();

            Dictionary<string, Texture2D> stateTextures;
            if (GeneticsPlusPlugin.Assets.CharacterStateTextures.TryGetValue(characterKey, out stateTextures))
            {
                Baldi baldi = __instance as Baldi;
                if (baldi != null)
                {
                    BaldiStateController controller = __instance.gameObject.AddComponent<BaldiStateController>();
                    controller.Init(baldi, stateTextures);
                    return;
                }
            }

            Sprite replacement;
            if (!GeneticsPlusPlugin.Assets.Characters.TryGetValue(characterKey, out replacement)) return;

            SpriteRenderer[] renderers = __instance.spriteRenderer;
            if (renderers == null) return;

            foreach (SpriteRenderer sr in renderers)
            {
                if (sr != null) sr.sprite = replacement;
            }
        }
    }

    [HarmonyPatch(typeof(Pickup), "Start")]
    internal static class PickupStartPatch
    {
        private static void Postfix(Pickup __instance)
        {
            ItemLookup.ApplyPickupSprite(__instance);
        }
    }

    [HarmonyPatch(typeof(Pickup), "AssignItem")]
    internal static class PickupAssignItemPatch
    {
        private static void Postfix(Pickup __instance)
        {
            ItemLookup.ApplyPickupSprite(__instance);
        }
    }

    [HarmonyPatch(typeof(ITM_BSODA), "Use")]
    internal static class BsodaUsePatch
    {
        private static void Postfix(ITM_BSODA __instance)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinItemIcons.Value) return;
            if (__instance == null) return;
            Sprite spray = GeneticsPlusPlugin.Assets.BsodaSpray;
            if (spray == null) return;

            SpriteRenderer[] renderers = __instance.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null || sr.sprite == null) continue;
                Sprite replacement = ItemLookup.ResolveProjectileSprite(spray, sr.sprite);
                if (replacement != null) sr.sprite = replacement;
            }
        }
    }
}
