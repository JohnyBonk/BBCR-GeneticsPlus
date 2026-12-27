using UnityEngine;
using UnityEngine.UI;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Replaces the STAMINOMETER caption art in both HUD variants:
    ///  - classic HUD: swaps the stamina bar overlay sprite (StaminometerSheet_Overlay) for a sprite built
    ///    from Reskin/hud/staminometer.png (same 192x96 atlas layout, reads GOATAMETER);
    ///  - authentic HUD: the caption is baked into the full-screen AuthenticBorder sprite, so that image
    ///    is swapped for a sprite built from Reskin/hud/authentic_border.png (480x360).
    /// </summary>
    internal static class StaminometerReskin
    {
        private const string ClassicReplacementName = "StaminometerSheet_Overlay_goat";
        private const string AuthenticReplacementName = "AuthenticBorder_goat";

        private static Image _authenticBorderImage;
        private static Sprite _authenticBorderSprite;
        private static float _nextAuthenticScan;

        public static void Apply(HudManager hud)
        {
            Texture2D tex = GeneticsPlusPlugin.Assets.Staminometer;
            if (hud == null || tex == null) return;

            RectTransform needle = HarmonyReflection.GetField<RectTransform>(hud, "staminaNeedle");
            Transform staminometer = needle != null ? needle.parent : hud.transform.Find("Staminometer");
            if (staminometer == null) return;

            Transform overlay = staminometer.Find("Overlay");
            Image image = overlay != null ? overlay.GetComponent<Image>() : null;
            if (image == null || image.sprite == null) return;
            if (image.sprite.name == ClassicReplacementName) return;

            Sprite replacement = BuildSprite(image.sprite, tex, ClassicReplacementName);
            if (replacement == null) return;
            image.sprite = replacement;
            GeneticsPlusPlugin.Log.LogInfo("[Staminometer] replaced overlay sprite with '" + tex.name + "'");
        }

        public static void UpdateAuthenticBorder()
        {
            Texture2D tex = GeneticsPlusPlugin.Assets.AuthenticBorder;
            if (tex == null) return;
            if (_authenticBorderImage != null && ReferenceEquals(_authenticBorderImage.sprite, _authenticBorderSprite)) return;

            if (Time.unscaledTime < _nextAuthenticScan) return;
            _nextAuthenticScan = Time.unscaledTime + 0.5f;

            Image[] images = Resources.FindObjectsOfTypeAll<Image>();
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image == null || image.sprite == null || image.sprite.name != "AuthenticBorder") continue;

                Sprite replacement = BuildSprite(image.sprite, tex, AuthenticReplacementName);
                if (replacement == null) return;
                image.sprite = replacement;
                _authenticBorderImage = image;
                _authenticBorderSprite = replacement;
                GeneticsPlusPlugin.Log.LogInfo("[Staminometer] replaced authentic border sprite with '" + tex.name + "'");
                return;
            }
        }

        private static Sprite BuildSprite(Sprite vanilla, Texture2D tex, string name)
        {
            Rect rect = vanilla.rect;
            Vector2 pivotPx = vanilla.pivot;
            Vector2 normPivot = new Vector2(pivotPx.x / rect.width, pivotPx.y / rect.height);
            float ppu = vanilla.pixelsPerUnit > 0f ? vanilla.pixelsPerUnit : 1f;

            Sprite sprite = Sprite.Create(tex, rect, normPivot, ppu, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }
    }
}
