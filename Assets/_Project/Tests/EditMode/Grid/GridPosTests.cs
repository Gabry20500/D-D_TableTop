using System.Linq;
using NUnit.Framework;
using Tavolo.Core.Grid;

namespace Tavolo.Core.Tests.Grid
{
    public class GridPosTests
    {
        [Test]
        public void Chebyshev_DiagonalCountsAsOne()
        {
            Assert.AreEqual(3, GridPos.Chebyshev(new GridPos(0, 0), new GridPos(3, 2)));
        }

        [TestCase(9f, 6)]
        [TestCase(1.5f, 1)]
        [TestCase(10f, 6)]
        [TestCase(0f, 0)]
        [TestCase(44.99f, 29)]
        [TestCase(45f, 30)]
        public void MetersToCells_FloorsToWholeCells(float meters, int cells)
        {
            Assert.AreEqual(cells, Units.MetersToCells(meters));
        }

        [Test]
        public void Neighbors8_ReturnsEightDistinctCells()
        {
            var n = new GridPos(5, 5).Neighbors8().ToList();
            Assert.AreEqual(8, n.Distinct().Count());
            Assert.IsFalse(n.Contains(new GridPos(5, 5)));
            Assert.IsTrue(n.All(p => GridPos.Chebyshev(p, new GridPos(5, 5)) == 1));
        }
    }
}
