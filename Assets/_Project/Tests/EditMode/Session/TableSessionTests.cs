using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tavolo.Core.Grid;
using Tavolo.Core.Maps;
using Tavolo.Core.Session;
using Tavolo.Core.Sheets;

namespace Tavolo.Core.Tests.Session
{
    public class TableSessionTests
    {
        static MapData Map(int cols, int rows, params (int c, int r, string tipo)[] cells)
        {
            var cs = string.Join(",", cells.Select(x => $@"{{""c"":{x.c},""r"":{x.r},""tipo"":""{x.tipo}""}}"));
            return MapLoader.Parse(@"{""versione"":1,""id"":""t"",""nome"":""T"",""immagine"":""i.png"",""griglia"":{""casellaPx"":64,""offsetXPx"":0,""offsetYPx"":0,""colonne"":" + cols + @",""righe"":" + rows + @"},""caselle"":[" + cs + "]}");
        }

        static GridPos P(int c, int r) => new GridPos(c, r);

        static TableStats Stats(float speed = 9f, string danni = "1d8+3 perforanti") => new TableStats
        {
            VelocitaM = speed,
            Azioni = new List<ActionDef>
            {
                new ActionDef { Id = "arco", Nome = "Arco", GittataM = 45f, TiroPerColpire = 5, Danni = danni },
                new ActionDef { Id = "gesto", Nome = "Gesto", GittataM = 4.5f },
            }
        };

        static TableSession Session(MapData map, int die = 10) => new TableSession(map, sides => Math.Min(die, sides));

        [Test]
        public void BeginMove_HighlightsReachableWithinSpeed()
        {
            var s = Session(Map(20, 20));
            s.Add("a", "A", P(10, 10), Stats());
            s.BeginMove("a");
            Assert.AreEqual(HighlightKind.Move, s.Mode);
            Assert.AreEqual(13 * 13 - 1, s.Highlighted.Count);
            Assert.IsTrue(s.Highlighted.Contains(P(16, 16)));
            Assert.IsFalse(s.Highlighted.Contains(P(17, 10)));
        }

        [Test]
        public void ConfirmCell_Move_UpdatesPositionAndBudget()
        {
            var s = Session(Map(20, 20));
            var a = s.Add("a", "A", P(10, 10), Stats());
            var changed = 0;
            s.Changed += () => changed++;
            s.BeginMove("a");
            changed = 0;
            var ev = s.ConfirmCell(P(12, 10)) as Moved;
            Assert.NotNull(ev);
            Assert.AreEqual(2, ev.Cost);
            Assert.AreEqual(P(10, 10), ev.From);
            Assert.AreEqual(P(12, 10), ev.To);
            Assert.AreEqual(P(12, 10), a.Pos);
            Assert.AreEqual(4, a.MovementLeftCells);
            Assert.AreEqual(HighlightKind.None, s.Mode);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void BeginMove_OtherCombatantsBlock()
        {
            var s = Session(Map(5, 1));
            s.Add("a", "A", P(0, 0), Stats());
            s.Add("b", "B", P(1, 0), Stats());
            s.BeginMove("a");
            Assert.AreEqual(0, s.Highlighted.Count);
        }

        [Test]
        public void ResetMovement_RestoresBudget()
        {
            var s = Session(Map(20, 20));
            var a = s.Add("a", "A", P(10, 10), Stats());
            s.BeginMove("a");
            s.ConfirmCell(P(12, 10));
            s.ResetMovement("a");
            Assert.AreEqual(6, a.MovementLeftCells);
        }

        [Test]
        public void BeginAction_HighlightsCellsInRangeWithSight()
        {
            var s = Session(Map(40, 5, (5, 2, "muro")));
            s.Add("a", "A", P(0, 2), Stats());
            s.BeginAction("a", "arco");
            Assert.AreEqual(HighlightKind.Target, s.Mode);
            Assert.IsTrue(s.Highlighted.Contains(P(4, 2)));
            Assert.IsFalse(s.Highlighted.Contains(P(10, 2)));
        }

        [Test]
        public void BeginAction_ExcludesWallCells()
        {
            var s = Session(Map(10, 5, (5, 2, "muro")));
            s.Add("a", "A", P(0, 2), Stats());
            s.BeginAction("a", "arco");
            Assert.IsFalse(s.Highlighted.Contains(P(5, 2)));
        }

        [Test]
        public void ConfirmCell_Action_RollsToHitAndDamage()
        {
            var s = Session(Map(10, 5));
            s.Add("a", "A", P(0, 2), Stats());
            s.Add("b", "B", P(3, 2), Stats());
            s.BeginAction("a", "arco");
            var ev = s.ConfirmCell(P(3, 2)) as ActionUsed;
            Assert.NotNull(ev);
            Assert.AreEqual("arco", ev.ActionId);
            Assert.AreEqual("b", ev.TargetIdOrNull);
            Assert.AreEqual(15, ev.ToHit.Value.Total);
            Assert.AreEqual(8 + 3, ev.Damage.Value.Total);
            Assert.AreEqual(HighlightKind.None, s.Mode);
        }

        [Test]
        public void ConfirmCell_Action_NoToHitAndUnparsableDamage()
        {
            var s = Session(Map(10, 5));
            s.Add("a", "A", P(0, 2), Stats(danni: "boh"));
            s.BeginAction("a", "arco");
            var ev = (ActionUsed)s.ConfirmCell(P(3, 2));
            Assert.IsNull(ev.Damage);
            Assert.IsNull(ev.TargetIdOrNull);
            s.BeginAction("a", "gesto");
            var ev2 = (ActionUsed)s.ConfirmCell(P(2, 2));
            Assert.IsNull(ev2.ToHit);
            Assert.IsNull(ev2.Damage);
        }

        [Test]
        public void ConfirmCell_OutsideHighlight_IsIgnored()
        {
            var s = Session(Map(20, 20));
            s.Add("a", "A", P(10, 10), Stats());
            s.BeginMove("a");
            var changed = 0;
            s.Changed += () => changed++;
            Assert.IsNull(s.ConfirmCell(P(19, 19)));
            Assert.IsNull(s.ConfirmCell(P(-1, 3)));
            Assert.IsNull(s.ConfirmCell(P(50, 3)));
            Assert.AreEqual(HighlightKind.Move, s.Mode);
            Assert.AreEqual(P(10, 10), s.Combatants[0].Pos);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void ConfirmCell_WithNoMode_IsIgnored()
        {
            var s = Session(Map(5, 5));
            s.Add("a", "A", P(0, 0), Stats());
            Assert.IsNull(s.ConfirmCell(P(1, 1)));
        }

        [Test]
        public void Cancel_ClearsHighlight()
        {
            var s = Session(Map(20, 20));
            s.Add("a", "A", P(10, 10), Stats());
            s.BeginMove("a");
            var changed = 0;
            s.Changed += () => changed++;
            s.Cancel();
            Assert.AreEqual(HighlightKind.None, s.Mode);
            Assert.AreEqual(0, s.Highlighted.Count);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void BeginAction_UnknownAction_Throws()
        {
            var s = Session(Map(5, 5));
            s.Add("a", "A", P(0, 0), Stats());
            Assert.Throws<ArgumentException>(() => s.BeginAction("a", "nope"));
        }

        [Test]
        public void UnknownCombatant_Throws()
        {
            var s = Session(Map(5, 5));
            Assert.Throws<ArgumentException>(() => s.BeginMove("x"));
            Assert.Throws<ArgumentException>(() => s.BeginAction("x", "arco"));
        }

        [Test]
        public void Add_InvalidArguments_Throw()
        {
            var s = Session(Map(5, 5, (2, 2, "muro")));
            s.Add("a", "A", P(0, 0), Stats());
            Assert.Throws<ArgumentException>(() => s.Add("a", "A", P(1, 1), Stats()));
            Assert.Throws<ArgumentException>(() => s.Add("b", "B", P(1, 1), null));
            Assert.Throws<ArgumentException>(() => s.Add("b", "B", P(9, 9), Stats()));
            Assert.Throws<ArgumentException>(() => s.Add("b", "B", P(2, 2), Stats()));
            Assert.Throws<ArgumentException>(() => s.Add("b", "B", P(0, 0), Stats()));
        }

        [Test]
        public void Add_DuringMove_InvalidatesOccupiedDestination()
        {
            var s = Session(Map(20, 20));
            var a = s.Add("a", "A", P(10, 10), Stats());
            s.BeginMove("a");
            Assert.IsTrue(s.Highlighted.Contains(P(12, 10)));
            s.Add("b", "B", P(12, 10), Stats());
            Assert.IsNull(s.ConfirmCell(P(12, 10)));
            Assert.AreEqual(P(10, 10), a.Pos);
            Assert.AreEqual(P(12, 10), s.Combatants[1].Pos);
        }

        [Test]
        public void ResetMovement_ActiveInMove_RecomputesHighlight()
        {
            var s = Session(Map(20, 20));
            s.Add("a", "A", P(10, 10), Stats());
            s.BeginMove("a");
            s.ConfirmCell(P(12, 10));
            s.BeginMove("a");
            Assert.AreEqual(9 * 9 - 1, s.Highlighted.Count);
            var changed = 0;
            s.Changed += () => changed++;
            s.ResetMovement("a");
            Assert.AreEqual(13 * 13 - 1, s.Highlighted.Count);
            Assert.AreEqual(1, changed);
        }
    }
}
