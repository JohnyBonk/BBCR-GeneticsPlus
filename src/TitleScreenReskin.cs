using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Helpers for the title screen reskin: desaturates the PLAY!/X button sprites so they match
    /// the grayscale title artwork, while keeping their StandardMenuButton hover/press behaviour.
    /// </summary>
    internal static class TitleScreenReskin
    {
        private static readonly Dictionary<Sprite, Sprite> GrayCache = new Dictionary<Sprite, Sprite>();

        public static void HideCopyrightAndVersion(Transform titleRoot)
        {
            if (titleRoot == null) return;
            for (int i = 0; i < titleRoot.childCount; i++)
            {
                Transform child = titleRoot.GetChild(i);
                if (child.name == "Copyright" || child.name == "Version") child.gameObject.SetActive(false);
            }
        }

        public static void ApplyButtons(Transform titleRoot)
        {
            if (titleRoot == null) return;

            for (int i = 0; i < titleRoot.childCount; i++)
            {
                Transform child = titleRoot.GetChild(i);
                if (child.name != "Exit" && child.name != "StartButton") continue;

                StandardMenuButton button = child.GetComponent<StandardMenuButton>();
                if (button != null)
                {
                    if (button.unhighlightedSprite != null) button.unhighlightedSprite = Grayscale(button.unhighlightedSprite);
                    if (button.highlightedSprite != null) button.highlightedSprite = Grayscale(button.highlightedSprite);
                    if (button.heldSprite != null) button.heldSprite = Grayscale(button.heldSprite);
                    if (button.image != null && button.unhighlightedSprite != null) button.image.sprite = button.unhighlightedSprite;
                    continue;
                }

                Image image = child.GetComponent<Image>();
                if (image != null && image.sprite != null) image.sprite = Grayscale(image.sprite);
            }
        }

        public static Sprite Grayscale(Sprite source)
        {
            if (source == null) return null;
            Sprite cached;
            if (GrayCache.TryGetValue(source, out cached)) return cached;

            Sprite gray = BuildGrayscale(source);
            if (gray != null) GrayCache[source] = gray;
            return gray;
        }

        private static Sprite BuildGrayscale(Sprite source)
        {
            try
            {
                Texture srcTex = source.texture;
                if (srcTex == null) return null;

                int w = srcTex.width;
                int h = srcTex.height;

                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(srcTex, rt);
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
                copy.wrapMode = srcTex.wrapMode;
                copy.filterMode = srcTex.filterMode;
                copy.name = source.name + "_gray";

                Rect rect = source.rect;
                Vector2 pivotPx = source.pivot;
                Vector2 normPivot = new Vector2(pivotPx.x / rect.width, pivotPx.y / rect.height);
                float ppu = source.pixelsPerUnit > 0f ? source.pixelsPerUnit : 100f;

                Sprite gray = Sprite.Create(copy, rect, normPivot, ppu, 0, SpriteMeshType.FullRect, source.border);
                gray.name = source.name + "_gray";
                return gray;
            }
            catch (Exception ex)
            {
                GeneticsPlusPlugin.Log.LogWarning($"[TitleReskin] failed to grayscale sprite '{(source != null ? source.name : "null")}': {ex.Message}");
                return null;
            }
        }
    }
}
