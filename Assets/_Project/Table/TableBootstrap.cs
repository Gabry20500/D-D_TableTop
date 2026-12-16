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
            var mapPath = Path.Combine(mapDir, "mappa.json");
            var sheetPath = Path.Combine(root, sheetFile);
            var sidecarPath = Path.Combine(root, sidecarFile);

            var map = Parse(mapPath, () => MapLoader.Parse(File.ReadAllText(Read(mapPath))));
            var sheet = Parse(sheetPath, () => ZerollSheet.Parse(File.ReadAllText(Read(sheetPath))));
            var stats = Parse(sidecarPath, () => TableStatsLoader.Load(sheet, File.Exists(sidecarPath) ? File.ReadAllText(Read(sidecarPath)) : null))
                ?? throw new InvalidOperationException("Sezione calcolata mancante per " + sheet.Nome);
            if (map.StartPoints.Count == 0) throw new InvalidOperationException("La mappa non ha punti di partenza: " + mapPath);
            var imagePath = Path.Combine(mapDir, map.Image);
            var image = new Texture2D(2, 2);
            if (!image.LoadImage(File.ReadAllBytes(Read(imagePath))))
                throw new InvalidOperationException("Immagine della mappa non leggibile: " + imagePath);

            var rng = new System.Random();
            var session = new TableSession(map, sides => rng.Next(1, sides + 1));
            var start = map.StartPoints[0];
            session.Add(EscharrId, sheet.Nome, start, stats);

            _map = map;
            GetComponentInChildren<MapView>().Show(map.Grid, image);
            GetComponentInChildren<GridOverlay>().Build(map.Grid);
            GetComponentInChildren<HighlightLayer>().Bind(session);
            _token = GetComponentInChildren<TokenView>();
            _token.Show(sheet.Nome, sheet.AvatarDataUrl);
            _token.transform.position = GridMath.CellCenter(map.Grid, start);
            var cam = Camera.main;
            FrameCamera(cam);
            GetComponent<TableInput>().Bind(session, map.Grid, cam);

            Session = session; // per ultimo: nessuno vede una sessione a meta'
            Session.Changed += MoveToken;
        }

        static string Read(string path) =>
            File.Exists(path) ? path : throw new InvalidOperationException("File non trovato: " + path);

        static T Parse<T>(string path, Func<T> load)
        {
            try { return load(); }
            catch (Exception e) when (e is MapFormatException || e is SheetFormatException)
            { throw new InvalidOperationException(e.Message + " (" + path + ")", e); }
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
