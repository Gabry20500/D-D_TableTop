using Tavolo.Core.Grid;
using Tavolo.Core.Sheets;

namespace Tavolo.Core.Session
{
    public sealed class Combatant
    {
        public string Id { get; }
        public string Name { get; }
        public GridPos Pos { get; internal set; }
        public TableStats Stats { get; }
        public int MovementLeftCells { get; internal set; }

        internal Combatant(string id, string name, GridPos pos, TableStats stats)
        {
            Id = id; Name = name; Pos = pos; Stats = stats;
            MovementLeftCells = Units.MetersToCells(stats.VelocitaM);
        }
    }
}
