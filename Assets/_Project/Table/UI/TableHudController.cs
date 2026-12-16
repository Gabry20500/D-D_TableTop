using Tavolo.Core.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tavolo.Table
{
    // Pannello provvisorio al posto del tablet; da rimuovere col piano dei dispositivi.
    [RequireComponent(typeof(UIDocument))]
    public sealed class TableHudController : MonoBehaviour
    {
        const long ResultMs = 4000;
        static TableHudController _instance;

        UIDocument _doc;
        TableSession _session;
        Label _movement, _result;
        IVisualElementScheduledItem _hide;

        // screenPos: origine in basso a sinistra (Input System); ScreenToPanel vuole l'origine in alto.
        // true se il puntatore e' su un elemento del pannello (non sullo sfondo trasparente)
        public static bool IsPointerOver(Vector2 screenPos)
        {
            if (_instance == null || _instance._doc.rootVisualElement?.panel == null) return false;
            var panel = _instance._doc.rootVisualElement.panel;
            return panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPos.x, Screen.height - screenPos.y))) != null;
        }

        void OnEnable() { _instance = this; _doc = GetComponent<UIDocument>(); }
        void OnDisable() { if (_instance == this) _instance = null; Unbind(); }

        void Update()
        {
            if (_session == null && TableBootstrap.Session != null) Bind(TableBootstrap.Session);
        }

        void Bind(TableSession session)
        {
            _session = session;
            var root = _doc.rootVisualElement;
            _movement = root.Q<Label>("movementLabel");
            _result = root.Q<Label>("resultLabel");
            var id = TableBootstrap.EscharrId;
            root.Q<Button>("moveButton").clicked += () => _session.BeginMove(id);
            root.Q<Button>("cancelButton").clicked += () => _session.Cancel();
            root.Q<Button>("endTurnButton").clicked += () => _session.ResetMovement(id);
            var actions = root.Q("actions");
            actions.Clear(); // re-Bind dopo OnDisable: niente pulsanti doppi
            foreach (var c in session.Combatants)
            {
                if (c.Id != id || c.Stats.Azioni == null) continue;
                foreach (var a in c.Stats.Azioni)
                {
                    var actionId = a.Id;
                    var b = new Button(() => _session.BeginAction(id, actionId)) { text = a.Nome };
                    b.AddToClassList("hud-button");
                    actions.Add(b);
                }
            }
            _session.Changed += Refresh;
            TableInput.Confirmed += OnConfirmed;
            Refresh();
        }

        void Unbind()
        {
            if (_session == null) return;
            _session.Changed -= Refresh;
            TableInput.Confirmed -= OnConfirmed;
            _session = null;
        }

        void Refresh()
        {
            foreach (var c in _session.Combatants)
                if (c.Id == TableBootstrap.EscharrId) _movement.text = $"Movimento: {c.MovementLeftCells} caselle";
        }

        void OnConfirmed(SessionEvent ev)
        {
            if (!(ev is ActionUsed used)) return;
            string name = used.ActionId;
            foreach (var c in _session.Combatants)
                if (c.Id == used.Id && c.Stats.Azioni != null)
                    foreach (var a in c.Stats.Azioni) if (a.Id == used.ActionId) name = a.Nome;
            var text = name;
            if (used.ToHit.HasValue) text += ": per colpire " + used.ToHit.Value.Text;
            if (used.Damage.HasValue) text += " — danni " + used.Damage.Value.Text;
            _result.text = text;
            _result.style.display = DisplayStyle.Flex; // ok: stato runtime, non stile
            _hide?.Pause();
            _hide = _result.schedule.Execute(() => _result.style.display = DisplayStyle.None);
            _hide.ExecuteLater(ResultMs);
        }
    }
}
