using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tavolo.Core.Grid;
using Tavolo.Core.Maps;

namespace Tavolo.Core.Tests.Grid
{
    public class PathfindingTests
    {
        static MapData Map(int cols, int rows, params (int c, int r, string tipo)[] cells)
        {
            var cs = string.Join(",", cells.Select(x => $@"{{""c"":{x.c},""r"":{x.r},""tipo"":""{x.tipo}""}}"));
            return MapLoader.Parse(@"{""versione"":1,""id"":""t"",""nome"":""T"",""immagine"":""i.png"",""griglia"":{""casellaPx"":64,""offsetXPx"":0,""offsetYPx"":0,""colonne"":" + cols + @",""righe"":" + rows + @"},""caselle"":[" + cs + "]}");
        }

        static readonly GridPos Start = new GridPos(5, 5);

        [Test]
        public void Reachable_OpenFloor_IsSquareOfRadiusBudget()
        {
            var r = Pathfinding.Reachable(Map(11, 11), Start, 2, null);
            Assert.AreEqual(24, r.Count);
            Assert.IsTrue(r.Keys.All(p => GridPos.Chebyshev(p, Start) <= 2));
            Assert.IsFalse(r.ContainsKey(Start));
        }

        [Test]
        public void Reachable_WallsAndObstaclesBlock()
        {
            var r = Pathfinding.Reachable(Map(11, 11, (6, 5, "muro"), (4, 5, "ostacolo")), Start, 1, null);
            Assert.IsFalse(r.ContainsKey(new GridPos(6, 5)));
            Assert.IsFalse(r.ContainsKey(new GridPos(4, 5)));
        }

        [Test]
        public void Reachable_DifficultTerrainCostsTwo()
        {
            var m = Map(11, 11, (6, 5, "difficile"));
            Assert.IsFalse(Pathfinding.Reachable(m, Start, 1, null).ContainsKey(new GridPos(6, 5)));
            Assert.AreEqual(2, Pathfinding.Reachable(m, Start, 2, null)[new GridPos(6, 5)]);
        }

        [Test]
        public void Reachable_NoDiagonalSqueezeBetweenWalls()
        {
            var r = Pathfinding.Reachable(Map(11, 11, (6, 5, "muro"), (5, 4, "muro")), Start, 1, null);
            Assert.IsFalse(r.ContainsKey(new GridPos(6, 4)));
        }

        [Test]
        public void Reachable_OccupiedCellsBlockPath()
        {
            // corridoio largo 1: riga 0, partenza (0,0), pedina a (2,0)
            var m = Map(6, 1);
            var r = Pathfinding.Reachable(m, new GridPos(0, 0), 5, new HashSet<GridPos> { new GridPos(2, 0) });
            Assert.IsTrue(r.ContainsKey(new GridPos(1, 0)));
            Assert.IsFalse(r.ContainsKey(new GridPos(2, 0)));
            Assert.IsFalse(r.ContainsKey(new GridPos(3, 0)));
        }

        [Test]
        public void Reachable_GuardsAndEdges()
        {
            var m = Map(11, 11);
            Assert.Throws<ArgumentOutOfRangeException>(() => Pathfinding.Reachable(m, Start, -1, null));
            Assert.Throws<ArgumentNullException>(() => Pathfinding.Reachable(null, Start, 1, null));
            Assert.AreEqual(0, Pathfinding.Reachable(m, new GridPos(-1, 0), 3, null).Count);
            Assert.AreEqual(0, Pathfinding.Reachable(m, Start, 0, null).Count);
        }
    }
}
