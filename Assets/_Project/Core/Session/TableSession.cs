using System;
using System.Collections.Generic;
using System.Linq;
using Tavolo.Core.Dice;
using Tavolo.Core.Grid;
using Tavolo.Core.Maps;
using Tavolo.Core.Sheets;

namespace Tavolo.Core.Session
{
    public enum HighlightKind { None, Move, Target }

    public abstract class SessionEvent { }

    public sealed class Moved : SessionEvent
    {
        public string Id { get; }
        public GridPos From { get; }
        public GridPos To { get; }
        public int Cost { get; }
        public Moved(string id, GridPos from, GridPos to, int cost) { Id = id; From = from; To = to; Cost = cost; }
    }

    public sealed class ActionUsed : SessionEvent
    {
        public string Id { get; }
        public string ActionId { get; }
        public GridPos Target { get; }
        public string TargetIdOrNull { get; }
        public DiceRoll? ToHit { get; }
        public DiceRoll? Damage { get; }
        public ActionUsed(string id, string actionId, GridPos target, string targetIdOrNull, DiceRoll? toHit, DiceRoll? damage)
        {
            Id = id; ActionId = actionId; Target = target; TargetIdOrNull = targetIdOrNull; ToHit = toHit; Damage = damage;
        }
    }

    public sealed class TableSession
    {
        readonly MapData _map;
        readonly Func<int, int> _rollDie;
        readonly List<Combatant> _combatants = new List<Combatant>();
        // cella -> costo (solo Move); in Target il valore e' 0
        readonly Dictionary<GridPos, int> _highlight = new Dictionary<GridPos, int>();
        Combatant _active;
        ActionDef _action;

        public event Action Changed;

        public TableSession(MapData map, Func<int, int> rollDie)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _rollDie = rollDie ?? throw new ArgumentNullException(nameof(rollDie));
        }

        public IReadOnlyList<Combatant> Combatants => _combatants;
        public HighlightKind Mode { get; private set; }
        public IReadOnlyCollection<GridPos> Highlighted => _highlight.Keys;

        public Combatant Add(string id, string name, GridPos pos, TableStats stats)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Id mancante.", nameof(id));
            if (stats == null) throw new ArgumentException("Statistiche mancanti.", nameof(stats));
            if (Find(id) != null) throw new ArgumentException($"Id duplicato: {id}.", nameof(id));
            if (_map.BlocksMovement(pos) || _combatants.Any(c => c.Pos.Equals(pos)))
                throw new ArgumentException($"Casella {pos} non valida o occupata.", nameof(pos));
            var c = new Combatant(id, name, pos, stats);
            _combatants.Add(c);
            if (Mode == HighlightKind.Move) { FillMove(_active); Changed?.Invoke(); } // la nuova pedina occupa una casella
            return c;
        }

        public void BeginMove(string combatantId)
        {
            var c = Get(combatantId);
            Start(c, null, HighlightKind.Move, MoveCells(c));
        }

        Dictionary<GridPos, int> MoveCells(Combatant c) =>
            Pathfinding.Reachable(_map, c.Pos, c.MovementLeftCells,
                new HashSet<GridPos>(_combatants.Where(o => o != c).Select(o => o.Pos)));

        void FillMove(Combatant c)
        {
            _highlight.Clear();
            foreach (var kv in MoveCells(c)) _highlight[kv.Key] = kv.Value;
        }

        public void BeginAction(string combatantId, string actionId)
        {
            var c = Get(combatantId);
            var action = c.Stats.Azioni?.FirstOrDefault(a => a != null && a.Id == actionId)
                ?? throw new ArgumentException($"Azione sconosciuta: {actionId}.", nameof(actionId));
            var cells = LineOfSight.CellsInRange(_map, c.Pos, action.RangeCells)
                .Where(p => _map.KindAt(p) != CellKind.Wall) // nessuna creatura sta in un muro
                .ToDictionary(p => p, _ => 0);
            Start(c, action, HighlightKind.Target, cells);
        }

        public SessionEvent ConfirmCell(GridPos cell)
        {
            if (Mode == HighlightKind.None || !_highlight.TryGetValue(cell, out var cost)) return null;
            SessionEvent ev;
            if (Mode == HighlightKind.Move)
            {
                if (_combatants.Any(o => o != _active && o.Pos.Equals(cell))) return null;
                ev = new Moved(_active.Id, _active.Pos, cell, cost);
                _active.Pos = cell;
                _active.MovementLeftCells -= cost;
            }
            else
            {
                var target = _combatants.FirstOrDefault(o => o.Pos.Equals(cell));
                DiceRoll? toHit = null, damage = null;
                if (_action.TiroPerColpire.HasValue
                    && DiceExpression.TryParse($"1d20{(_action.TiroPerColpire.Value < 0 ? "-" : "+")}{Math.Abs(_action.TiroPerColpire.Value)}", out var hit))
                    toHit = hit.Roll(_rollDie);
                if (DiceExpression.TryParse(_action.Danni, out var dmg)) damage = dmg.Roll(_rollDie);
                ev = new ActionUsed(_active.Id, _action.Id, cell, target?.Id, toHit, damage);
            }
            Clear();
            Changed?.Invoke();
            return ev;
        }

        public void Cancel()
        {
            Clear();
            Changed?.Invoke();
        }

        public void ResetMovement(string combatantId)
        {
            var c = Get(combatantId);
            c.MovementLeftCells = Units.MetersToCells(c.Stats.VelocitaM);
            if (Mode == HighlightKind.Move && _active == c) FillMove(c);
            Changed?.Invoke();
        }

        void Start(Combatant c, ActionDef action, HighlightKind mode, Dictionary<GridPos, int> cells)
        {
            Clear();
            _active = c; _action = action; Mode = mode;
            foreach (var kv in cells) _highlight[kv.Key] = kv.Value;
            Changed?.Invoke();
        }

        void Clear()
        {
            _highlight.Clear();
            _active = null; _action = null; Mode = HighlightKind.None;
        }

        Combatant Find(string id) => _combatants.FirstOrDefault(c => c.Id == id);

        Combatant Get(string id) => Find(id) ?? throw new ArgumentException($"Pedina sconosciuta: {id}.", nameof(id));
    }
}
