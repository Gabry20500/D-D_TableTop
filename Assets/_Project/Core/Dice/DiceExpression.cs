using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Tavolo.Core.Dice
{
    public readonly struct DiceRoll
    {
        public int[] Dice { get; }
        public int Modifier { get; }
        public int Total { get; }
        public string Text { get; }

        public DiceRoll(int[] dice, int modifier, int total, string text)
        {
            Dice = dice; Modifier = modifier; Total = total; Text = text;
        }
    }

    public sealed class DiceExpression
    {
        private static readonly Regex Pattern =
            new Regex(@"^\s*(\d+)d(\d+)\s*([+-]\s*\d+)?(?:\s+([^\d+\-\s].*)|\s*)$", RegexOptions.CultureInvariant | RegexOptions.Singleline);

        public int Count { get; }
        public int Sides { get; }
        public int Modifier { get; }
        public string Suffix { get; }

        private DiceExpression(int count, int sides, int modifier, string suffix)
        {
            Count = count; Sides = sides; Modifier = modifier; Suffix = suffix;
        }

        public static bool TryParse(string text, out DiceExpression expr)
        {
            expr = null;
            if (text == null) return false;
            var m = Pattern.Match(text);
            if (!m.Success) return false;
            if (!int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int count) || count < 1 || count > 100) return false;
            if (!int.TryParse(m.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int sides) || sides < 2 || sides > 100) return false;
            int mod = 0;
            if (m.Groups[3].Success)
            {
                var s = m.Groups[3].Value.Replace(" ", "").Replace("\t", "");
                if (!int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out mod) || mod < -1000 || mod > 1000) return false;
            }
            expr = new DiceExpression(count, sides, mod, m.Groups[4].Value.Trim());
            return true;
        }

        public DiceRoll Roll(Func<int, int> rollDie)
        {
            if (rollDie == null) throw new ArgumentNullException(nameof(rollDie));
            var dice = new int[Count];
            int total = Modifier;
            for (int i = 0; i < Count; i++)
            {
                int v = rollDie(Sides);
                if (v < 1 || v > Sides)
                    throw new InvalidOperationException($"Il dado a {Sides} facce ha restituito {v}.");
                dice[i] = v;
                total += v;
            }
            var head = $"{Count}d{Sides}" + (Modifier > 0 ? $"+{Modifier}" : Modifier < 0 ? $"-{-Modifier}" : "");
            var mod = Modifier > 0 ? $" + {Modifier}" : Modifier < 0 ? $" - {-Modifier}" : "";
            var text = $"{head} → [{string.Join(", ", dice)}]{mod} = {total}" + (Suffix.Length > 0 ? " " + Suffix : "");
            return new DiceRoll(dice, Modifier, total, text);
        }
    }
}
