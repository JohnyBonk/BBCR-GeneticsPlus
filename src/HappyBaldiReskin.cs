using System.Collections.Generic;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Replaces the intro HappyBaldi (the waving/countdown Baldi standing in the hallway before the
    /// school opens) with Reskin/characters/Baldi/normal.png, overriding the vanilla animator frames.
    /// </summary>
    public sealed class HappyBaldiReskinController : MonoBehaviour
    {
        private const string StateKey = "normal";

        private SpriteRenderer _renderer;
        private Dictionary<string, Texture2D> _textures;
        private Sprite _sprite;
        private bool _built;
        private bool _applied;

        public void Init(SpriteRenderer renderer, Dictionary<string, Texture2D> textures)
        {
            _renderer = renderer;
            _textures = textures;
        }

        private void LateUpdate()
        {
            if (_renderer == null || _textures == null) return;

            if (!_built)
            {
                if (!TryBuild()) return;
                _built = true;
            }

            if (_sprite != null && !ReferenceEquals(_renderer.sprite, _sprite))
            {
                _renderer.sprite = _sprite;
                if (!_applied)
                {
                    _applied = true;
                    GeneticsPlusPlugin.Log.LogInfo($"[HappyBaldiReskin] applied sprite '{_sprite.name}'");
                }
            }
        }

        private bool TryBuild()
        {
            Sprite source = _renderer.sprite;
            if (source == null) return false;

            Texture2D tex;
            if (!_textures.TryGetValue(StateKey, out tex) || tex == null) return false;

            Bounds bounds = source.bounds;
            if (bounds.size.y <= 0.001f) return false;

            Rect rect = source.rect;
            Vector2 pivotPx = source.pivot;
            Vector2 normPivot = new Vector2(pivotPx.x / rect.width, pivotPx.y / rect.height);
            float ppu = tex.height / bounds.size.y;

            GeneticsPlusPlugin.Log.LogInfo(
                $"[HappyBaldiReskin] source sprite='{source.name}' rect={rect.width}x{rect.height} pivot=({pivotPx.x},{pivotPx.y}) ppu={source.pixelsPerUnit} bounds=({bounds.size.x:F2},{bounds.size.y:F2}) normPivot=({normPivot.x:F3},{normPivot.y:F3}) scale=({transform.lossyScale.x:F2},{transform.lossyScale.y:F2})");

            _sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), normPivot, ppu, 0, SpriteMeshType.FullRect);
            _sprite.name = tex.name;
            return true;
        }
    }
}
