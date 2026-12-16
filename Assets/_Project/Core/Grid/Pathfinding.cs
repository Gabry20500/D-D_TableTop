using System;
using System.Collections.Generic;
using Tavolo.Core.Maps;

namespace Tavolo.Core.Grid
{
    public static class Pathfinding
    {
        // Costo minimo per ogni casella raggiungibile (partenza esclusa); le caselle occupate non si attraversano.
        public static Dictionary<GridPos, int> Reachable(MapData map, GridPos start, int budgetCells, ISet<GridPos> occupied)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (budgetCells < 0) throw new ArgumentOutOfRangeException(nameof(budgetCells));
            var cost = new Dictionary<GridPos, int>();
            if (!map.Grid.Contains(start)) return cost;

            cost[start] = 0;
            // SortedSet: PriorityQueue non esiste in questo runtime; (costo, c, r) e' un ordine totale, niente duplicati.
            var queue = new SortedSet<(int cost, int c, int r)> { (0, start.C, start.R) };
            while (queue.Count > 0)
            {
                var top = queue.Min;
                queue.Remove(top);
                var cur = new GridPos(top.c, top.r);
                var curCost = top.cost;
                foreach (var n in cur.Neighbors8())
                {
                    if (map.BlocksMovement(n) || (occupied != null && occupied.Contains(n))) continue;
                    // niente taglio d'angolo: un muro ortogonale adiacente vieta la diagonale
                    if (n.C != cur.C && n.R != cur.R
                        && (map.KindAt(new GridPos(n.C, cur.R)) == CellKind.Wall
                            || map.KindAt(new GridPos(cur.C, n.R)) == CellKind.Wall)) continue;
                    var nc = curCost + map.EnterCost(n);
                    var known = cost.TryGetValue(n, out var old);
                    if (nc > budgetCells || (known && old <= nc)) continue;
                    if (known) queue.Remove((old, n.C, n.R));
                    cost[n] = nc;
                    queue.Add((nc, n.C, n.R));
                }
            }
            cost.Remove(start);
            return cost;
        }
    }
}
