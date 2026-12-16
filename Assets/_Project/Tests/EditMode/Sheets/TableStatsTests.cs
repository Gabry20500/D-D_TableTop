using System.IO;
using NUnit.Framework;
using Tavolo.Core.Sheets;
using UnityEngine;

namespace Tavolo.Core.Tests.Sheets
{
    public class TableStatsTests
    {
        const string Sidecar = "{\"versione\":1,\"ca\":15,\"velocitaM\":9,\"azioni\":[{\"id\":\"arco-lungo\",\"nome\":\"Arco\",\"gittataM\":45}]}";

        static ZerollSheet Sheet(string extra = "") =>
            ZerollSheet.Parse("{\"formato\":\"zeroll-personaggio\",\"nome\":\"X\"" + extra + "}");

        [Test]
        public void Load_FromSidecar()
        {
            var t = TableStatsLoader.Load(Sheet(), Sidecar);
            Assert.AreEqual(15, t.Ca);
            Assert.AreEqual(30, t.Azioni[0].RangeCells);
        }

        [Test]
        public void Load_SheetKeyWinsOverSidecar()
        {
            var t = TableStatsLoader.Load(Sheet(",\"tavolo\":{\"versione\":1,\"ca\":18}"), Sidecar);
            Assert.AreEqual(18, t.Ca);
        }

        [Test]
        public void Load_IntegerOverflow_ThrowsSheetFormat() =>
            Assert.Throws<SheetFormatException>(() => TableStatsLoader.Load(Sheet(), "{\"versione\":1,\"ca\":99999999999999999999}"));

        [Test]
        public void Load_NoSource_ReturnsNull() => Assert.IsNull(TableStatsLoader.Load(Sheet(), null));

        [Test]
        public void Load_MeleeUsesReach()
        {
            var t = TableStatsLoader.Load(Sheet(), "{\"versione\":1,\"azioni\":[{\"id\":\"s\",\"portataM\":1.5}]}");
            Assert.AreEqual(1, t.Azioni[0].RangeCells);
        }

        [Test]
        public void Load_RejectsUnknownVersion()
        {
            Assert.Throws<SheetFormatException>(() => TableStatsLoader.Load(Sheet(), "{\"versione\":2}"));
        }

        [TestCase("{\"versione\":1,\"velocitaM\":10001}", "velocitaM")]
        [TestCase("{\"versione\":1,\"azioni\":[{\"id\":\"a\",\"gittataM\":999999}]}", "gittataM")]
        [TestCase("{\"versione\":1,\"azioni\":[{\"id\":\"a\",\"gittataLungaM\":1e30}]}", "gittataLungaM")]
        [TestCase("{\"versione\":1,\"azioni\":[{\"id\":\"a\",\"portataM\":10001}]}", "portataM")]
        [TestCase("{\"versione\":1,\"velocitaM\":-1}", "velocitaM")]
        [TestCase("{\"versione\":1,\"azioni\":[{\"id\":\"a\",\"gittataM\":-3}]}", "gittataM")]
        [TestCase("{\"versione\":1,\"azioni\":[{\"id\":\"a\",\"gittataLungaM\":-3}]}", "gittataLungaM")]
        [TestCase("{\"versione\":1,\"azioni\":[{\"id\":\"a\",\"portataM\":-3}]}", "portataM")]
        public void Load_RejectsNegativeDistances(string json, string field)
        {
            var ex = Assert.Throws<SheetFormatException>(() => TableStatsLoader.Load(Sheet(), json));
            StringAssert.Contains(field, ex.Message);
        }

        [TestCase("{\"versione\":1,\"azioni\":null}", "azioni")]
        [TestCase("{\"versione\":1,\"azioni\":[null]}", "azioni")]
        [TestCase("{\"versione\":1,\"risorse\":null}", "risorse")]
        [TestCase("{\"versione\":1,\"risorse\":[null]}", "risorse")]
        [TestCase("{\"versione\":1,\"tiriSalvezza\":null}", "tiriSalvezza")]
        [TestCase("{\"versione\":1,\"abilita\":null}", "abilita")]
        public void Load_RejectsNullCollections(string json, string field)
        {
            var ex = Assert.Throws<SheetFormatException>(() => TableStatsLoader.Load(Sheet(), json));
            StringAssert.Contains(field, ex.Message);
        }

        [Test]
        public void EscharrSample_Loads()
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Esempi", "Escharr_Nefarius.tavolo.json");
            var t = TableStatsLoader.Load(Sheet(), File.ReadAllText(path));
            Assert.AreEqual(2, t.Azioni.Count);
            Assert.AreEqual(15, t.Ca);
        }
    }
}
