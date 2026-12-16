using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Tavolo.Core.Grid;

namespace Tavolo.Core.Maps
{
    public static class MapLoader
    {
        const int SupportedVersion = 1;

        public static MapData Parse(string json)
        {
            try { return ParseRoot(json); }
            catch (JsonException e) { throw new MapFormatException("Mappa non valida: " + e.Message); }
        }

        static MapData ParseRoot(string json)
        {
            JToken token;
            using (var reader = new JsonTextReader(new StringReader(json ?? ""))
            {
                DateParseHandling = DateParseHandling.None,
                FloatParseHandling = FloatParseHandling.Decimal
            })
                token = JToken.Load(reader);
            if (!(token is JObject root)) throw new MapFormatException("Mappa non valida: la radice non è un oggetto.");

            if (Int(root, "versione") != SupportedVersion)
                throw new MapFormatException("Versione della mappa non supportata o mancante.");

            if (!(root["griglia"] is JObject g)) throw new MapFormatException("Campo \"griglia\" mancante o non valido.");
            var size = Num(g, "casellaPx");
            if (!(size > 0) || float.IsInfinity(size)) throw new MapFormatException($"Valore non valido per \"casellaPx\": {size}.");
            var cols = Int(g, "colonne");
            var rows = Int(g, "righe");
            if (cols <= 0) throw new MapFormatException($"Valore non valido per \"colonne\": {cols}.");
            if (rows <= 0) throw new MapFormatException($"Valore non valido per \"righe\": {rows}.");
            var grid = new GridSpec(size, g["offsetXPx"] == null ? 0 : Num(g, "offsetXPx"),
                g["offsetYPx"] == null ? 0 : Num(g, "offsetYPx"), cols, rows);

            var cells = new Dictionary<GridPos, CellKind>();
            foreach (var item in Items(root, "caselle"))
            {
                var p = Pos(item);
                if (!grid.Contains(p)) throw new MapFormatException($"Casella fuori dalla griglia: {p.C},{p.R}.");
                var tipo = Str(item, "tipo");
                CellKind kind;
                switch (tipo)
                {
                    case "muro": kind = CellKind.Wall; break;
                    case "ostacolo": kind = CellKind.Obstacle; break;
                    case "difficile": kind = CellKind.DifficultTerrain; break;
                    default: throw new MapFormatException($"Tipo di casella sconosciuto \"{tipo}\" in {p.C},{p.R}.");
                }
                cells[p] = kind;
            }

            var starts = new List<GridPos>();
            foreach (var item in Items(root, "partenze"))
            {
                var p = Pos(item);
                if (!grid.Contains(p)) throw new MapFormatException($"Punto di partenza fuori dalla griglia: {p.C},{p.R}.");
                starts.Add(p);
            }

            return new MapData(Str(root, "id"), Str(root, "nome"), Str(root, "immagine"), grid, cells, starts);
        }

        static IEnumerable<JObject> Items(JObject o, string field)
        {
            if (o[field] == null) yield break;
            if (!(o[field] is JArray arr)) throw new MapFormatException($"Campo \"{field}\" non valido.");
            foreach (var t in arr)
                yield return t as JObject ?? throw new MapFormatException($"Elemento non valido in \"{field}\".");
        }

        static GridPos Pos(JObject o) => new GridPos(Int(o, "c"), Int(o, "r"));

        static int Int(JObject o, string field)
        {
            if (!(o[field] is JValue v) || v.Type != JTokenType.Integer)
                throw new MapFormatException($"Campo \"{field}\" mancante o non intero.");
            try { return Convert.ToInt32(v.Value); }
            catch (Exception e) when (e is OverflowException || e is InvalidCastException || e is FormatException) { throw new MapFormatException($"Valore non valido per \"{field}\"."); }
        }

        static float Num(JObject o, string field)
        {
            if (!(o[field] is JValue v) || (v.Type != JTokenType.Integer && v.Type != JTokenType.Float))
                throw new MapFormatException($"Campo \"{field}\" mancante o non numerico.");
            try { return Convert.ToSingle(v.Value); }
            catch (Exception e) when (e is OverflowException || e is InvalidCastException || e is FormatException)
            { throw new MapFormatException($"Valore non valido per \"{field}\"."); }
        }

        static string Str(JObject o, string field)
        {
            if (!(o[field] is JValue v) || v.Type != JTokenType.String)
                throw new MapFormatException($"Campo \"{field}\" mancante o non testo.");
            return (string)v.Value;
        }
    }
}
