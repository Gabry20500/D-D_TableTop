using System;
using System.Collections.Generic;

namespace Tavolo.Core.Grid
{
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int C, R;

        public GridPos(int c, int r) { C = c; R = r; }

        public static int Chebyshev(GridPos a, GridPos b) =>
            Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));

        public IEnumerable<GridPos> Neighbors8()
        {
            for (var dr = -1; dr <= 1; dr++)
                for (var dc = -1; dc <= 1; dc++)
                    if (dc != 0 || dr != 0) yield return new GridPos(C + dc, R + dr);
        }

        public bool Equals(GridPos o) => C == o.C && R == o.R;
        public override bool Equals(object obj) => obj is GridPos o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(C, R);
        public override string ToString() => $"({C},{R})";
    }
}
