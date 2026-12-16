using System;
using UnityEngine;

namespace Tavolo.Table
{
    public sealed class TokenView : MonoBehaviour
    {
        const int Size = 128;

        public void Show(string name, string avatarDataUrl)
        {
            var tex = Decode(avatarDataUrl);
            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            var hasAvatar = tex != null;
            var disc = Circle(tex);
            if (tex != null) Destroy(tex); // copiata nel cerchio
            sr.sprite = Sprite.Create(disc, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size / 0.9f); // 0,9 caselle
            if (hasAvatar) return;

            var go = new GameObject("Iniziale");
            go.transform.SetParent(transform, false);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.08f;
            tm.fontSize = 64;
            tm.color = Color.white;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = 11;
        }

        static Texture2D Decode(string dataUrl)
        {
            if (string.IsNullOrEmpty(dataUrl)) return null;
            try
            {
                var tex = new Texture2D(2, 2);
                if (tex.LoadImage(Convert.FromBase64String(dataUrl.Substring(dataUrl.IndexOf(',') + 1)))) return tex;
                Destroy(tex);
                return null;
            }
            catch (FormatException) { return null; }
        }

        // ritaglia il ritratto in un cerchio; senza ritratto, disco grigio-blu
        static Texture2D Circle(Texture2D src)
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var px = new Color[Size * Size];
            const float r = Size / 2f;
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    var d = Mathf.Sqrt((x + .5f - r) * (x + .5f - r) + (y + .5f - r) * (y + .5f - r));
                    var col = src != null ? src.GetPixelBilinear((x + .5f) / Size, (y + .5f) / Size) : new Color(0.25f, 0.3f, 0.45f);
                    col.a = Mathf.Clamp01(r - d);
                    px[y * Size + x] = col;
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }
}
