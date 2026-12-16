using Tavolo.Core.Session;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Tavolo.Table
{
    public sealed class TableInput : MonoBehaviour
    {
        public static event System.Action<SessionEvent> Confirmed;

        Camera _cam;
        TableSession _session;
        Tavolo.Core.Maps.GridSpec _grid;

        public void Bind(TableSession session, Tavolo.Core.Maps.GridSpec grid, Camera cam)
        {
            _session = session; _grid = grid; _cam = cam;
        }

        void Update()
        {
            var ptr = Pointer.current;
            if (_session == null || ptr == null || !ptr.press.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (TableHudController.IsPointerOver(ptr.position.ReadValue())) return;
            var world = (Vector2)_cam.ScreenToWorldPoint(ptr.position.ReadValue());
            if (GridMath.TryWorldToCell(_grid, world, out var cell))
            {
                var ev = _session.ConfirmCell(cell);
                if (ev != null) Confirmed?.Invoke(ev);
            }
        }
    }
}
