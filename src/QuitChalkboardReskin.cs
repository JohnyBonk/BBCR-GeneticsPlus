using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Replaces the detention chalkboard poster with Reskin/posters/quit_chalkboard.png
    /// ("EVERYONE GETS DETENTION!!! I QUIT" -> "EVERYONE GETS MOGGED!!! I QUIT").
    /// Unlike the text posters (HNT_Rules, Chk_Mathh) this poster has no textData: Chk_SoLong's baseTexture is
    /// the hand-drawn board image "chk_quit" itself, and EnvironmentController.BuildPoster hands that texture
    /// straight to TileController.AddPoster. Swapping poster.baseTexture for the replacement right before
    /// BuildPoster runs therefore repaints the board wherever it hangs, with no change to its size or placement.
    /// </summary>
    internal static class QuitChalkboard
    {
        public static bool IsQuitChalkboard(PosterObject poster)
        {
            if (poster == null) return false;
            if (poster.name == "Chk_SoLong") return true;
            return poster.baseTexture != null && poster.baseTexture.name == "chk_quit";
        }

        public static void Apply(PosterObject poster)
        {
            if (poster == null) return;
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinQuitChalkboard.Value) return;
            if (!IsQuitChalkboard(poster)) return;
            Texture2D replacement = GeneticsPlusPlugin.Assets.QuitChalkboard;
            if (replacement == null) return;
            if (poster.baseTexture == replacement) return;
            poster.baseTexture = replacement;
            GeneticsPlusPlugin.Log.LogInfo("[QuitChalkboard] replaced base texture for poster '" + poster.name + "'");
        }
    }

    [HarmonyPatch(typeof(EnvironmentController), "BuildPoster", new[] { typeof(PosterObject), typeof(TileController), typeof(Direction), typeof(bool) })]
    internal static class QuitChalkboardPosterPatch
    {
        private static void Prefix(PosterObject poster)
        {
            QuitChalkboard.Apply(poster);
        }
    }

    // Second poster-building overload (random poster placement); harmless if the board never goes through it.
    [HarmonyPatch(typeof(EnvironmentController), "BuildPoster", new[] { typeof(PosterObject), typeof(TileController), typeof(Direction), typeof(System.Random) })]
    internal static class QuitChalkboardPosterRandomPatch
    {
        private static void Prefix(PosterObject poster)
        {
            QuitChalkboard.Apply(poster);
        }
    }
}
