using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Tavolo.Core.Sheets;

namespace Tavolo.Core.Tests.Sheets
{
    public class ZerollSheetTests
    {
        const string Basic = "{\n  \"formato\": \"zeroll-personaggio\",\n  \"nome\": \"Escharr\",\n  \"livello\": 8,\n  \"avatar\": \"data:image/png;base64,AAAA\",\n  \"esportatoIl\": \"2026-12-15T22:28:32.432Z\",\n  \"dati\": {\n    \"pfAttuali\": 22,\n    \"pfTemporanei\": 0,\n    \"peso\": 29.5,\n    \"pesoB\": 29.50,\n    \"quando\": \"2026-12-15T22:28:32+00:00\",\n    \"data\": \"2026-12-15T22:28:32.50Z\",\n    \"slotUsati\": [1,0,0,0,0,0,0,0,0]\n  },\n  \"inventario\": [{\"nome\": \"Pergamena di Invisibilità\"}],\n  \"xyz\": {\"a\": [1, {\"b\": null}]}\n}";

        const string Sparse = "{\"formato\":\"zeroll-personaggio\",\"nome\":\"X\",\"livello\":1,\"dati\":{\"pfAttuali\":3}}";

        [Test]
        public void Parse_ReadsBasicFields()
        {
            var s = ZerollSheet.Parse(Basic);
            Assert.AreEqual("Escharr", s.Nome);
            Assert.AreEqual(8, s.Livello);
            Assert.AreEqual(22, s.PfAttuali);
            Assert.AreEqual("data:image/png;base64,AAAA", s.AvatarDataUrl);
        }

        [Test]
        public void Parse_RejectsOtherFormat()
        {
            var ex = Assert.Throws<SheetFormatException>(() => ZerollSheet.Parse("{\"formato\":\"altro\"}"));
            StringAssert.Contains("zeroll-personaggio", ex.Message);
        }

        [Test]
        public void RoundTrip_UnchangedIsDeepEqual()
        {
            var s = ZerollSheet.Parse(Basic);
            Assert.IsTrue(JToken.DeepEquals(JToken.Parse(Basic), JToken.Parse(s.ToJson())));
        }

        [Test]
        public void RoundTrip_PreservesDatesDecimalsAndAccents()
        {
            var json = ZerollSheet.Parse(Basic).ToJson();
            StringAssert.Contains("\"2026-12-15T22:28:32.432Z\"", json);
            StringAssert.Contains("\"peso\": 29.5,", json);
            StringAssert.Contains("\"pesoB\": 29.50,", json);
            StringAssert.Contains("\"quando\": \"2026-12-15T22:28:32+00:00\"", json);
            StringAssert.Contains("\"data\": \"2026-12-15T22:28:32.50Z\"", json);
            StringAssert.Contains("Invisibilità", json);
            var xyz = JObject.Parse(json)["xyz"];
            Assert.IsTrue(JToken.DeepEquals(JToken.Parse("{\"a\":[1,{\"b\":null}]}"), xyz));
        }

        [Test]
        public void Setters_ChangeOnlyTheirField()
        {
            var s = ZerollSheet.Parse(Basic);
            s.PfAttuali = 10;
            s.SlotUsati = new[] { 3, 2, 0, 0, 0, 0, 0, 0, 0 };
            var o = JObject.Parse(s.ToJson());
            Assert.AreEqual(10, (int)o["dati"]["pfAttuali"]);
            CollectionAssert.AreEqual(new[] { 3, 2, 0, 0, 0, 0, 0, 0, 0 }, o["dati"]["slotUsati"].Select(t => (int)t).ToArray());
            var expected = JObject.Parse(Basic);
            expected["dati"]["pfAttuali"] = 10;
            expected["dati"]["slotUsati"] = JToken.Parse("[3,2,0,0,0,0,0,0,0]");
            Assert.IsTrue(JToken.DeepEquals(expected, o));
        }

        [Test]
        public void MissingFields_ReturnDefaults()
        {
            var s = ZerollSheet.Parse(Sparse);
            Assert.IsNull(s.AvatarDataUrl);
            CollectionAssert.AreEqual(new int[9], s.SlotUsati);
            Assert.AreEqual(0, s.PfTemporanei);
            s.SlotUsati = new[] { 1, 0, 0, 0, 0, 0, 0, 0, 0 };
            Assert.AreEqual(1, (int)JObject.Parse(s.ToJson())["dati"]["slotUsati"][0]);
        }

        [Test]
        public void ToJson_IsIndentedWithTwoSpaces()
        {
            StringAssert.StartsWith("{\n  \"formato\"", ZerollSheet.Parse(Basic).ToJson());
        }

        [TestCase("{\"formato\":{}}")]
        [TestCase("{\"formato\":[1]}")]
        public void Parse_NonStringFormat_ThrowsSheetFormatException(string json)
        {
            Assert.Throws<SheetFormatException>(() => ZerollSheet.Parse(json));
        }

        [Test]
        public void Parse_Null_ThrowsSheetFormatException()
        {
            Assert.Throws<SheetFormatException>(() => ZerollSheet.Parse(null));
        }

        [Test]
        public void NonObjectDati_GettersDefault_SettersThrow_DataKept()
        {
            const string json = "{\"formato\":\"zeroll-personaggio\",\"dati\":[1,2]}";
            var s = ZerollSheet.Parse(json);
            Assert.AreEqual(0, s.PfAttuali);
            CollectionAssert.AreEqual(new int[9], s.SlotUsati);
            Assert.Throws<SheetFormatException>(() => s.PfAttuali = 5);
            Assert.Throws<SheetFormatException>(() => s.SlotUsati = new int[9]);
            Assert.IsTrue(JToken.DeepEquals(JToken.Parse(json), JToken.Parse(s.ToJson())));
        }
    }
}
