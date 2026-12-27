using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Reskins the Big Ol' Boots use animation with the new Height Boosters art.
    /// Using the item (ItemManager.UseItem) instantiates the ITM_Boots prefab ("Boots(Clone)"): its child "Canvas"
    /// carries a screen-space Animator (clips "Down" / "Up") that slides an Image named "Sprite" across the screen,
    /// and that Image shows the vanilla "boots" sprite (128x128). This postfix on ITM_Boots.Use swaps that Image's
    /// sprite for the reskinned item icon (Reskin/items/Itm_Boots.png) right after the item is used, so the drop-in
    /// and rise-out animations show the new art. Item behaviour is untouched - only the sprite drawn by the
    /// animation changes. The HUD slot icon is handled separately by HudManagerUpdateItemIconPatch.
    /// </summary>
    internal static class BootsAnimationReskin
    {
        private const string VanillaAnimationSprite = "boots";

        public static void Apply(ITM_Boots boots)
        {
            if (boots == null) return;
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinItemIcons.Value) return;
            Sprite replacement = ResolveIconSprite();
            if (replacement == null) return;

            int swapped = 0;
            foreach (Image img in boots.GetComponentsInChildren<Image>(true))
            {
                if (img == null || img.sprite == null) continue;
                if (img.sprite.name != VanillaAnimationSprite) continue;
                img.sprite = replacement;
                swapped++;
            }
            if (swapped > 0)
                GeneticsPlusPlugin.Log.LogInfo("[BootsAnimation] use-animation sprite -> '" + replacement.name + "' (" + swapped + " image(s))");
        }

        private static Sprite ResolveIconSprite()
        {
            if (GeneticsPlusPlugin.Assets == null) return null;
            Sprite sprite;
            if (GeneticsPlusPlugin.Assets.Items.TryGetValue("Itm_Boots", out sprite) && sprite != null) return sprite;
            if (GeneticsPlusPlugin.Assets.Items.TryGetValue("Boots", out sprite) && sprite != null) return sprite;
            return null;
        }
    }

    [HarmonyPatch(typeof(ITM_Boots), "Use")]
    internal static class BootsUseAnimationPatch
    {
        private static void Postfix(ITM_Boots __instance)
        {
            BootsAnimationReskin.Apply(__instance);
        }
    }
}
