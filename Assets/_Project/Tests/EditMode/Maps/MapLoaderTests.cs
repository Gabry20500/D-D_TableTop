using NUnit.Framework;
using Tavolo.Core.Grid;
using Tavolo.Core.Maps;

namespace Tavolo.Core.Tests.Maps
{
    public class MapLoaderTests
    {
        const string Sample = @"{""versione"":1,""id"":""ingresso"",""nome"":""Ingresso"",""immagine"":""immagine.png"",
 ""griglia"":{""casellaPx"":64,""offsetXPx"":0,""offsetYPx"":0,""colonne"":16,""righe"":12},
 ""caselle"":[{""c"":0,""r"":0,""tipo"":""muro""},{""c"":5,""r"":3,""tipo"":""ostacolo""},{""c"":6,""r"":3,""tipo"":""difficile""}],
 ""partenze"":[{""c"":2,""r"":5}]}";

        static string Grid(string g = @"""casellaPx"":64,""colonne"":16,""righe"":12", string extra = "") =>
            @"{""versione"":1,""id"":""x"",""nome"":""X"",""immagine"":""i.png""," + (g == null ? "" : @"""griglia"":{" + g + "},") + extra + @"""caselle"":[]}";

        [Test]
        public void Parse_ReadsGridAndCells()
        {
            var m = MapLoader.Parse(Sample);
            Assert.AreEqual("ingresso", m.Id);
            Assert.AreEqual("Ingresso", m.Name);
            Assert.AreEqual("immagine.png", m.Image);
            Assert.AreEqual(64f, m.Grid.CellSizePx);
            Assert.AreEqual(16, m.Grid.Cols);
            Assert.AreEqual(12, m.Grid.Rows);
            Assert.AreEqual(new GridPos(2, 5), m.StartPoints[0]);
            Assert.AreEqual(CellKind.Wall, m.KindAt(new GridPos(0, 0)));
            Assert.AreEqual(CellKind.Obstacle, m.KindAt(new GridPos(5, 3)));
            Assert.AreEqual(CellKind.Floor, m.KindAt(new GridPos(1, 1)));
            Assert.AreEqual(2, m.EnterCost(new GridPos(6, 3)));
            Assert.AreEqual(1, m.EnterCost(new GridPos(1, 1)));
            Assert.IsFalse(m.BlocksSight(new GridPos(5, 3)));
            Assert.IsTrue(m.BlocksSight(new GridPos(0, 0)));
            Assert.IsTrue(m.BlocksMovement(new GridPos(5, 3)));
            Assert.IsFalse(m.BlocksMovement(new GridPos(6, 3)));
        }

        [Test]
        public void Parse_IgnoresUnknownTopLevelKeys()
        {
            Assert.DoesNotThrow(() => MapLoader.Parse(Grid(extra: @"""passaggi"":[{""c"":1}],")));
        }

        [Test]
        public void Load_RejectsOutOfBoundsAndUnknownKinds()
        {
            var oob = Sample.Replace(@"{""c"":0,""r"":0,""tipo"":""muro""}", @"{""c"":16,""r"":0,""tipo"":""muro""}");
            StringAssert.Contains("16,0", Assert.Throws<MapFormatException>(() => MapLoader.Parse(oob)).Message);
            var lava = Sample.Replace(@"""tipo"":""muro""", @"""tipo"":""lava""");
            StringAssert.Contains("lava", Assert.Throws<MapFormatException>(() => MapLoader.Parse(lava)).Message);
        }

        [Test]
        public void Load_RejectsStartOutsideGrid()
        {
            var bad = Sample.Replace(@"{""c"":2,""r"":5}", @"{""c"":2,""r"":12}");
            StringAssert.Contains("2,12", Assert.Throws<MapFormatException>(() => MapLoader.Parse(bad)).Message);
        }

        [Test]
        public void Load_RejectsBadGridAndMalformedJson()
        {
            StringAssert.Contains("griglia", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Grid(null))).Message);
            StringAssert.Contains("colonne", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Grid(@"""casellaPx"":64,""colonne"":0,""righe"":1"))).Message);
            StringAssert.Contains("righe", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Grid(@"""casellaPx"":64,""colonne"":1,""righe"":-1"))).Message);
            StringAssert.Contains("casellaPx", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Grid(@"""casellaPx"":0,""colonne"":1,""righe"":1"))).Message);
            StringAssert.Contains("casellaPx", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Grid(@"""casellaPx"":""a"",""colonne"":1,""righe"":1"))).Message);
            StringAssert.Contains("colonne", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Grid(@"""casellaPx"":64,""colonne"":null,""righe"":1"))).Message);
            Assert.Throws<MapFormatException>(() => MapLoader.Parse("{"));
            Assert.Throws<MapFormatException>(() => MapLoader.Parse("[]"));
            Assert.Throws<MapFormatException>(() => MapLoader.Parse(Sample.Replace(@"""caselle"":[", @"""caselle"":[null,")));
            Assert.Throws<MapFormatException>(() => MapLoader.Parse(Sample.Replace(@"""versione"":1", @"""versione"":2")));
        }

        [Test]
        public void Load_RejectsOversizedIntegers()
        {
            const string big = "99999999999999999999";
            StringAssert.Contains("versione", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Sample.Replace(@"""versione"":1", @"""versione"":" + big))).Message);
            StringAssert.Contains("colonne", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Sample.Replace(@"""colonne"":16", @"""colonne"":" + big))).Message);
            StringAssert.Contains("casellaPx", Assert.Throws<MapFormatException>(() => MapLoader.Parse(Sample.Replace(@"""casellaPx"":64", @"""casellaPx"":" + big))).Message);
        }

        [Test]
        public void BlocksMovement_OutsideGridIsTrue()
        {
            var m = MapLoader.Parse(Sample);
            Assert.IsTrue(m.BlocksMovement(new GridPos(-1, 0)));
            Assert.IsTrue(m.BlocksMovement(new GridPos(16, 0)));
            Assert.IsTrue(m.BlocksMovement(new GridPos(0, 12)));
            Assert.IsFalse(m.BlocksSight(new GridPos(-1, 0)));
        }
    }
}
