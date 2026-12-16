using NUnit.Framework;
using Tavolo.Core.Grid;
using Tavolo.Core.Maps;
using Tavolo.Table;
using UnityEngine;

namespace Tavolo.Core.Tests
{
    public class GridMathTests
    {
        static readonly GridSpec Grid = new GridSpec(64, 0, 0, 16, 12);

        [Test]
        public void CellCenter_OfOrigin_IsHalfCellDown()
        {
            Assert.AreEqual(new Vector3(0.5f, -0.5f, 0f), GridMath.CellCenter(Grid, new GridPos(0, 0)));
        }

        [Test]
        public void CellCenter_IgnoresPixelOffset()
        {
            Assert.AreEqual(new Vector3(0.5f, -0.5f, 0f), GridMath.CellCenter(new GridSpec(64, 32, 48, 16, 12), new GridPos(0, 0)));
        }

        [Test]
        public void TryWorldToCell_RoundTripsCenter()
        {
            Assert.IsTrue(GridMath.TryWorldToCell(Grid, GridMath.CellCenter(Grid, new GridPos(3, 7)), out var p));
            Assert.AreEqual(new GridPos(3, 7), p);
        }

        [Test]
        public void TryWorldToCell_OutsideGrid_ReturnsFalse()
        {
            Assert.IsFalse(GridMath.TryWorldToCell(Grid, new Vector2(-0.1f, -1f), out _));
            Assert.IsFalse(GridMath.TryWorldToCell(Grid, new Vector2(16.5f, -1f), out _));
            Assert.IsFalse(GridMath.TryWorldToCell(Grid, new Vector2(1f, 0.5f), out _));
            Assert.IsFalse(GridMath.TryWorldToCell(Grid, new Vector2(1f, -12.5f), out _));
        }
    }
}
