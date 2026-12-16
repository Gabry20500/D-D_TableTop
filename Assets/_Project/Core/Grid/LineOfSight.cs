using System;
using System.Collections.Generic;
using Tavolo.Core.Maps;

namespace Tavolo.Core.Grid
{
    public static class LineOfSight
    {
        // Centro-centro; coordinate raddoppiate (centro = 2c+1, linee di griglia = pari) cosi' tutto e' intero ed esatto.
        // Passaggio esatto per un angolo: bloccato solo se entrambe le caselle laterali bloccano la vista.
        public static bool HasLine(MapData map, GridPos from, GridPos to)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (!map.Grid.Contains(from) || !map.Grid.Contains(to)) return false;

            long adx = Math.Abs(to.C - from.C) * 2L, ady = Math.Abs(to.R - from.R) * 2L;
            int sx = Math.Sign(to.C - from.C), sy = Math.Sign(to.R - from.R);
            // distanza (raddoppiata) dal centro alla prossima linea verticale/orizzontale
            long nx = 1, ny = 1;
            int c = from.C, r = from.R;
            while (c != to.C || r != to.R)
            {
                // t_x = nx/adx, t_y = ny/ady; confronto per prodotto incrociato (adx/ady = 0 -> mai scelto)
                var cmp = adx == 0 ? 1 : ady == 0 ? -1 : (nx * ady).CompareTo(ny * adx);
                if (cmp == 0)
                {
                    if (map.BlocksSight(new GridPos(c + sx, r)) && map.BlocksSight(new GridPos(c, r + sy))) return false;
                    c += sx; r += sy; nx += 2; ny += 2;
                }
                else if (cmp < 0) { c += sx; nx += 2; }
                else { r += sy; ny += 2; }
                var cell = new GridPos(c, r);
                if ((c != to.C || r != to.R) && map.BlocksSight(cell)) return false;
            }
            return true;
        }

        public static List<GridPos> CellsInRange(MapData map, GridPos from, int rangeCells)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (rangeCells < 0) throw new ArgumentOutOfRangeException(nameof(rangeCells));
            var result = new List<GridPos>();
            if (!map.Grid.Contains(from)) return result;
            // long: from +/- rangeCells can overflow int; clamped to the map so a huge range stays cheap
            var r0 = (int)Math.Max(0, (long)from.R - rangeCells); var r1 = (int)Math.Min(map.Grid.Rows - 1, (long)from.R + rangeCells);
            var c0 = (int)Math.Max(0, (long)from.C - rangeCells); var c1 = (int)Math.Min(map.Grid.Cols - 1, (long)from.C + rangeCells);
            for (var r = r0; r <= r1; r++)
                for (var c = c0; c <= c1; c++)
                {
                    var p = new GridPos(c, r);
                    if (!p.Equals(from) && map.Grid.Contains(p) && HasLine(map, from, p)) result.Add(p);
                }
            return result;
        }
    }
}
