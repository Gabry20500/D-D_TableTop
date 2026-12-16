using Tavolo.Core.Maps;
using UnityEngine;

namespace Tavolo.Table
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class MapView : MonoBehaviour
    {
        public void Show(GridSpec g, Texture2D image)
        {
            var ppu = g.CellSizePx;
            var sprite = Sprite.Create(image, new Rect(0, 0, image.width, image.height), new Vector2(0f, 1f), ppu);
            var sr = GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -10;
            // il pixel (offset) dell'immagine cade sull'origine del mondo
            transform.position = new Vector3(-g.OffsetXPx / ppu, g.OffsetYPx / ppu, 0f);
        }
    }
}
