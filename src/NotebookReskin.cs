using System;
using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Notebook reskin: replaces the notebook pickup sprite (and its map icon) with the Trenbolone Acetate vial
    /// from Reskin/notebooks/, skips the math minigame when a notebook is clicked so it is simply counted as
    /// collected, and renames the HUD counter ("0/7 Notebooks" -> "0/7 Trenbolone").
    /// </summary>
    internal static class NotebookLookup
    {
        private static Sprite _notebookSprite;
        private static Sprite _iconSprite;

        /// <summary>
        /// The vanilla math minigame (YCTP) also drove the game state around each notebook. Without it:
        ///  - YCTP.Closer spawned the quarter pickup after the 1st notebook's minigame (FoundNotebooks &lt;= 1);
        ///  - from the 2nd notebook on the corrupted math could never be answered right, so SubmitAnswer always
        ///    took its wrong-answer path and called ActivateSpoopMode() (spooper/chase start, NPCs, ambience);
        ///  - YCTP.Closer started the "Level_1_End" midi once the 7th notebook was collected.
        /// Those transitions are repeated here so skipping the minigame keeps the normal progression.
        /// </summary>
        public static void ApplySkippedMinigameSideEffects(ClassicBaseManager manager)
        {
            if (manager == null) return;
            if (!manager.spoopMode && !manager.gameFinished)
            {
                if (manager.FoundNotebooks <= 1)
                {
                    try
                    {
                        manager.SpawnQuarter();
                        GeneticsPlusPlugin.Log.LogInfo("[Notebooks] quarter reward spawned (skipped minigame close)");
                    }
                    catch (Exception ex)
                    {
                        GeneticsPlusPlugin.Log.LogError("[Notebooks] SpawnQuarter failed: " + ex);
                    }
                }
                else
                {
                    try
                    {
                        manager.ActivateSpoopMode();
                        GeneticsPlusPlugin.Log.LogInfo("[Notebooks] spoop mode activated (skipped corrupted math failure)");
                    }
                    catch (Exception ex)
                    {
                        GeneticsPlusPlugin.Log.LogError("[Notebooks] ActivateSpoopMode failed: " + ex);
                    }
                    // YCTP.Closer stopped the midi after every minigame and only restarted "school" while not in spoop mode.
                    try
                    {
                        MusicManager music = MusicManager.Instance;
                        if (music != null) music.StopMidi();
                    }
                    catch (Exception ex)
                    {
                        GeneticsPlusPlugin.Log.LogError("[Notebooks] StopMidi failed: " + ex);
                    }
                }
            }
            if (manager.FoundNotebooks == 7 && manager.corruptMath)
            {
                try
                {
                    MusicManager music = MusicManager.Instance;
                    if (music != null) music.PlayMidi("Level_1_End", true);
                    GeneticsPlusPlugin.Log.LogInfo("[Notebooks] all notebooks collected: Level_1_End midi started");
                }
                catch (Exception ex)
                {
                    GeneticsPlusPlugin.Log.LogError("[Notebooks] Level_1_End midi failed: " + ex);
                }
            }
        }

        public static Sprite NotebookSprite(Sprite vanilla)
        {
            Texture2D tex = GeneticsPlusPlugin.Assets.NotebookVial;
            if (tex == null) return null;
            if (_notebookSprite != null) return _notebookSprite;
            float height = vanilla != null && vanilla.bounds.size.y > 0.0001f ? vanilla.bounds.size.y : 1.28f;
            float ppu = tex.height / height;
            _notebookSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            _notebookSprite.name = "trenbolone";
            return _notebookSprite;
        }

        public static Sprite NotebookIcon(Sprite vanilla)
        {
            Texture2D tex = GeneticsPlusPlugin.Assets.NotebookVialIcon;
            if (tex == null) return null;
            if (_iconSprite != null) return _iconSprite;
            float size = vanilla != null ? Mathf.Max(vanilla.bounds.size.x, vanilla.bounds.size.y) : 1f;
            if (size <= 0.0001f) size = 1f;
            float ppu = Mathf.Max(tex.width, tex.height) / size;
            _iconSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            _iconSprite.name = "trenbolone_icon";
            return _iconSprite;
        }
    }

    [HarmonyPatch(typeof(Notebook), "Start")]
    internal static class NotebookStartPatch
    {
        private static void Postfix(Notebook __instance)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinNotebooks.Value) return;
            SpriteRenderer sr = HarmonyReflection.GetField<SpriteRenderer>(__instance, "sprite");
            if (sr == null || sr.sprite == null) return;
            Sprite replacement = NotebookLookup.NotebookSprite(sr.sprite);
            if (replacement == null) return;
            sr.sprite = replacement;
        }
    }

    [HarmonyPatch(typeof(BaseGameManager), "ApplyMap")]
    internal static class NotebookMapIconPatch
    {
        private static void Postfix()
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinNotebooks.Value) return;
            int swapped = 0;
            foreach (Notebook nb in Resources.FindObjectsOfTypeAll<Notebook>())
            {
                if (nb == null || nb.icon == null || nb.icon.sprite == null || nb.icon.sprite.sprite == null) continue;
                Sprite replacement = NotebookLookup.NotebookIcon(nb.icon.sprite.sprite);
                if (replacement == null) continue;
                nb.icon.sprite.sprite = replacement;
                swapped++;
            }
            if (swapped > 0) GeneticsPlusPlugin.Log.LogInfo("[Notebooks] replaced " + swapped + " map icon(s)");
        }
    }

    [HarmonyPatch(typeof(ClassicBaseManager), "OpenNotebook")]
    internal static class NoMathMinigamePatch
    {
        private static bool Prefix(ClassicBaseManager __instance)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.RemoveNotebookMinigame.Value) return true;
            GeneticsPlusPlugin.Log.LogInfo("[Notebooks] math minigame skipped (found=" + __instance.FoundNotebooks + ")");
            NotebookLookup.ApplySkippedMinigameSideEffects(__instance);
            return false;
        }
    }

    [HarmonyPatch(typeof(LocalizationManager), "GetLocalizedText", new[] { typeof(string) })]
    internal static class NotebookCounterLabelPatch
    {
        private static bool Prefix(string key, ref string __result)
        {
            if (!GeneticsPlusPlugin.Enabled.Value) return true;
            string label = GeneticsPlusPlugin.NotebookCounterLabel != null ? GeneticsPlusPlugin.NotebookCounterLabel.Value : null;
            if (string.IsNullOrEmpty(label)) return true;
            if (key != "Hud_Notebooks") return true;
            __result = label;
            return false;
        }
    }
}
