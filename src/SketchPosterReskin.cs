using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Replaces the hand-drawn sketch poster (the "what" texture — the first poster in the game) with
    /// Reskin/posters/sketch_poster.png, a pencil-style sketch of the reskinned "mog" creature drawn on the same
    /// beige palette and blue-grey wash as the vanilla poster.
    /// Unlike the text posters this one is not a PosterObject: it is a plain 256x256 Texture2D named "what"
    /// that the level builder hands straight to TileController.AddPoster(Direction, Texture) for the wall tile.
    /// A prefix on AddPoster swaps that texture right before the tile's poster property block is written, copying
    /// the vanilla texture's filter/wrap settings so the poster renders pixel-sharp like before.
    /// </summary>
    internal static class SketchPosterLookup
    {
        public const string VanillaTextureName = "what";
    }

    [HarmonyPatch(typeof(TileController), "AddPoster")]
    internal static class SketchPosterPatch
    {
        private static void Prefix(ref Texture overlay)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinSketchPoster.Value) return;
            if (overlay == null || overlay.name != SketchPosterLookup.VanillaTextureName) return;
            Texture2D replacement = GeneticsPlusPlugin.Assets.SketchPoster;
            if (replacement == null) return;
            replacement.filterMode = overlay.filterMode;
            replacement.wrapMode = overlay.wrapMode;
            replacement.anisoLevel = overlay.anisoLevel;
            overlay = replacement;
            GeneticsPlusPlugin.Log.LogInfo("[SketchPoster] replaced the 'what' sketch poster texture with sketch_poster.png");
        }
    }
}
