using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Tavolo.Core.Sheets
{
    public sealed class SheetFormatException : Exception
    {
        public SheetFormatException(string message) : base(message) { }
    }

    /// <summary>Scheda Zeroll: tiene il JSON intero e tocca solo i campi gestiti, così l'export non perde nulla.</summary>
    public sealed class ZerollSheet
    {
        const string Formato = "zeroll-personaggio";
        const int SlotCount = 9;

        ZerollSheet(JObject root) { Root = root; }

        public JObject Root { get; }

        public static ZerollSheet Parse(string json)
        {
            if (json == null) throw new SheetFormatException("Scheda vuota.");
            JObject root;
            try
            {
                using var reader = new JsonTextReader(new StringReader(json))
                {
                    DateParseHandling = DateParseHandling.None,
                    FloatParseHandling = FloatParseHandling.Decimal
                };
                root = JObject.Load(reader);
            }
            catch (JsonException e)
            {
                throw new SheetFormatException("Scheda non valida: " + e.Message);
            }
            if (((root["formato"] as JValue)?.Value as string) != Formato)
                throw new SheetFormatException($"Formato scheda non supportato: atteso \"{Formato}\".");
            return new ZerollSheet(root);
        }

        public string ToJson()
        {
            var sw = new StringWriter { NewLine = "\n" };
            using (var w = new JsonTextWriter(sw) { Formatting = Formatting.Indented, Indentation = 2, IndentChar = ' ' })
                Root.WriteTo(w);
            return sw.ToString();
        }

        public string Nome => (string)Root["nome"];
        public int Livello => (int?)Root["livello"] ?? 0;
        public string AvatarDataUrl => (string)Root["avatar"];

        public int PfAttuali
        {
            get => (int?)Root.SelectToken("dati.pfAttuali") ?? 0;
            set => Dati()["pfAttuali"] = value;
        }

        public int PfTemporanei
        {
            get => (int?)Root.SelectToken("dati.pfTemporanei") ?? 0;
            set => Dati()["pfTemporanei"] = value;
        }

        public int[] SlotUsati
        {
            get
            {
                var r = new int[SlotCount];
                if (Root.SelectToken("dati.slotUsati") is JArray a)
                    for (int i = 0; i < SlotCount && i < a.Count; i++) r[i] = (int)a[i];
                return r;
            }
            set
            {
                if (value == null || value.Length != SlotCount)
                    throw new ArgumentException($"SlotUsati richiede {SlotCount} elementi.");
                Dati()["slotUsati"] = new JArray(value);
            }
        }

        JObject Dati()
        {
            var t = Root["dati"];
            if (t is JObject d) return d;
            if (t != null && t.Type != JTokenType.Null)
                throw new SheetFormatException("Il campo \"dati\" non è un oggetto.");
            return (JObject)(Root["dati"] = new JObject());
        }
    }
}
