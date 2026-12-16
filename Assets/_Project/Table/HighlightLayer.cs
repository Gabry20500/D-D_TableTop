using Tavolo.Core.Grid;
using Tavolo.Core.Session;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tavolo.Table
{
    [RequireComponent(typeof(Grid))]
    public sealed class HighlightLayer : MonoBehaviour
    {
        static readonly Color MoveColor = new Color32(0x3D, 0x7D, 0xD8, 140);
        static readonly Color TargetColor = new Color32(0xD8, 0x40, 0x40, 153);

        Tilemap _map;
        Tile _move, _target;
        TableSession _session;

        public int TileCount { get; private set; }

        public void Bind(TableSession session)
        {
            if (_map == null)
            {
                var go = new GameObject("Tilemap");
                go.transform.SetParent(transform, false);
                _map = go.AddComponent<Tilemap>();
                go.AddComponent<TilemapRenderer>().sortingOrder = -4;
                var tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                var sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                _move = MakeTile(sprite, MoveColor);
                _target = MakeTile(sprite, TargetColor);
            }
            if (_session != null) _session.Changed -= Redraw;
            _session = session;
            _session.Changed += Redraw;
            Redraw();
        }

        void OnDestroy() { if (_session != null) _session.Changed -= Redraw; }

        static Tile MakeTile(Sprite s, Color c)
        {
            var t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = s;
            t.color = c;
            return t;
        }

        void Redraw()
        {
            _map.ClearAllTiles();
            var tile = _session.Mode == HighlightKind.Move ? _move : _session.Mode == HighlightKind.Target ? _target : null;
            TileCount = 0;
            if (tile == null) return;
            foreach (var p in _session.Highlighted)
            {
                _map.SetTile(new Vector3Int(p.C, -p.R - 1, 0), tile); // riga 0 in alto: la cella tilemap sale da y = -r-1
                TileCount++;
            }
        }
    }
}
