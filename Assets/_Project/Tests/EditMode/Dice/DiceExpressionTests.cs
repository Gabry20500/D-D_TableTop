using System;
using NUnit.Framework;
using Tavolo.Core.Dice;

namespace Tavolo.Core.Tests.Dice
{
    public class DiceExpressionTests
    {
        [Test]
        public void Parse_DamageWithSuffix()
        {
            Assert.IsTrue(DiceExpression.TryParse("1d8+9 perforanti", out var e));
            Assert.AreEqual(1, e.Count);
            Assert.AreEqual(8, e.Sides);
            Assert.AreEqual(9, e.Modifier);
            Assert.AreEqual("perforanti", e.Suffix);
        }

        [Test]
        public void Parse_NegativeModifierAndNoModifier()
        {
            Assert.IsTrue(DiceExpression.TryParse("2d6-1", out var a));
            Assert.AreEqual(-1, a.Modifier);
            Assert.IsTrue(DiceExpression.TryParse("1d20", out var b));
            Assert.AreEqual(0, b.Modifier);
            Assert.AreEqual("", b.Suffix);
        }

        [TestCase("abc")]
        [TestCase("0d6")]
        [TestCase("1d0")]
        [TestCase("1d1")]
        [TestCase("101d6")]
        [TestCase("1d101")]
        [TestCase("99999999999d6")]
        [TestCase("1d6+1001")]
        [TestCase("1d6-1001")]
        [TestCase("1d8+1d6 perforanti")]
        [TestCase("1d20abc")]
        [TestCase("1d6+99999999999")]
        [TestCase("")]
        [TestCase(null)]
        public void Parse_RejectsGarbage(string text)
        {
            Assert.IsFalse(DiceExpression.TryParse(text, out var e));
            Assert.IsNull(e);
        }

        [Test]
        public void Parse_AcceptsModifierBounds()
        {
            Assert.IsTrue(DiceExpression.TryParse("1d6+1000", out _));
            Assert.IsTrue(DiceExpression.TryParse("1d6-1000", out _));
        }

        [Test]
        public void Roll_UsesInjectedDie()
        {
            DiceExpression.TryParse("2d6+3", out var e);
            var r = e.Roll(_ => 6);
            Assert.AreEqual(15, r.Total);
            Assert.AreEqual("2d6+3 → [6, 6] + 3 = 15", r.Text);
        }

        [Test]
        public void Text_NoModifier()
        {
            DiceExpression.TryParse("1d20", out var e);
            Assert.AreEqual("1d20 → [14] = 14", e.Roll(_ => 14).Text);
        }

        [Test]
        public void Text_NegativeModifier()
        {
            DiceExpression.TryParse("2d6-1", out var e);
            int[] seq = { 3, 4 };
            int i = 0;
            var r = e.Roll(_ => seq[i++]);
            Assert.AreEqual(6, r.Total);
            Assert.AreEqual("2d6-1 → [3, 4] - 1 = 6", r.Text);
        }

        [Test]
        public void Text_WithSuffix()
        {
            DiceExpression.TryParse("1d8+9 perforanti", out var e);
            Assert.AreEqual("1d8+9 → [6] + 9 = 15 perforanti", e.Roll(_ => 6).Text);
        }

        [Test]
        public void Roll_NullDie_Throws()
        {
            DiceExpression.TryParse("1d6", out var e);
            Assert.Throws<ArgumentNullException>(() => e.Roll(null));
        }

        [TestCase(0)]
        [TestCase(7)]
        public void Roll_DieOutOfRange_Throws(int value)
        {
            DiceExpression.TryParse("1d6", out var e);
            Assert.Throws<InvalidOperationException>(() => e.Roll(_ => value));
        }
    }
}
