using System;
using System.IO;
using Tavolo.Core.Dice;
using Tavolo.Core.Maps;
using Tavolo.Core.Session;
using Tavolo.Core.Sheets;
using UnityEngine;

namespace Tavolo.Table
{
    public sealed class TableBootstrap : MonoBehaviour
    {
        public const string EscharrId = "escharr";

        public static TableSession Session { get; private set; }

        [SerializeField] private string mapFolder = "Campagne/Prova/mappe/ingresso";
        [SerializeField] private string sheetFile = "Esempi/Escharr_Nefarius.json";
        [SerializeField] private string sidecarFile = "Esempi/Escharr_Nefarius.tavolo.json";

        MapView _mapView;
        TokenView _token;
        HighlightLayer _highlights;
        MapData _map;

        void Start()
        {
            var root = Application.streamingAssetsPath;
            var mapDir = Path.Combine(root, mapFolder);
            _map = MapLoader.Parse(File.ReadAllText(Path.Combine(mapDir, "mappa.json")));
            var sheet = ZerollSheet.Parse(File.ReadAllText(Path.Combine(root, sheetFile)));
            var stats = TableStatsLoader.Load(sheet, File.ReadAllText(Path.Combine(root, sidecarFile)))
                ?? throw new InvalidOperationException("Sezione calcolata mancante per " + sheet.Nome);

            var rng = new System.Random();
            Session = new TableSession(_map, sides => rng.Next(1, sides + 1));
            if (_map.StartPoints.Count == 0) throw new InvalidOperationException("La mappa non ha punti di partenza.");
            var start = _map.StartPoints[0];
            Session.Add(EscharrId, sheet.Nome, start, stats);

            var image = new Texture2D(2, 2);
            if (!image.LoadImage(File.ReadAllBytes(Path.Combine(mapDir, _map.Image))))
                throw new InvalidOperationException("Immagine della mappa non leggibile: " + _map.Image);

            GetComponentInChildren<MapView>().Show(_map.Grid, image);
            GetComponentInChildren<GridOverlay>().Build(_map.Grid);
            GetComponentInChildren<HighlightLayer>().Bind(Session);
            _token = GetComponentInChildren<TokenView>();
            _token.Show(sheet.Nome, sheet.AvatarDataUrl);
            _token.transform.position = GridMath.CellCenter(_map.Grid, start);
            Session.Changed += MoveToken;

            var cam = Camera.main;
            FrameCamera(cam);
            GetComponent<TableInput>().Bind(Session, _map.Grid, cam);
        }

        void OnDestroy()
        {
            if (Session != null) Session.Changed -= MoveToken;
            Session = null;
        }

        void MoveToken()
        {
            foreach (var c in Session.Combatants)
                if (c.Id == EscharrId) _token.transform.position = GridMath.CellCenter(_map.Grid, c.Pos);
        }

        void FrameCamera(Camera cam)
        {
            var g = _map.Grid;
            cam.orthographic = true;
            cam.transform.position = new Vector3(g.Cols / 2f, -g.Rows / 2f, -10f);
            cam.orthographicSize = Mathf.Max(g.Rows / 2f, g.Cols / 2f / cam.aspect) + 0.5f;
        }
    }
}
