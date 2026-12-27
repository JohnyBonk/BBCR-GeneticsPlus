using System.Collections;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Game-over screen: draws a rope hanging from the top of the black "caught by Baldi" screen with its
    /// loop end at the exact centre of the screen, fades in an "Its Over!" caption right below the loop,
    /// and delays the trip back to the main menu until 5 seconds after the caption finished fading in.
    /// </summary>
    internal sealed class DeathScreenController : MonoBehaviour
    {
        private const float RopeAppearDelay = 1.05f;   // CoreGameManager.EndSequence fades to black over ~1 s
        private const float TextFadeSeconds = 2f;
        private const float WaitAfterFadeSeconds = 5f;
        private const float RopeHeightUnits = 180f;    // 640x360 overlay canvas: loop end at y=0, rope reaches y=180 (top edge)
        private const float RopeOffsetXUnits = 6.9f;   // loop bottom is 22/376 of the texture width left of the image centre
        private const float TextGapUnits = 5f;
        private const float TextFontSize = 30f;
        private const string OverText = "Its Over!";

        internal static DeathScreenController Instance;

        private Canvas _canvas;
        private Image _rope;
        private TMP_Text _text;
        private Coroutine _routine;
        private bool _sequenceActive;
        private bool _readyToRedirect;
        private bool _redirectRequested;
        private CoreGameManager _pendingManager;
        private CoreGameManager _sequenceManager;
        private Component _errorScreen;
        private float _textAlpha;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        internal void Begin(CoreGameManager manager)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinGameOverScreen.Value) return;
            if (GeneticsPlusPlugin.Assets.GameOverRope == null) return;
            if (_sequenceActive) return;

            _sequenceActive = true;
            _readyToRedirect = false;
            _redirectRequested = false;
            _pendingManager = null;
            _sequenceManager = manager;
            _errorScreen = HarmonyReflection.GetField<Component>(manager, "errorScreen");
            _textAlpha = 0f;

            EnsureUi();
            HideUi();
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(RunSequence());
            GeneticsPlusPlugin.Log.LogInfo("[GameOver] death screen started");
        }

        // Returns false to swallow the game's own ReturnToMenu call while the rope/text screen is holding.
        internal bool InterceptReturnToMenu(CoreGameManager manager)
        {
            if (!_sequenceActive) return true;
            if (_readyToRedirect) return true;
            _redirectRequested = true;
            _pendingManager = manager;
            return false;
        }

        internal void NotifySceneLoaded()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            _sequenceActive = false;
            _readyToRedirect = false;
            _redirectRequested = false;
            _pendingManager = null;
            _sequenceManager = null;
            _errorScreen = null;
            HideUi();
        }

        private bool ShouldAbort()
        {
            if (GeneticsPlusPlugin.Instance == null) return true;
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinGameOverScreen.Value) return true;
            // The rare fake "critical error" path shows its own full-screen ClassicErrorScreen instead of returning to the menu.
            if (_errorScreen != null && _errorScreen.gameObject.activeInHierarchy) return true;
            return false;
        }

        private IEnumerator RunSequence()
        {
            float t = 0f;
            while (t < RopeAppearDelay)
            {
                if (ShouldAbort()) { Abort(); yield break; }
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            ShowUi();

            float fade = 0f;
            while (fade < TextFadeSeconds)
            {
                if (ShouldAbort()) { Abort(); yield break; }
                fade += Time.unscaledDeltaTime;
                _textAlpha = Mathf.Clamp01(fade / TextFadeSeconds);
                ApplyTextAlpha();
                yield return null;
            }
            _textAlpha = 1f;
            ApplyTextAlpha();
            GeneticsPlusPlugin.Log.LogInfo("[GameOver] caption fully faded in");

            float wait = 0f;
            while (wait < WaitAfterFadeSeconds)
            {
                if (ShouldAbort()) { Abort(); yield break; }
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            _readyToRedirect = true;
            GeneticsPlusPlugin.Log.LogInfo("[GameOver] hold finished (redirectRequested=" + _redirectRequested + ")");

            if (_redirectRequested && _pendingManager != null) FinishRedirect();
            _routine = null;
        }

        private void Abort()
        {
            _sequenceActive = false;
            _readyToRedirect = false;
            _redirectRequested = false;
            _pendingManager = null;
            _sequenceManager = null;
            _errorScreen = null;
            _routine = null;
            HideUi();
        }

        private void FinishRedirect()
        {
            CoreGameManager manager = _pendingManager;
            _pendingManager = null;
            _sequenceActive = false;
            _readyToRedirect = false;
            _redirectRequested = false;
            _sequenceManager = null;
            HideUi();
            GeneticsPlusPlugin.Log.LogInfo("[GameOver] returning to the main menu");
            if (manager != null) manager.ReturnToMenu();
        }

        private void EnsureUi()
        {
            if (_canvas != null) return;

            GameObject canvasGo = new GameObject("DeathOverlayCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 30000;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640f, 360f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            GameObject ropeGo = new GameObject("Rope");
            ropeGo.transform.SetParent(canvasGo.transform, false);
            _rope = ropeGo.AddComponent<Image>();
            _rope.sprite = GeneticsPlusPlugin.Assets.GameOverRope;
            _rope.preserveAspect = true;
            _rope.raycastTarget = false;
            RectTransform ropeRect = _rope.rectTransform;
            ropeRect.anchorMin = ropeRect.anchorMax = new Vector2(0.5f, 0.5f);
            ropeRect.pivot = new Vector2(0.5f, 0f);
            float ropeWidth = RopeHeightUnits * (_rope.sprite.rect.width / _rope.sprite.rect.height);
            ropeRect.sizeDelta = new Vector2(ropeWidth, RopeHeightUnits);
            ropeRect.anchoredPosition = new Vector2(RopeOffsetXUnits, 0f);

            GameObject textGo = new GameObject("Text");
            textGo.transform.SetParent(canvasGo.transform, false);
            _text = textGo.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = FindFont();
            if (font != null)
            {
                _text.font = font;
                _text.fontSharedMaterial = font.material;
            }
            _text.text = OverText;
            _text.fontSize = TextFontSize;
            _text.alignment = TextAlignmentOptions.Top;
            _text.enableWordWrapping = false;
            _text.overflowMode = TextOverflowModes.Overflow;
            _text.raycastTarget = false;
            RectTransform textRect = _text.rectTransform;
            textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 1f);
            textRect.sizeDelta = new Vector2(420f, 40f);
            textRect.anchoredPosition = new Vector2(0f, -TextGapUnits);
            _textColorBase = new Color(1f, 1f, 1f, 0f);
            ApplyTextAlpha();
        }

        private Color _textColorBase;

        private static TMP_FontAsset FindFont()
        {
            TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            TMP_FontAsset fallback = null;
            for (int i = 0; i < fonts.Length; i++)
            {
                TMP_FontAsset f = fonts[i];
                if (f == null) continue;
                if (f.name == "COMIC_36_Pro") return f;
                if (fallback == null && f.name == "COMIC_24_Pro") fallback = f;
            }
            if (fallback != null) return fallback;
            return fonts.Length > 0 ? fonts[0] : null;
        }

        private void ShowUi()
        {
            if (_canvas == null) return;
            float opacity = GeneticsPlusPlugin.GameOverRopeOpacity != null ? Mathf.Clamp01(GeneticsPlusPlugin.GameOverRopeOpacity.Value) : 0.8f;
            if (_rope != null) _rope.color = new Color(1f, 1f, 1f, opacity);
            _textAlpha = 0f;
            ApplyTextAlpha();
            _canvas.enabled = true;
        }

        private void HideUi()
        {
            if (_canvas != null) _canvas.enabled = false;
        }

        private void ApplyTextAlpha()
        {
            if (_text == null) return;
            _textColorBase.a = _textAlpha;
            _text.color = _textColorBase;
        }
    }

    [HarmonyPatch(typeof(CoreGameManager), "EndGame")]
    internal static class GameOverEndGamePatch
    {
        private static void Postfix(CoreGameManager __instance, Baldi baldi)
        {
            if (DeathScreenController.Instance == null) return;
            if (baldi == null || baldi.name.Contains("NULL")) return; // keep the secret NULL ending as-is
            DeathScreenController.Instance.Begin(__instance);
        }
    }

    [HarmonyPatch(typeof(CoreGameManager), "ReturnToMenu")]
    internal static class GameOverReturnToMenuPatch
    {
        private static bool Prefix(CoreGameManager __instance)
        {
            DeathScreenController controller = DeathScreenController.Instance;
            if (controller == null) return true;
            return controller.InterceptReturnToMenu(__instance);
        }
    }
}
