using System.Collections.Generic;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Drives Baldi's sprite from per-state PNGs in Reskin/characters/Baldi/:
    ///   normal.png      FoundNotebooks &lt; 2
    ///   chase_idle.png  FoundNotebooks &gt;= 2, not moving
    ///   chase_hit.png   FoundNotebooks &gt;= 2, while moving (hammer hits jaw every cycle)
    /// </summary>
    public sealed class BaldiStateController : MonoBehaviour
    {
        private const int ChaseNotebookThreshold = 2;
        private const float HitCycleSeconds = 0.34f;
        private const float HitVisibleSeconds = 0.16f;

        private Baldi _baldi;
        private Dictionary<string, Texture2D> _textures;
        private SpriteRenderer _renderer;

        private Sprite _normal;
        private Sprite _chaseIdle;
        private Sprite _chaseHit;
        private bool _built;
        private bool _stateLogged;
        private bool _lastChase;
        private string _appliedName;

        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private float _cycle = HitCycleSeconds;

        public void Init(Baldi baldi, Dictionary<string, Texture2D> textures)
        {
            _baldi = baldi;
            _textures = textures;

            SpriteRenderer[] renderers = baldi.spriteRenderer;
            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        _renderer = renderers[i];
                        break;
                    }
                }
            }
            if (_renderer == null) _renderer = baldi.GetComponentInChildren<SpriteRenderer>(true);

            _lastPosition = baldi.transform.position;
            _hasLastPosition = false;
        }

        private void LateUpdate()
        {
            if (_baldi == null || _textures == null || _renderer == null) return;

            if (!_built)
            {
                if (!TryBuildSprites()) return;
                _built = true;
            }

            int found = 0;
            BaseGameManager gm = BaseGameManager.Instance;
            if (gm != null) found = gm.FoundNotebooks;
            bool chase = found >= ChaseNotebookThreshold && _chaseIdle != null && _chaseHit != null;

            if (!_stateLogged || chase != _lastChase)
            {
                _stateLogged = true;
                _lastChase = chase;
                GeneticsPlusPlugin.Log.LogInfo($"[BaldiReskin] state={(chase ? "chase" : "normal")} notebooks={found}");
            }

            Vector3 position = _baldi.transform.position;
            bool moving = _hasLastPosition && (position - _lastPosition).sqrMagnitude > 1e-8f;
            _lastPosition = position;
            _hasLastPosition = true;

            Sprite want;
            if (!chase)
            {
                want = _normal ?? _chaseIdle ?? _chaseHit;
                _cycle = HitCycleSeconds;
            }
            else
            {
                if (moving)
                {
                    _cycle += Time.deltaTime;
                    if (_cycle >= HitCycleSeconds) _cycle -= HitCycleSeconds;
                }
                else
                {
                    _cycle = HitCycleSeconds;
                }
                want = _cycle < HitVisibleSeconds ? _chaseHit : _chaseIdle;
            }

            if (want != null && !ReferenceEquals(_renderer.sprite, want)) _renderer.sprite = want;

            if (want != null)
            {
                string wantName = want.name;
                if (_appliedName != wantName)
                {
                    _appliedName = wantName;
                    GeneticsPlusPlugin.Log.LogInfo($"[BaldiReskin] applied sprite '{wantName}' (renderer now '{(_renderer.sprite != null ? _renderer.sprite.name : "null")}')");
                    GeneticsPlusPlugin.Log.LogInfo($"[BaldiReskin] spriteInfo: spriteBounds={want.bounds.size} rect={want.rect.width}x{want.rect.height} ppu={want.pixelsPerUnit} rendererBounds={_renderer.bounds.size} visible={_renderer.isVisible}");
                }
            }
        }

        private bool TryBuildSprites()
        {
            Sprite source = _renderer.sprite;
            if (source == null) return false;

            Rect rect = source.rect;
            Vector2 pivotPx = source.pivot;
            Bounds bounds = source.bounds;
            Vector2 normPivot = new Vector2(pivotPx.x / rect.width, pivotPx.y / rect.height);

            GeneticsPlusPlugin.Log.LogInfo(
                $"[BaldiReskin] source sprite='{source.name}' rect={rect.width}x{rect.height} pivot=({pivotPx.x},{pivotPx.y}) ppu={source.pixelsPerUnit} bounds=({bounds.size.x:F2},{bounds.size.y:F2}) normPivot=({normPivot.x:F3},{normPivot.y:F3}) scale=({transform.lossyScale.x:F2},{transform.lossyScale.y:F2})");

            _normal = BuildSprite("normal", normPivot, bounds.size.y);
            _chaseIdle = BuildSprite("chase_idle", normPivot, bounds.size.y);
            _chaseHit = BuildSprite("chase_hit", normPivot, bounds.size.y);

            GeneticsPlusPlugin.Log.LogInfo(
                $"[BaldiReskin] sprites built: normal={(_normal != null)} chase_idle={(_chaseIdle != null)} chase_hit={(_chaseHit != null)}");
            return _normal != null || _chaseIdle != null || _chaseHit != null;
        }

        private Sprite BuildSprite(string key, Vector2 normPivot, float originalWorldHeight)
        {
            Texture2D tex;
            if (!_textures.TryGetValue(key, out tex) || tex == null) return null;

            // Match the original sprite's world height so Baldi keeps his in-game size.
            float ppu = tex.height / originalWorldHeight;
            // Sprite.Create takes the pivot in normalized (0..1) coordinates relative to the rect.
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), normPivot, ppu, 0, SpriteMeshType.FullRect);
            sprite.name = tex.name;
            return sprite;
        }
    }
}
