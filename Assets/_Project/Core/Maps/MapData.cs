using System;
using System.Collections.Generic;
using Tavolo.Core.Grid;

namespace Tavolo.Core.Maps
{
    public enum CellKind { Floor, Wall, Obstacle, DifficultTerrain }

    public sealed class MapFormatException : Exception
    {
        public MapFormatException(string message) : base(message) { }
    }

    public sealed class GridSpec
    {
        public float CellSizePx { get; }
        public float OffsetXPx { get; }
        public float OffsetYPx { get; }
        public int Cols { get; }
        public int Rows { get; }

        public GridSpec(float cellSizePx, float offsetXPx, float offsetYPx, int cols, int rows)
        {
            CellSizePx = cellSizePx; OffsetXPx = offsetXPx; OffsetYPx = offsetYPx; Cols = cols; Rows = rows;
        }

        public bool Contains(GridPos p) => p.C >= 0 && p.C < Cols && p.R >= 0 && p.R < Rows;
    }

    public sealed class MapData
    {
        readonly Dictionary<GridPos, CellKind> _cells;

        public string Id { get; }
        public string Name { get; }
        public string Image { get; }
        public GridSpec Grid { get; }
        public IReadOnlyList<GridPos> StartPoints { get; }

        public MapData(string id, string name, string image, GridSpec grid,
            Dictionary<GridPos, CellKind> cells, IReadOnlyList<GridPos> startPoints)
        {
            Id = id; Name = name; Image = image; Grid = grid; _cells = cells; StartPoints = startPoints;
        }

        public CellKind KindAt(GridPos p) => _cells.TryGetValue(p, out var k) ? k : CellKind.Floor;

        public bool BlocksMovement(GridPos p)
        {
            if (!Grid.Contains(p)) return true;
            var k = KindAt(p);
            return k == CellKind.Wall || k == CellKind.Obstacle;
        }

        public bool BlocksSight(GridPos p) => KindAt(p) == CellKind.Wall;

        public int EnterCost(GridPos p) => KindAt(p) == CellKind.DifficultTerrain ? 2 : 1;
    }
}
