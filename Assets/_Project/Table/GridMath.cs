using Tavolo.Core.Grid;
using Tavolo.Core.Maps;
using UnityEngine;

namespace Tavolo.Table
{
    /// <summary>Mondo: origine = angolo in alto a sinistra della casella (0,0), 1 unita' per casella, le righe scendono (-y).</summary>
    public static class GridMath
    {
        public static Vector3 CellCenter(GridSpec g, GridPos p) => new Vector3(p.C + 0.5f, -(p.R + 0.5f), 0f);

        public static bool TryWorldToCell(GridSpec g, Vector2 world, out GridPos p)
        {
            p = new GridPos(Mathf.FloorToInt(world.x), Mathf.FloorToInt(-world.y));
            return g.Contains(p);
        }
    }
}
