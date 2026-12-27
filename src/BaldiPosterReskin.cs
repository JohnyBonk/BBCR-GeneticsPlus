using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Reskins the "Baldi" teacher poster (BaldiPoster, the wall poster in the principal's office):
    ///  - the portrait of the old Baldi is replaced with the current (reskinned) Baldi's face via
    ///    Reskin/posters/baldi_poster.png, which is the vanilla "pri_baldi" texture with the picture panel
    ///    redrawn from Reskin/characters/Baldi/normal.png (head only);
    ///  - the description text (localization key PST_PRI_Baldi2) is replaced with the BaldiPosterDescription
    ///    config text ("Baldi has changed from his past self. He seems so... sinister.").
    /// The poster is a text poster: EnvironmentController.BuildPoster asks TextTextureGenerator.GenerateTextTexture
    /// to compose poster.baseTexture with its two TMP texts (PST_PRI_Baldi1 "Baldi" and PST_PRI_Baldi2), reading
    /// the text through LocalizationManager.GetLocalizedText. Swapping poster.baseTexture right before the
    /// generator runs keeps the vanilla composition (text over picture, same layout/fonts); overriding the
    /// localization value changes the description the generator reads.
    /// </summary>
    internal static class BaldiPosterLookup
    {
        public const string PosterName = "BaldiPoster";
        public const string TextureName = "pri_baldi";
        public const string DescriptionKey = "PST_PRI_Baldi2";
        public const string VanillaDescription = "Great teacher due to his incredible hearing abilities! He can not only tell where any sound came from, but who made it too!";

        public static bool IsBaldiPoster(PosterObject poster)
        {
            if (poster == null) return false;
            if (poster.name == PosterName) return true;
            return poster.baseTexture != null && poster.baseTexture.name == TextureName;
        }

        public static void ApplyTexture(PosterObject poster)
        {
            if (poster == null) return;
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinBaldiPoster.Value) return;
            if (!IsBaldiPoster(poster)) return;
            Texture2D replacement = GeneticsPlusPlugin.Assets.BaldiPoster;
            if (replacement == null) return;
            if (poster.baseTexture == replacement) return;
            poster.baseTexture = replacement;
            GeneticsPlusPlugin.Log.LogInfo("[BaldiPoster] replaced base texture for poster '" + poster.name + "'");
        }

        public static string ApplyDescription(string key, string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (key != DescriptionKey) return text;
            string desc = GeneticsPlusPlugin.BaldiPosterDescription != null ? GeneticsPlusPlugin.BaldiPosterDescription.Value : null;
            if (string.IsNullOrEmpty(desc) || desc == VanillaDescription) return text;
            return desc;
        }
    }

    [HarmonyPatch(typeof(TextTextureGenerator), "GenerateTextTexture")]
    internal static class BaldiPosterTexturePatch
    {
        private static void Prefix(PosterObject poster)
        {
            BaldiPosterLookup.ApplyTexture(poster);
        }
    }

    [HarmonyPatch(typeof(LocalizationManager), "GetLocalizedText", new[] { typeof(string), typeof(bool) })]
    internal static class BaldiPosterDescriptionPatch
    {
        private static void Postfix(string key, ref string __result)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinBaldiPoster.Value) return;
            __result = BaldiPosterLookup.ApplyDescription(key, __result);
        }
    }
}
