using System;

namespace Tavolo.Core.Grid
{
    public static class Units
    {
        public const float MetersPerCell = 1.5f;

        // epsilon guards float error (e.g. 45f / 1.5 landing just under 30)
        public static int MetersToCells(float meters) => (int)Math.Floor(meters / 1.5 + 1e-6);
    }
}
