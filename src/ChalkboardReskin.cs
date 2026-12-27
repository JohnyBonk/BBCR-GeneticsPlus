using HarmonyLib;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Replaces the wording on the math chalkboard poster (Chk_Mathh, the chalkboard in the classroom).
    /// That poster is not a static texture: TextTextureGenerator.LoadPosterData fills its four TMP texts from the
    /// localization keys PST_CHK_Math1 ("Math = More Math ="), PST_CHK_Math2 ("Math", used twice) and
    /// PST_CHK_Math3 ("Math<sup>Math<sup>...</sup></sup>") and the generator bakes them onto the chalkboard
    /// texture. Swapping "Math" for the configured word in those three localization values rewrites the text
    /// while keeping the poster's layout, font sizes, positions and the superscript chain exactly the same.
    /// </summary>
    internal static class ChalkboardText
    {
        public static bool IsMathChalkboardKey(string key)
        {
            return key == "PST_CHK_Math1" || key == "PST_CHK_Math2" || key == "PST_CHK_Math3";
        }

        public static string Apply(string key, string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (!IsMathChalkboardKey(key)) return text;
            string word = GeneticsPlusPlugin.MathChalkboardWord != null ? GeneticsPlusPlugin.MathChalkboardWord.Value : null;
            if (string.IsNullOrEmpty(word) || word == "Math") return text;
            return text.Replace("Math", word);
        }
    }

    // GetLocalizedText(string) forwards to GetLocalizedText(string, bool), so patching the two-argument overload
    // covers both the poster generator (TextTextureGenerator.LoadPosterData) and any other localized text call.
    [HarmonyPatch(typeof(LocalizationManager), "GetLocalizedText", new[] { typeof(string), typeof(bool) })]
    internal static class ChalkboardMathTextPatch
    {
        private static void Postfix(string key, ref string __result)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinMathChalkboard.Value) return;
            __result = ChalkboardText.Apply(key, __result);
        }
    }
}
