using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Tavolo.Core.Grid;

namespace Tavolo.Core.Sheets
{
    public sealed class TableStats
    {
        public int Versione;
        public int Ca;
        public float VelocitaM;
        public int PfMassimi;
        public int Iniziativa;
        public Dictionary<string, int> TiriSalvezza = new Dictionary<string, int>();
        public Dictionary<string, int> Abilita = new Dictionary<string, int>();
        public List<ActionDef> Azioni = new List<ActionDef>();
        public List<ResourceDef> Risorse = new List<ResourceDef>();
    }

    public sealed class ActionDef
    {
        public string Id;
        public string Nome;
        public string Tipo;
        public int? Livello;
        public int? TiroPerColpire;
        public int? Cd;
        public string Danni;
        public float? GittataM;
        public float? GittataLungaM;
        public float? PortataM;
        public JToken Area;
        public JObject Costo;
        public string Descrizione;

        [JsonIgnore] public int RangeCells => Units.MetersToCells(GittataM ?? PortataM ?? 1.5f);
    }

    public sealed class ResourceDef
    {
        public string Id;
        public string Nome;
        public int Max;
    }
}
