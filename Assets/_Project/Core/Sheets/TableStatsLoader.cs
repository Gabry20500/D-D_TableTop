using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Tavolo.Core.Sheets
{
    public static class TableStatsLoader
    {
        const int SupportedVersion = 1;

        static readonly JsonSerializer Serializer = new JsonSerializer
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            MissingMemberHandling = MissingMemberHandling.Ignore
        };

        /// <summary>La sezione "tavolo" nella scheda ha la precedenza sul sidecar; null se nessuna fonte.</summary>
        public static TableStats Load(ZerollSheet sheet, string sidecarJsonOrNull)
        {
            JObject src = sheet.Root["tavolo"] as JObject;
            if (src == null && sidecarJsonOrNull != null)
            {
                try
                {
                    using var reader = new JsonTextReader(new StringReader(sidecarJsonOrNull))
                    {
                        DateParseHandling = DateParseHandling.None,
                        FloatParseHandling = FloatParseHandling.Decimal
                    };
                    src = JObject.Load(reader);
                }
                catch (JsonException e)
                {
                    throw new SheetFormatException("Sezione calcolata non valida: " + e.Message);
                }
            }
            if (src == null) return null;

            TableStats stats;
            try { stats = src.ToObject<TableStats>(Serializer); }
            catch (Exception e) when (e is JsonException || e is OverflowException || e is InvalidCastException)
            { throw new SheetFormatException("Sezione calcolata non valida: " + e.Message); }

            if (stats.Versione != SupportedVersion)
                throw new SheetFormatException($"Versione della sezione calcolata non supportata: {stats.Versione}.");
            // explicit JSON null overwrites the field initializers
            if (stats.Azioni == null || stats.Risorse == null || stats.TiriSalvezza == null || stats.Abilita == null)
                throw new SheetFormatException("Sezione calcolata non valida: \"" +
                    (stats.Azioni == null ? "azioni" : stats.Risorse == null ? "risorse" : stats.TiriSalvezza == null ? "tiriSalvezza" : "abilita") + "\" è null.");
            if (stats.Azioni.Contains(null)) throw new SheetFormatException("Sezione calcolata non valida: \"azioni\" contiene un elemento null.");
            if (stats.Risorse.Contains(null)) throw new SheetFormatException("Sezione calcolata non valida: \"risorse\" contiene un elemento null.");
            Check("velocitaM", stats.VelocitaM);
            foreach (var a in stats.Azioni)
            {
                Check("gittataM", a.GittataM);
                Check("gittataLungaM", a.GittataLungaM);
                Check("portataM", a.PortataM);
            }
            return stats;
        }

        static void Check(string field, float? value)
        {
            if (value.HasValue && !(value.Value >= 0 && value.Value <= 10000)) // also rejects NaN/Infinity
                throw new SheetFormatException($"Valore non valido per \"{field}\": {value}.");
        }
    }
}
