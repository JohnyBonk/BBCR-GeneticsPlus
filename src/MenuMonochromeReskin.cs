using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Desaturates the game's other menu screens (chalkboard main menu, style select, mode select,
    /// options, how to play, credits, plus info, endless results, loading screen, pause menu and the
    /// Rewired control mapper) so they match the monochrome title screen. It runs continuously on the
    /// active target canvases, so runtime sprite swaps (StandardMenuButton hover/press frames, tab
    /// switches, loading-screen faces, door previews) get converted too.
    /// </summary>
    internal static class MenuMonochromeReskin
    {
        private static readonly HashSet<string> CanvasNames = new HashSet<string>
        {
            "Menu", "StyleSelect", "ModeSelect", "Options", "HowToPlay", "CreditsBase",
            "PlusInfo", "EndlessResults", "LoadingScreen", "ClassicPauseMenu"
        };

        private static readonly Dictionary<Texture, Texture2D> GrayTextures = new Dictionary<Texture, Texture2D>();

        public static bool IsTargetCanvas(Canvas canvas)
        {
            if (canvas == null) return false;
            if (CanvasNames.Contains(canvas.name)) return true;
            string path = TransformPath(canvas.transform);
            return path.Contains("RewiredControlMapper/");
        }

        private static string TransformPath(Transform t)
        {
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }

        public static void Enforce(Canvas canvas)
        {
            if (canvas == null) return;
            EnforceTransform(canvas.transform);
        }

        private static void EnforceTransform(Transform t)
        {
            if (t.name.StartsWith("CursorOrigin")) return;

            Image image = t.GetComponent<Image>();
            if (image != null)
            {
                if (image.sprite != null) image.sprite = GraySprite(image.sprite);
                Color c = image.color;
                if (c.a > 0f && (c.r != c.g || c.g != c.b)) image.color = ToGray(c);
            }

            RawImage rawImage = t.GetComponent<RawImage>();
            if (rawImage != null)
            {
                if (rawImage.texture != null) rawImage.texture = GrayTexture(rawImage.texture);
                Color c = rawImage.color;
                if (c.a > 0f && (c.r != c.g || c.g != c.b)) rawImage.color = ToGray(c);
            }

            TMPro.TMP_Text tmp = t.GetComponent<TMPro.TMP_Text>();
            if (tmp != null)
            {
                Color c = tmp.color;
                if (c.a > 0f && (c.r != c.g || c.g != c.b)) tmp.color = ToGray(c);
            }

            Text text = t.GetComponent<Text>();
            if (text != null)
            {
                Color c = text.color;
                if (c.a > 0f && (c.r != c.g || c.g != c.b)) text.color = ToGray(c);
            }

            StandardMenuButton button = t.GetComponent<StandardMenuButton>();
            if (button != null)
            {
                if (button.unhighlightedSprite != null) button.unhighlightedSprite = GraySprite(button.unhighlightedSprite);
                if (button.highlightedSprite != null) button.highlightedSprite = GraySprite(button.highlightedSprite);
                if (button.heldSprite != null) button.heldSprite = GraySprite(button.heldSprite);
            }

            for (int i = 0; i < t.childCount; i++) EnforceTransform(t.GetChild(i));
        }

        private static Sprite GraySprite(Sprite sprite)
        {
            if (sprite == null) return null;
            if (sprite.name.EndsWith("_gray")) return sprite;
            Sprite gray = TitleScreenReskin.Grayscale(sprite);
            return gray != null ? gray : sprite;
        }

        private static Texture GrayTexture(Texture texture)
        {
            if (texture == null) return null;
            if (texture.name.EndsWith("_gray")) return texture;
            Texture2D cached;
            if (GrayTextures.TryGetValue(texture, out cached) && cached != null) return cached;

            Texture2D gray = BuildGrayTexture(texture);
            GrayTextures[texture] = gray;
            return gray != null ? (Texture)gray : texture;
        }

        private static Texture2D BuildGrayTexture(Texture source)
        {
            try
            {
                int w = source.width;
                int h = source.height;
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(source, rt);
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                copy.Apply(false);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);

                Color32[] pixels = copy.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 c = pixels[i];
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b), 0, 255);
                    pixels[i] = new Color32(g, g, g, c.a);
                }
                copy.SetPixels32(pixels);
                copy.Apply(false);
                copy.wrapMode = source.wrapMode;
                copy.filterMode = source.filterMode;
                copy.name = source.name + "_gray";
                return copy;
            }
            catch (System.Exception ex)
            {
                GeneticsPlusPlugin.Log.LogWarning($"[MenuMonochrome] failed to grayscale texture '{source.name}': {ex.Message}");
                return null;
            }
        }

        private static Color ToGray(Color c)
        {
            float g = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            return new Color(g, g, g, c.a);
        }
    }
}
