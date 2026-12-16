using System;
using System.Linq;
using NUnit.Framework;
using Tavolo.Core.Grid;
using Tavolo.Core.Maps;

namespace Tavolo.Core.Tests.Grid
{
    public class LineOfSightTests
    {
        static MapData Map(int cols, int rows, params (int c, int r, string tipo)[] cells)
        {
            var cs = string.Join(",", cells.Select(x => $@"{{""c"":{x.c},""r"":{x.r},""tipo"":""{x.tipo}""}}"));
            return MapLoader.Parse(@"{""versione"":1,""id"":""t"",""nome"":""T"",""immagine"":""i.png"",""griglia"":{""casellaPx"":64,""offsetXPx"":0,""offsetYPx"":0,""colonne"":" + cols + @",""righe"":" + rows + @"},""caselle"":[" + cs + "]}");
        }

        static GridPos P(int c, int r) => new GridPos(c, r);

        [Test]
        public void HasLine_OpenFloor_True() =>
            Assert.IsTrue(LineOfSight.HasLine(Map(8, 8), P(0, 0), P(7, 5)));

        [Test]
        public void HasLine_WallBetween_False() =>
            Assert.IsFalse(LineOfSight.HasLine(Map(8, 8, (2, 0, "muro")), P(0, 0), P(4, 0)));

        [Test]
        public void HasLine_ObstacleDoesNotBlock() =>
            Assert.IsTrue(LineOfSight.HasLine(Map(8, 8, (2, 0, "ostacolo")), P(0, 0), P(4, 0)));

        [Test]
        public void HasLine_ToAWallCellItself_True()
        {
            var m = Map(8, 8, (4, 0, "muro"), (0, 0, "muro"));
            Assert.IsTrue(LineOfSight.HasLine(m, P(0, 0), P(4, 0)));
        }

        [Test]
        public void HasLine_ThroughCornerOfTwoWalls_False() =>
            Assert.IsFalse(LineOfSight.HasLine(Map(8, 8, (1, 0, "muro"), (0, 1, "muro")), P(0, 0), P(2, 2)));

        [Test]
        public void HasLine_GrazingSingleWallCorner_True() =>
            Assert.IsTrue(LineOfSight.HasLine(Map(8, 8, (1, 0, "muro")), P(0, 0), P(2, 2)));

        [Test]
        public void HasLine_RationalSlopeThroughLatticeCorner()
        {
            // (0,0)->(3,1): il segmento passa esattamente per l'angolo tra (1,0),(2,0),(1,1),(2,1)
            Assert.IsFalse(LineOfSight.HasLine(Map(8, 8, (2, 0, "muro"), (1, 1, "muro")), P(0, 0), P(3, 1)));
            Assert.IsTrue(LineOfSight.HasLine(Map(8, 8, (2, 0, "muro")), P(0, 0), P(3, 1)));
        }

        [Test]
        public void CellsInRange_Melee_IsEightNeighbors()
        {
            var r = LineOfSight.CellsInRange(Map(11, 11), P(5, 5), 1);
            Assert.AreEqual(8, r.Count);
            Assert.IsFalse(r.Contains(P(5, 5)));
        }

        [Test]
        public void CellsInRange_ExcludesHiddenAndOutside()
        {
            var r = LineOfSight.CellsInRange(Map(5, 5, (1, 0, "muro")), P(0, 0), 3);
            Assert.IsFalse(r.Contains(P(2, 0)));
            Assert.IsTrue(r.Contains(P(1, 0)));
            Assert.IsTrue(r.All(p => p.C >= 0 && p.C < 5 && p.R >= 0 && p.R < 5));
        }

        [Test]
        public void Guards()
        {
            var m = Map(5, 5);
            Assert.Throws<ArgumentNullException>(() => LineOfSight.HasLine(null, P(0, 0), P(1, 1)));
            Assert.Throws<ArgumentNullException>(() => LineOfSight.CellsInRange(null, P(0, 0), 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => LineOfSight.CellsInRange(m, P(0, 0), -1));
            Assert.IsFalse(LineOfSight.HasLine(m, P(-1, 0), P(1, 1)));
            Assert.AreEqual(0, LineOfSight.CellsInRange(m, P(-1, 0), 3).Count);
        }

        [Test]
        public void CellsInRange_HugeRange_ClampsToMap()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var cells = LineOfSight.CellsInRange(Map(8, 8), P(3, 3), 1_000_000);
            Assert.AreEqual(63, cells.Count);
            Assert.Less(sw.ElapsedMilliseconds, 2000);
        }
    }
}
