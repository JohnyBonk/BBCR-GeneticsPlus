using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Replaces the "School Rules!" wall poster with Reskin/posters/school_rules.png.
    /// Text posters in this game are not static textures: EnvironmentController.BuildPoster calls
    /// TextTextureGenerator.GenerateTextTexture(PosterObject), which composes PosterObject.baseTexture with
    /// the poster's text rendered through TextMeshPro into a 256x256 texture, and the tile shader then
    /// draws that texture on the wall. This prefix short-circuits that generator for the rules poster
    /// object (HNT_Rules) only and hands back the replacement texture instead.
    /// </summary>
    [HarmonyPatch(typeof(TextTextureGenerator), "GenerateTextTexture")]
    internal static class RulesPosterPatch
    {
        private static bool Prefix(PosterObject poster, ref Texture2D __result)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinRulePosters.Value) return true;
            Texture2D replacement = GeneticsPlusPlugin.Assets.RulesPoster;
            if (replacement == null) return true;
            if (!IsRulesPoster(poster)) return true;

            __result = replacement;
            GeneticsPlusPlugin.Log.LogInfo("[RulesPoster] replaced generated texture for poster '" + poster.name + "'");
            return false;
        }

        public static bool IsRulesPoster(PosterObject poster)
        {
            if (poster == null) return false;
            if (poster.name == "HNT_Rules") return true;
            PosterTextData[] data = poster.textData;
            if (data != null)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    string key = data[i] != null ? data[i].textKey : null;
                    if (!string.IsNullOrEmpty(key) && key.StartsWith("PST_HNT_Rules")) return true;
                }
            }
            return false;
        }
    }
}
