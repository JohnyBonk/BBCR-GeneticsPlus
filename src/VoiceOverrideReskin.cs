using System;
using System.Collections;
using System.IO;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// One replaceable voice clip: the vanilla SoundObject is matched by name / soundKey / clip name and its clip
    /// is swapped for the audio file configured in the matching [Menu]/[Story] config entry.
    /// </summary>
    internal sealed class VoiceOverrideClip
    {
        public readonly string Tag;
        public readonly string[] VanillaObjects;
        public readonly string[] VanillaKeys;
        public readonly string VanillaClipName;
        public readonly float LoudnessBoost;
        private readonly Func<bool> _toggle;
        public AudioClip CustomClip;
        public string LoadedFrom;

        public VoiceOverrideClip(string tag, Func<bool> toggle, string[] vanillaObjects, string[] vanillaKeys, string vanillaClipName, float loudnessBoost = 1f)
        {
            Tag = tag;
            _toggle = toggle;
            VanillaObjects = vanillaObjects;
            VanillaKeys = vanillaKeys;
            VanillaClipName = vanillaClipName;
            LoudnessBoost = loudnessBoost;
        }

        public bool IsEnabled => _toggle != null && _toggle();

        public bool Matches(SoundObject sound)
        {
            if (sound == null) return false;
            if (VanillaObjects != null && Array.IndexOf(VanillaObjects, sound.name) >= 0) return true;
            if (VanillaKeys != null && Array.IndexOf(VanillaKeys, sound.soundKey) >= 0) return true;
            return !string.IsNullOrEmpty(VanillaClipName) && sound.soundClip != null && sound.soundClip.name == VanillaClipName;
        }
    }

    /// <summary>
    /// Replaces voice clips with loose audio files:
    ///  - "greeting" (Menu.ReskinMenuGreeting / MenuGreetingFile): title-screen greeting SoundObject BAL_MenuIntro
    ///    ("Welcome to Baldi's Basics in Education and Learning! That's me!", keys Vfx_BAL_MenuIntro1/2), played
    ///    1.5 s after the main menu appears through AudioManager.PlaySingle.
    ///  - "exit" (Menu.ReskinMenuExit / MenuExitFile): title-screen goodbye SoundObject BAL_ThanksForPlaying
    ///    (key Vfx_BAL_ThanksForPlaying), played by MainMenu.Quit through the AudioManager queue when the X
    ///    (exit) button is pressed.
    ///  - "classic-greeting" (Story.ReskinClassicGreeting / ClassicGreetingFile): Happy Baldi's first greeting in
    ///    Classic story mode, SoundObject BAL_OhHi (key Vfx_BAL_OhHi, "Oh, hi! Welcome to my schoolhouse!"), played
    ///    by HappyBaldi.PlayIntroAudio through AudioManager.PlaySingle.
    ///  - "quarter" (Story.ReskinQuarter / QuarterFile): the quarter giveaway after the 1st notebook in Classic
    ///    story mode. ClassicGameManager.SpawnQuarter activates Happy Baldi's quarter pickup and queues the six
    ///    vanilla BAL_GetPrize1..6 lines on Happy Baldi's AudioManager; QuarterAudioPatch replaces that queue with
    ///    a single SoundObject holding the custom clip (no subtitles).
    ///  - "doors" (Story.ReskinDoors / DoorsFile): the locked yellow-door line in Classic story mode, SoundObject
    ///    BAL_Doors (key Vfx_BAL_Doors: "You need to collect two notebooks before you can use these doors."),
    ///    played by ClassicSwingDoor.OnTriggerEnter through the door's AudioManager queue while fewer than two
    ///    notebooks are collected.
    ///  - "second-notebook" (Story.SecondNotebookCue / SecondNotebookCueFile): a new cue (no vanilla SoundObject)
    ///    played by SpoopCuePatch when ClassicGameManager.ActivateSpoopMode runs, i.e. the moment the 2nd notebook
    ///    (Trenbolone vial) is collected and the chase starts.
    ///  - "all-notebooks" (Story.ReskinAllNotebooks / AllNotebooksFile): the all-seven-notebooks speech in Classic
    ///    story mode, SoundObjects BAL_AllNotebooksNull / BAL_AllNotebooksNorm (key Vfx_BAL_AllNotebooks1:
    ///    "Congratulations! You found all seven notebooks! ... Find a way out before I catch you! Hahahaaaaaa!"),
    ///    played by ClassicGameManager.AllNotebooks through CoreGameManager.audMan.PlaySingle when the 7th
    ///    notebook is collected (which also opens the elevators).
    /// The files are decoded once at startup through Unity's own audio loader (UnityWebRequestMultimedia ->
    /// DownloadHandlerAudioClip); the PCM is copied into an AudioClip.Create clip owned by the mod (the
    /// DownloadHandlerAudioClip clip loses its sample data once its request is disposed) and peak-normalised to 0.9
    /// (max x64 boost), because the supplied clips are encoded very quietly compared to the game's voice lines;
    /// a clip can additionally set LoudnessBoost (all-notebooks x1.3, peaks clamped at full scale).
    /// All the matched vanilla sounds are Voice lines, which every AudioManager playback path (PlaySingle and the
    /// PlayQueue queue) resolves through LocalizationManager.GetLocalizedAudioClip(SoundObject), so a prefix on
    /// that method hands back the custom clips and leaves every other sound untouched.
    /// </summary>
    internal static class VoiceOverrides
    {
        public static readonly VoiceOverrideClip MenuGreeting = new VoiceOverrideClip(
            "greeting",
            () => GeneticsPlusPlugin.ReskinMenuGreeting.Value,
            new[] { "BAL_MenuIntro" },
            new[] { "Vfx_BAL_MenuIntro1", "Vfx_BAL_MenuIntro2" },
            "BAL_MenuIntro");

        public static readonly VoiceOverrideClip MenuExit = new VoiceOverrideClip(
            "exit",
            () => GeneticsPlusPlugin.ReskinMenuExit.Value,
            new[] { "BAL_ThanksForPlaying" },
            new[] { "Vfx_BAL_ThanksForPlaying" },
            "BAL_ThanksForPlaying");

        public static readonly VoiceOverrideClip ClassicGreeting = new VoiceOverrideClip(
            "classic-greeting",
            () => GeneticsPlusPlugin.ReskinClassicGreeting.Value,
            new[] { "BAL_OhHi" },
            new[] { "Vfx_BAL_OhHi" },
            "BAL_OhHi");

        public static readonly VoiceOverrideClip ClassicDoors = new VoiceOverrideClip(
            "doors",
            () => GeneticsPlusPlugin.ReskinDoors.Value,
            new[] { "BAL_Doors" },
            new[] { "Vfx_BAL_Doors" },
            "BAL_Doors");

        // Not matched in GetLocalizedAudioClip: QuarterAudioPatch queues a custom SoundObject holding this clip.
        public static readonly VoiceOverrideClip Quarter = new VoiceOverrideClip(
            "quarter",
            () => GeneticsPlusPlugin.ReskinQuarter.Value,
            new string[0], new string[0], "");

        // Not matched in GetLocalizedAudioClip: SpoopCuePatch plays this clip on its own AudioSource.
        public static readonly VoiceOverrideClip SecondNotebookCue = new VoiceOverrideClip(
            "second-notebook",
            () => GeneticsPlusPlugin.SecondNotebookCue.Value,
            new string[0], new string[0], "");

        // 30% louder than the plain peak normalisation (peaks are clamped at full scale).
        public static readonly VoiceOverrideClip AllNotebooks = new VoiceOverrideClip(
            "all-notebooks",
            () => GeneticsPlusPlugin.ReskinAllNotebooks.Value,
            new[] { "BAL_AllNotebooksNull", "BAL_AllNotebooksNorm" },
            new[] { "Vfx_BAL_AllNotebooks1" },
            "",
            1.3f);

        public static readonly VoiceOverrideClip[] All = { MenuGreeting, MenuExit, ClassicGreeting, ClassicDoors, Quarter, SecondNotebookCue, AllNotebooks };

        public static void BeginLoad(MonoBehaviour host)
        {
            if (!GeneticsPlusPlugin.Enabled.Value) return;
            VoiceCuePlayer.EnsureSource(host);
            TryBegin(host, MenuGreeting, GeneticsPlusPlugin.MenuGreetingFile.Value);
            TryBegin(host, MenuExit, GeneticsPlusPlugin.MenuExitFile.Value);
            TryBegin(host, ClassicGreeting, GeneticsPlusPlugin.ClassicGreetingFile.Value);
            TryBegin(host, ClassicDoors, GeneticsPlusPlugin.DoorsFile.Value);
            TryBegin(host, Quarter, GeneticsPlusPlugin.QuarterFile.Value);
            TryBegin(host, SecondNotebookCue, GeneticsPlusPlugin.SecondNotebookCueFile.Value);
            TryBegin(host, AllNotebooks, GeneticsPlusPlugin.AllNotebooksFile.Value);
        }

        private static void TryBegin(MonoBehaviour host, VoiceOverrideClip target, string configured)
        {
            if (target.CustomClip != null) return;
            if (!target.IsEnabled) return;
            if (string.IsNullOrEmpty(configured)) return;
            configured = RepairConfigPath(configured).Trim();
            if (configured.Length == 0) return;
            string file = Path.IsPathRooted(configured) ? configured : Path.Combine(GeneticsPlusPlugin.Assets.Root, configured);
            if (!File.Exists(file))
            {
                GeneticsPlusPlugin.Log.LogWarning($"[VoiceOverride] {target.Tag}: audio file not found: {file}");
                return;
            }
            host.StartCoroutine(LoadRoutine(target, file));
        }

        // BepInEx's config parser turns backslash sequences in values read back from bbcr.geneticsplus.cfg into control
        // characters ("audio\all_notebooks.mp3" is read back as "audio" + BEL + "ll_notebooks.mp3"), so undo that.
        private static string RepairConfigPath(string configured)
        {
            if (configured.IndexOfAny(new[] { '\a', '\b', '\f', '\n', '\r', '\t', '\v', '\0' }) < 0) return configured;
            StringBuilder sb = new StringBuilder(configured.Length + 8);
            foreach (char c in configured)
            {
                switch (c)
                {
                    case '\a': sb.Append("\\a"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\v': sb.Append("\\v"); break;
                    case '\0': sb.Append("\\0"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        private static IEnumerator LoadRoutine(VoiceOverrideClip target, string file)
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            AudioType type = ext == ".wav" ? AudioType.WAV : (ext == ".ogg" ? AudioType.OGGVORBIS : AudioType.MPEG);
            string uri = new Uri(file).AbsoluteUri;
            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(uri, type))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    GeneticsPlusPlugin.Log.LogWarning($"[VoiceOverride] {target.Tag}: could not decode '{file}': {request.error}");
                    yield break;
                }
                AudioClip decoded = DownloadHandlerAudioClip.GetContent(request);
                if (decoded == null)
                {
                    GeneticsPlusPlugin.Log.LogWarning($"[VoiceOverride] {target.Tag}: no audio clip produced from '{file}'");
                    yield break;
                }

                // The clip owned by DownloadHandlerAudioClip only keeps its sample data while the request is
                // alive, so copy the decoded PCM into a clip we own before leaving the using block.
                int samples = decoded.samples;
                int channels = decoded.channels;
                int frequency = decoded.frequency;
                float[] pcm = new float[samples * channels];
                bool gotData = samples > 0 && channels > 0 && decoded.GetData(pcm, 0);
                float peak = 0f;
                double sumSquares = 0d;
                if (gotData)
                {
                    for (int i = 0; i < pcm.Length; i++)
                    {
                        float v = pcm[i];
                        float a = v < 0f ? -v : v;
                        if (a > peak) peak = a;
                        sumSquares += v * v;
                    }
                }
                double rms = pcm.Length > 0 ? Math.Sqrt(sumSquares / pcm.Length) : 0d;
                float rawPeak = peak;
                GeneticsPlusPlugin.Log.LogInfo($"[VoiceOverride] {target.Tag}: decoded '{Path.GetFileName(file)}': {samples} samples/ch, {channels} ch, {frequency} Hz, {decoded.length:F2}s, GetData={gotData}, peak={rawPeak:F3}, rms={rms:F4}");
                if (!gotData || rawPeak <= 0f)
                {
                    GeneticsPlusPlugin.Log.LogWarning($"[VoiceOverride] {target.Tag}: decoded audio of '{file}' is empty or silent; keeping the vanilla clip");
                    yield break;
                }

                // The supplied clips are extremely quiet (peak ~0.03-0.05, ~26 dB below the vanilla voice lines),
                // so peak-normalise the PCM to the same level as the game's own voice clips before storing it.
                float gain = 0.9f * target.LoudnessBoost / rawPeak;
                if (gain > 64f) gain = 64f;
                if (gain < 0.05f) gain = 0.05f;
                if (gain != 1f)
                {
                    float finalPeak = 0f;
                    double finalSumSquares = 0d;
                    for (int i = 0; i < pcm.Length; i++)
                    {
                        float v = pcm[i] * gain;
                        if (v > 1f) v = 1f;
                        else if (v < -1f) v = -1f;
                        pcm[i] = v;
                        float a = v < 0f ? -v : v;
                        if (a > finalPeak) finalPeak = a;
                        finalSumSquares += v * v;
                    }
                    double finalRms = pcm.Length > 0 ? Math.Sqrt(finalSumSquares / pcm.Length) : 0d;
                    string boost = target.LoudnessBoost != 1f ? $" (x{target.LoudnessBoost:F2} loudness boost)" : "";
                    GeneticsPlusPlugin.Log.LogInfo($"[VoiceOverride] {target.Tag}: normalised PCM gain x{gain:F2}{boost} (peak {rawPeak:F3} -> {finalPeak:F3}, rms {rms:F4} -> {finalRms:F4})");
                }

                AudioClip clip = AudioClip.Create("reskin_" + target.Tag, samples, channels, frequency, false);
                if (!clip.SetData(pcm, 0))
                {
                    GeneticsPlusPlugin.Log.LogWarning($"[VoiceOverride] {target.Tag}: could not store decoded PCM for '{file}'; keeping the vanilla clip");
                    yield break;
                }
                target.CustomClip = clip;
                target.LoadedFrom = file;
                GeneticsPlusPlugin.Log.LogInfo($"[VoiceOverride] {target.Tag}: loaded '{Path.GetFileName(file)}' ({clip.length:F2}s, {clip.frequency} Hz, {clip.channels} ch) from {file}");
            }
        }
    }

    [HarmonyPatch(typeof(LocalizationManager), "GetLocalizedAudioClip")]
    internal static class VoiceOverridePatch
    {
        private static bool Prefix(SoundObject sound, ref AudioClip __result)
        {
            if (!GeneticsPlusPlugin.Enabled.Value) return true;
            for (int i = 0; i < VoiceOverrides.All.Length; i++)
            {
                VoiceOverrideClip target = VoiceOverrides.All[i];
                AudioClip clip = target.CustomClip;
                if (clip == null || !target.IsEnabled) continue;
                if (!target.Matches(sound)) continue;
                __result = clip;
                string vanilla = sound.soundClip != null ? $"'{sound.soundClip.name}' ({sound.soundClip.length:F2}s)" : "none";
                GeneticsPlusPlugin.Log.LogInfo($"[VoiceOverride] {target.Tag}: replaced clip {vanilla} with '{clip.name}' ({clip.length:F2}s)");
                if (ReferenceEquals(target, VoiceOverrides.AllNotebooks)) ScreenShake.Begin(clip);
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// ClassicGameManager.SpawnQuarter (1st notebook in Classic story mode) activates Happy Baldi's quarter pickup,
    /// flushes his AudioManager queue and queues the six vanilla BAL_GetPrize1..6 tutorial lines. With
    /// Story.ReskinQuarter the prefix performs the same steps but queues one SoundObject carrying the custom
    /// quarter clip instead (subtitle off, so the vanilla 6-line subtitle sequence does not show).
    /// Demo style (ClassicDemoManager) keeps the vanilla lines.
    /// </summary>
    [HarmonyPatch(typeof(ClassicGameManager), "SpawnQuarter")]
    internal static class QuarterAudioPatch
    {
        private static SoundObject _customSound;
        private static AudioClip _customFor;

        private static bool Prefix(ClassicGameManager __instance)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinQuarter.Value) return true;
            if (__instance == null || __instance.GetType() != typeof(ClassicGameManager)) return true;
            VoiceOverrideClip target = VoiceOverrides.Quarter;
            AudioClip clip = target.CustomClip;
            if (clip == null) return true;

            Pickup quarter = HarmonyReflection.GetField<Pickup>(__instance, "quarter");
            AudioManager audMan = HarmonyReflection.GetField<AudioManager>(__instance, "happyBaldiMan");
            if (quarter == null || audMan == null) return true;
            SoundObject[] vanilla = HarmonyReflection.GetField<SoundObject[]>(__instance, "audQuarter");
            SoundObject template = vanilla != null && vanilla.Length > 0 ? vanilla[0] : null;
            SoundObject sound = GetCustomSound(template, clip);
            if (sound == null) return true;

            quarter.gameObject.SetActive(true);
            audMan.FlushQueue(true);
            audMan.QueueAudio(sound);
            GeneticsPlusPlugin.Log.LogInfo($"[VoiceOverride] {target.Tag}: replaced the {(vanilla != null ? vanilla.Length : 0)}-line vanilla quarter sequence with '{clip.name}' ({clip.length:F2}s)");
            return false;
        }

        private static SoundObject GetCustomSound(SoundObject template, AudioClip clip)
        {
            if (_customSound != null && _customFor == clip) return _customSound;
            if (template == null) return null;
            SoundObject sound = UnityEngine.Object.Instantiate(template);
            sound.name = "reskin_quarter";
            sound.soundClip = clip;
            sound.subtitle = false;
            sound.additionalKeys = new SubtitleTimedKey[0];
            _customSound = sound;
            _customFor = clip;
            return sound;
        }
    }

    /// <summary>
    /// Small 2D AudioSource on the plugin object for cues that have no vanilla SoundObject/AudioManager to hook
    /// into (the 2nd-notebook cue). One-shots are played at the game's own Voice volume (PlayerFileManager.volume[0]).
    /// </summary>
    internal static class VoiceCuePlayer
    {
        private static AudioSource _source;

        public static AudioSource Source => _source;

        public static void EnsureSource(MonoBehaviour host)
        {
            if (_source != null || host == null) return;
            AudioSource source = host.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            source.dopplerLevel = 0f;
            source.reverbZoneMix = 0f;
            source.priority = 0;
            _source = source;
        }

        public static float VoiceVolume()
        {
            try
            {
                PlayerFileManager playerFile = PlayerFileManager.Instance;
                if (playerFile != null && playerFile.volume != null && playerFile.volume.Length > 0)
                    return Mathf.Clamp01(playerFile.volume[0]);
            }
            catch (Exception)
            {
            }
            return 1f;
        }

        public static void Play(AudioClip clip)
        {
            if (_source == null || clip == null) return;
            _source.PlayOneShot(clip, VoiceVolume());
        }
    }

    /// <summary>
    /// ClassicGameManager.ActivateSpoopMode runs when the 2nd notebook is collected and the chase starts (the mod's
    /// no-minigame path calls it, and the vanilla corrupted-math failure path does too). With
    /// Story.SecondNotebookCue the postfix plays the extra cue clip on the plugin's own 2D AudioSource.
    /// </summary>
    [HarmonyPatch(typeof(ClassicGameManager), "ActivateSpoopMode")]
    internal static class SpoopCuePatch
    {
        private static void Postfix()
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.SecondNotebookCue.Value) return;
            VoiceOverrideClip target = VoiceOverrides.SecondNotebookCue;
            AudioClip clip = target.CustomClip;
            if (clip == null) return;
            VoiceCuePlayer.Play(clip);
            GeneticsPlusPlugin.Log.LogInfo($"[VoiceOverride] {target.Tag}: played '{clip.name}' ({clip.length:F2}s) on 2nd notebook (spoop mode start), isPlaying={VoiceCuePlayer.Source != null && VoiceCuePlayer.Source.isPlaying}");
        }
    }
}
