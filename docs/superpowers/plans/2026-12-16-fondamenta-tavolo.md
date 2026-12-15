# Fondamenta e tavolo senza rete — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Leggere ed esportare senza perdite la scheda Zeroll, caricare una mappa con griglia, e far funzionare il tavolo da solo: pedina di Escharr, caselle di movimento (blu) e di gittata (rosse) illuminate, selezione con mouse/touch, tiro dei dadi. Nessuna rete.

**Architecture:** Tutta la logica (scheda, sezione calcolata, mappa, percorsi, linea di vista, dadi, stato del turno) vive nell'assembly `Tavolo.Core` in C# puro senza `UnityEngine`, testato in EditMode. L'assembly `Tavolo.Table` contiene solo presentazione e input Unity e chiama `TableSession`. Questo è il piano 1 di più piani (passi 1–2 di §11 del design); rete, dispositivi, editor e salvataggi arrivano nei piani successivi.

**Tech Stack:** Unity 6000.6 (2D URP), C#, NUnit (com.unity.test-framework 1.8.0), Newtonsoft JSON (`com.unity.nuget.newtonsoft-json` 3.2.2), Input System 1.20, Tilemap, UI Toolkit.

**Spec:** `docs/superpowers/specs/2026-12-16-dnd-tabletop-design.md`

## Global Constraints

- 1 casella = 1,5 m; metri → caselle arrotondando per difetto (9 m = 6 caselle).
- Diagonale: un passo in diagonale costa come uno dritto (regola base 5e).
- Terreno difficile: entrare nella casella costa 2.
- Muri bloccano movimento e visuale; ostacoli bloccano solo il movimento.
- Linea di vista: dal centro della casella al centro della casella.
- L'export della scheda conserva ogni campo non gestito (round-trip senza perdite).
- La sezione `tavolo` dentro la scheda ha la precedenza sul file `<nome>.tavolo.json`.
- Testo visibile all'utente in italiano.
- `Tavolo.Core` non referenzia `UnityEngine` (`noEngineReferences: true`).
- Agenti: Task 1–8 → `unity-implementer`; Task 9 → `unity-implementer`; Task 10 → `unity-ui`; dopo ogni task `unity-verifier`, prima di ogni commit `unity-reviewer`. Ogni comando `unity` usa il path assoluto di questo checkout e `--caller plugin --skill <agente>`.
- Comando test (path = root di questo checkout): `unity test "<path>" --mode EditMode --filter "<Namespace.Classe>"`. Nessun Editor deve avere aperto questo checkout mentre gira `unity test`.

## Review Focus

1. Una scheda con date ISO (`esportatoIl`), decimali (`peso: 29.5`) e lettere accentate deve riuscire identica byte per byte nel contenuto: Newtonsoft per default converte le date e può cambiare i decimali. → Task 2, `RoundTrip_PreservesDatesDecimalsAndAccents`.
2. Una scheda senza alcuni campi (`dati.slotUsati` assente, niente `avatar`) deve caricarsi con valori di default, non andare in crash. → Task 2, `MissingFields_ReturnDefaults`.
3. Una mappa con caselle fuori dalla griglia o con un `tipo` sconosciuto deve dare un errore chiaro che nomina la casella, non essere ignorata in silenzio. → Task 4, `Load_RejectsOutOfBoundsAndUnknownKinds`.
4. Una pedina non deve passare in diagonale tra due muri che si toccano d'angolo. → Task 5, `Reachable_NoDiagonalSqueezeBetweenWalls`.
5. Un clic fuori dalla griglia o fuori dalle caselle illuminate non cambia nulla. → Task 8, `ConfirmCell_OutsideHighlight_IsIgnored`.

---

### Task 1: Struttura del progetto e coordinate di griglia

**Files:**
- Modify: `Packages/manifest.json` (aggiungi `"com.unity.nuget.newtonsoft-json": "3.2.2"`)
- Create: `Assets/_Project/Core/Tavolo.Core.asmdef`
- Create: `Assets/_Project/Core/Grid/GridPos.cs`
- Create: `Assets/_Project/Core/Grid/Units.cs`
- Create: `Assets/_Project/Tests/EditMode/Tavolo.Core.Tests.asmdef`
- Test: `Assets/_Project/Tests/EditMode/Grid/GridPosTests.cs`

**Interfaces:**
- Produces: `namespace Tavolo.Core.Grid`; `public readonly struct GridPos : IEquatable<GridPos> { public readonly int C, R; GridPos(int c, int r); static int Chebyshev(GridPos a, GridPos b); IEnumerable<GridPos> Neighbors8(); }`; `public static class Units { public const float MetersPerCell = 1.5f; public static int MetersToCells(float meters); }`

- [ ] **Step 1: Asmdef.** `Tavolo.Core.asmdef`: `name: "Tavolo.Core"`, `rootNamespace: "Tavolo.Core"`, `noEngineReferences: true`, `overrideReferences: true`, `precompiledReferences: ["Newtonsoft.Json.dll"]`. `Tavolo.Core.Tests.asmdef`: references `Tavolo.Core`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`; `includePlatforms: ["Editor"]`; `overrideReferences: true`, `precompiledReferences: ["nunit.framework.dll", "Newtonsoft.Json.dll"]`; `defineConstraints: ["UNITY_INCLUDE_TESTS"]`.
- [ ] **Step 2: Write the failing tests** in `GridPosTests`:
  - `Chebyshev_DiagonalCountsAsOne`: `Chebyshev((0,0),(3,2)) == 3`.
  - `MetersToCells_FloorsToWholeCells`: `9 → 6`, `1.5 → 1`, `10 → 6`, `0 → 0`, `44.99 → 29`, `45 → 30`.
  - `Neighbors8_ReturnsEightDistinctCells`.
- [ ] **Step 3: Run** `unity test "<path>" --mode EditMode --filter "Tavolo.Core.Tests.Grid"` → FAIL (tipi mancanti).
- [ ] **Step 4: Implement** `GridPos`, `Units.MetersToCells` = `(int)Math.Floor(meters / 1.5 + 1e-6)`.
- [ ] **Step 5: Run** stesso comando → PASS; `unity command console status` senza errori.
- [ ] **Step 6: Commit** `git add -- Packages/manifest.json Packages/packages-lock.json Assets/_Project` → `git commit -m "Aggiunge assembly Core, test e coordinate di griglia"`.

### Task 2: Scheda Zeroll con round-trip senza perdite

**Files:**
- Create: `Assets/_Project/Core/Sheets/ZerollSheet.cs`
- Test: `Assets/_Project/Tests/EditMode/Sheets/ZerollSheetTests.cs` (fixture come `const string` nel test)

**Interfaces:**
- Produces: `namespace Tavolo.Core.Sheets`; `public sealed class ZerollSheet { static ZerollSheet Parse(string json); string ToJson(); string Nome { get; } int Livello { get; } string AvatarDataUrl { get; } /* null se assente */ int PfAttuali { get; set; } int PfTemporanei { get; set; } int[] SlotUsati { get; set; } /* 9 elementi, zeri se assente */ JObject Root { get; } }`; `public sealed class SheetFormatException : Exception`.

- [ ] **Step 1: Write the failing tests:**
  - `Parse_ReadsBasicFields`: fixture con `"formato":"zeroll-personaggio"`, `nome`, `livello: 8`, `dati.pfAttuali: 22` → valori letti.
  - `Parse_RejectsOtherFormat`: `"formato":"altro"` → `SheetFormatException` con messaggio che contiene `zeroll-personaggio`.
  - `RoundTrip_UnchangedIsDeepEqual`: `JToken.DeepEquals(JToken.Parse(fixture), JToken.Parse(sheet.ToJson()))`.
  - `RoundTrip_PreservesDatesDecimalsAndAccents`: fixture con `"esportatoIl":"2026-12-15T22:28:32.432Z"`, `"peso":29.5`, `"nome":"Pergamena di Invisibilità"`, un campo sconosciuto `"xyz":{"a":[1,{"b":null}]}` → nel testo di `ToJson()` compaiono esattamente `"2026-12-15T22:28:32.432Z"`, `29.5`, `Invisibilità`, e `xyz` è DeepEqual.
  - `Setters_ChangeOnlyTheirField`: `PfAttuali = 10; SlotUsati = [3,2,0,0,0,0,0,0,0]` → `ToJson()` ha quei valori e il resto è DeepEqual all'originale.
  - `MissingFields_ReturnDefaults`: fixture senza `avatar` e senza `dati.slotUsati` → `AvatarDataUrl == null`, `SlotUsati` = 9 zeri; impostare `SlotUsati` crea il campo.
  - `ToJson_IsIndentedWithTwoSpaces`: l'output inizia con `"{\n  \"formato\""` (newline `\n`).
- [ ] **Step 2: Run** `--filter "Tavolo.Core.Tests.Sheets"` → FAIL.
- [ ] **Step 3: Implement.** Parse con `JsonSerializerSettings`/`JsonTextReader` impostati a `DateParseHandling.None` e `FloatParseHandling.Decimal`; tieni il `JObject` e leggi/scrivi i campi per path (`dati.pfAttuali`, …). `ToJson()` con `Formatting.Indented`, indentazione 2, newline `\n`.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `git commit -m "Aggiunge lettura ed export della scheda Zeroll"`.

### Task 3: Sezione calcolata (`tavolo`) e scheda d'esempio di Escharr

**Files:**
- Create: `Assets/_Project/Core/Sheets/TableStats.cs`
- Create: `Assets/_Project/Core/Sheets/TableStatsLoader.cs`
- Create: `Assets/StreamingAssets/Esempi/Escharr_Nefarius.tavolo.json`
- Test: `Assets/_Project/Tests/EditMode/Sheets/TableStatsTests.cs`

**Interfaces:**
- Consumes: `ZerollSheet` (Task 2).
- Produces: `public sealed class TableStats { int Versione; int Ca; float VelocitaM; int PfMassimi; int Iniziativa; Dictionary<string,int> TiriSalvezza; Dictionary<string,int> Abilita; List<ActionDef> Azioni; List<ResourceDef> Risorse; }`; `public sealed class ActionDef { string Id; string Nome; string Tipo; int? Livello; int? TiroPerColpire; int? Cd; string Danni; float? GittataM; float? GittataLungaM; float? PortataM; JToken Area; JObject Costo; string Descrizione; int RangeCells { get; } /* MetersToCells(GittataM ?? PortataM ?? 1.5) */ }`; `public sealed class ResourceDef { string Id; string Nome; int Max; }`; `public static class TableStatsLoader { static TableStats Load(ZerollSheet sheet, string sidecarJsonOrNull); /* null se nessuna fonte */ }`. Chiavi JSON = nomi in camelCase italiano del design §7.2 (`ca`, `velocitaM`, `tiroPerColpire`, …).

- [ ] **Step 1: Write the failing tests:**
  - `Load_FromSidecar`: sidecar con `ca: 15`, un'azione `arco-lungo` con `gittataM: 45` → `Ca == 15`, `Azioni[0].RangeCells == 30`.
  - `Load_SheetKeyWinsOverSidecar`: scheda con `"tavolo":{"versione":1,"ca":18,...}` e sidecar con `ca: 15` → `Ca == 18`.
  - `Load_NoSource_ReturnsNull`.
  - `Load_MeleeUsesReach`: azione con `portataM: 1.5`, senza gittata → `RangeCells == 1`.
  - `Load_RejectsUnknownVersion`: `versione: 2` → `SheetFormatException`.
- [ ] **Step 2: Run** `--filter "Tavolo.Core.Tests.Sheets.TableStatsTests"` → FAIL.
- [ ] **Step 3: Implement** con `JObject.ToObject<TableStats>()` e `CamelCasePropertyNamesContractResolver`.
- [ ] **Step 4: Scrivi l'esempio** `Escharr_Nefarius.tavolo.json` (valori d'esempio, ranger 8 DES 20, stile Arciere, Bracciali dell'arciere): `ca: 15`, `velocitaM: 9`, `pfMassimi: 68`, `iniziativa: 5`; azioni `arco-lungo` ("Arco lungo +2", `tiroPerColpire: 12`, `danni: "1d8+9 perforanti"`, `gittataM: 45`, `gittataLungaM: 180`, `costo: {"munizioni":"Frecce"}`) e `spada-corta` ("Spada corta", `tiroPerColpire: 8`, `danni: "1d6+5 perforanti"`, `portataM: 1.5`); risorse `slot-1` max 4, `slot-2` max 3. Aggiungi il test `EscharrSample_Loads` che legge il file da `Application.streamingAssetsPath` e verifica 2 azioni.
- [ ] **Step 5: Run** → PASS.
- [ ] **Step 6: Commit** `git commit -m "Aggiunge la sezione calcolata e l'esempio di Escharr"`.

### Task 4: Modello e caricamento della mappa

**Files:**
- Create: `Assets/_Project/Core/Maps/MapData.cs`
- Create: `Assets/_Project/Core/Maps/MapLoader.cs`
- Test: `Assets/_Project/Tests/EditMode/Maps/MapLoaderTests.cs`

**Interfaces:**
- Consumes: `GridPos`.
- Produces: `namespace Tavolo.Core.Maps`; `public enum CellKind { Floor, Wall, Obstacle, DifficultTerrain }`; `public sealed class GridSpec { float CellSizePx; float OffsetXPx; float OffsetYPx; int Cols; int Rows; bool Contains(GridPos p); }`; `public sealed class MapData { string Id; string Name; string Image; GridSpec Grid; IReadOnlyList<GridPos> StartPoints; CellKind KindAt(GridPos p); /* Floor di default */ bool BlocksMovement(GridPos p); /* Wall o Obstacle o fuori griglia */ bool BlocksSight(GridPos p); /* Wall */ int EnterCost(GridPos p); /* 2 se DifficultTerrain, altrimenti 1 */ }`; `public static class MapLoader { static MapData Parse(string json); }`; `public sealed class MapFormatException : Exception`.
- Formato `mappa.json` v1 (questo piano; passaggi, zone nascoste e oggetti arrivano nei piani successivi e vanno ignorati se presenti):
  ```json
  {"versione":1,"id":"ingresso","nome":"Ingresso","immagine":"immagine.png",
   "griglia":{"casellaPx":64,"offsetXPx":0,"offsetYPx":0,"colonne":16,"righe":12},
   "caselle":[{"c":0,"r":0,"tipo":"muro"},{"c":5,"r":3,"tipo":"ostacolo"},{"c":6,"r":3,"tipo":"difficile"}],
   "partenze":[{"c":2,"r":5}]}
  ```
  Riga 0 = in alto nell'immagine.

- [ ] **Step 1: Write the failing tests:** `Parse_ReadsGridAndCells` (valori dell'esempio sopra, `KindAt((5,3)) == Obstacle`, `EnterCost((6,3)) == 2`, `BlocksSight((5,3)) == false`); `Parse_IgnoresUnknownTopLevelKeys` (`"passaggi":[...]` presente → nessun errore); `Load_RejectsOutOfBoundsAndUnknownKinds` (`{"c":16,"r":0,...}` → `MapFormatException` che contiene `"16,0"`; `"tipo":"lava"` → eccezione che contiene `lava`); `BlocksMovement_OutsideGridIsTrue`.
- [ ] **Step 2: Run** `--filter "Tavolo.Core.Tests.Maps"` → FAIL.
- [ ] **Step 3: Implement.** Mappa `tipo`: `muro→Wall`, `ostacolo→Obstacle`, `difficile→DifficultTerrain`.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `git commit -m "Aggiunge modello e caricamento della mappa"`.

### Task 5: Caselle raggiungibili

**Files:**
- Create: `Assets/_Project/Core/Grid/Pathfinding.cs`
- Test: `Assets/_Project/Tests/EditMode/Grid/PathfindingTests.cs`

**Interfaces:**
- Consumes: `MapData`, `GridPos`.
- Produces: `public static class Pathfinding { static Dictionary<GridPos,int> Reachable(MapData map, GridPos start, int budgetCells, ISet<GridPos> occupied); }` — costo minimo per ogni casella raggiungibile con costo ≤ budget, esclusa la partenza, escluse le caselle in `occupied` (non attraversabili né finali).

- [ ] **Step 1: Write the failing tests** (mappe costruite con `MapLoader.Parse` da stringhe):
  - `Reachable_OpenFloor_IsSquareOfRadiusBudget`: griglia 11×11 vuota, partenza (5,5), budget 2 → 24 caselle, tutte con Chebyshev ≤ 2.
  - `Reachable_WallsAndObstaclesBlock`: muro a (6,5) e ostacolo a (4,5), budget 1 → né (6,5) né (4,5) presenti.
  - `Reachable_DifficultTerrainCostsTwo`: (6,5) difficile, budget 1 → assente; budget 2 → presente con costo 2.
  - `Reachable_NoDiagonalSqueezeBetweenWalls`: muri a (6,5) e (5,4), budget 1 → (6,4) assente.
  - `Reachable_OccupiedCellsBlockPath`: corridoio largo 1 con pedina in mezzo → le caselle oltre la pedina sono assenti.
- [ ] **Step 2: Run** `--filter "Tavolo.Core.Tests.Grid.PathfindingTests"` → FAIL.
- [ ] **Step 3: Implement** Dijkstra su 8 vicini; costo del passo = `EnterCost(destinazione)`; passo diagonale vietato se una delle due caselle ortogonali adiacenti è `Wall`.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `git commit -m "Aggiunge il calcolo delle caselle raggiungibili"`.

### Task 6: Linea di vista e gittata

**Files:**
- Create: `Assets/_Project/Core/Grid/LineOfSight.cs`
- Test: `Assets/_Project/Tests/EditMode/Grid/LineOfSightTests.cs`

**Interfaces:**
- Consumes: `MapData`, `GridPos`.
- Produces: `public static class LineOfSight { static bool HasLine(MapData map, GridPos from, GridPos to); static List<GridPos> CellsInRange(MapData map, GridPos from, int rangeCells); /* Chebyshev ≤ range, dentro la griglia, con linea di vista, esclusa from */ }`

- [ ] **Step 1: Write the failing tests:** `HasLine_OpenFloor_True`; `HasLine_WallBetween_False` ((0,0)→(4,0) con muro a (2,0)); `HasLine_ObstacleDoesNotBlock`; `HasLine_ToAWallCellItself_True` (le caselle di partenza e arrivo non bloccano); `HasLine_ThroughCornerOfTwoWalls_False` ((0,0)→(2,2) con muri a (1,0) e (0,1): la linea passa esattamente per l'angolo tra i due muri → bloccata); `HasLine_GrazingSingleWallCorner_True` ((0,0)→(2,2) con solo muro (1,0)); `CellsInRange_Melee_IsEightNeighbors` (range 1, campo aperto → 8).
- [ ] **Step 2: Run** `--filter "Tavolo.Core.Tests.Grid.LineOfSightTests"` → FAIL.
- [ ] **Step 3: Implement** attraversamento a celle (Amanatides–Woo) dal centro di `from` al centro di `to`; ogni cella attraversata, escluse le due estreme, con `BlocksSight` blocca; quando la linea passa esattamente per un angolo, blocca solo se entrambe le celle che condividono quell'angolo lungo la direzione bloccano la vista.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `git commit -m "Aggiunge linea di vista e caselle in gittata"`.

### Task 7: Dadi

**Files:**
- Create: `Assets/_Project/Core/Dice/DiceExpression.cs`
- Test: `Assets/_Project/Tests/EditMode/Dice/DiceExpressionTests.cs`

**Interfaces:**
- Produces: `namespace Tavolo.Core.Dice`; `public sealed class DiceExpression { static bool TryParse(string text, out DiceExpression expr); int Count; int Sides; int Modifier; string Suffix; /* es. "perforanti" */ DiceRoll Roll(Func<int,int> rollDie); }`; `public readonly struct DiceRoll { int[] Dice; int Modifier; int Total; string Text; /* es. "1d8+9 → [6] + 9 = 15 perforanti" */ }`. `rollDie(sides)` restituisce 1..sides (in produzione `new System.Random()`; nei test un dado fisso).

- [ ] **Step 1: Write the failing tests:** `Parse_DamageWithSuffix` (`"1d8+9 perforanti"` → 1, 8, 9, `"perforanti"`); `Parse_NegativeModifierAndNoModifier` (`"2d6-1"`, `"1d20"`); `Parse_RejectsGarbage` (`"abc"`, `"0d6"`, `"1d0"`, `""`, `null` → false); `Roll_UsesInjectedDie` (dado che restituisce sempre 6, `"2d6+3"` → `Total == 15`, `Text == "2d6+3 → [6, 6] + 3 = 15"`).
- [ ] **Step 2: Run** `--filter "Tavolo.Core.Tests.Dice"` → FAIL.
- [ ] **Step 3: Implement** con una regex `^\s*(\d+)d(\d+)\s*([+-]\s*\d+)?\s*(.*)$`; `Count` 1–100, `Sides` 2–100.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `git commit -m "Aggiunge espressioni e tiri di dadi"`.

### Task 8: Stato del turno al tavolo (`TableSession`)

**Files:**
- Create: `Assets/_Project/Core/Session/TableSession.cs`
- Create: `Assets/_Project/Core/Session/Combatant.cs`
- Test: `Assets/_Project/Tests/EditMode/Session/TableSessionTests.cs`

**Interfaces:**
- Consumes: `MapData`, `TableStats`, `ActionDef`, `Pathfinding`, `LineOfSight`, `DiceExpression`, `Units`.
- Produces: `namespace Tavolo.Core.Session`; `public sealed class Combatant { string Id; string Name; GridPos Pos; TableStats Stats; int MovementLeftCells; }`; `public enum HighlightKind { None, Move, Target }`; `public sealed class TableSession { TableSession(MapData map, Func<int,int> rollDie); IReadOnlyList<Combatant> Combatants; Combatant Add(string id, string name, GridPos pos, TableStats stats); /* MovementLeftCells = MetersToCells(VelocitaM) */ HighlightKind Mode; IReadOnlyCollection<GridPos> Highlighted; void BeginMove(string combatantId); void BeginAction(string combatantId, string actionId); SessionEvent ConfirmCell(GridPos cell); void Cancel(); void ResetMovement(string combatantId); event Action Changed; }`; `public abstract class SessionEvent` con `Moved(string id, GridPos from, GridPos to, int cost)` e `ActionUsed(string id, string actionId, GridPos target, string targetIdOrNull, DiceRoll? toHit, DiceRoll? damage)`; `ConfirmCell` restituisce `null` se ignorato.

- [ ] **Step 1: Write the failing tests:**
  - `BeginMove_HighlightsReachableWithinSpeed`: velocità 9 m su campo aperto → `Highlighted` = caselle entro 6, `Mode == Move`.
  - `ConfirmCell_Move_UpdatesPositionAndBudget`: muove di 2 → `Pos` aggiornato, `MovementLeftCells == 4`, `Mode == None`, evento `Moved` con costo 2, `Changed` invocato una volta.
  - `BeginMove_OtherCombatantsBlock`.
  - `BeginAction_HighlightsCellsInRangeWithSight`: arco gittata 45 m con un muro davanti → le caselle dietro il muro assenti.
  - `ConfirmCell_Action_RollsToHitAndDamage`: dado fisso 10 → `toHit.Total == 10 + TiroPerColpire`, `damage` dalla stringa `Danni`, `targetIdOrNull` = id della pedina sulla casella.
  - `ConfirmCell_OutsideHighlight_IsIgnored`: ritorna `null`, nessun cambio di stato, `Changed` non invocato; stesso per casella fuori griglia.
  - `Cancel_ClearsHighlight`.
  - `BeginAction_UnknownAction_Throws` (`ArgumentException`).
- [ ] **Step 2: Run** `--filter "Tavolo.Core.Tests.Session"` → FAIL.
- [ ] **Step 3: Implement.** Azioni senza `TiroPerColpire` non tirano per colpire; `Danni` non parsabile → `damage == null`.
- [ ] **Step 4: Run** tutta la suite `--mode EditMode` → PASS.
- [ ] **Step 5: Commit** `git commit -m "Aggiunge lo stato del turno al tavolo"`.

### Task 9: Scena del tavolo (mappa, griglia, pedina, evidenziazioni, input)

**Files:**
- Create: `Assets/_Project/Table/Tavolo.Table.asmdef` (references `Tavolo.Core`, `Unity.InputSystem`; `overrideReferences: true`, `precompiledReferences: ["Newtonsoft.Json.dll"]`)
- Create: `Assets/_Project/Table/TableBootstrap.cs`, `MapView.cs`, `GridOverlay.cs`, `HighlightLayer.cs`, `TokenView.cs`, `TableInput.cs`, `GridMath.cs`
- Create: `Assets/_Project/Scenes/Tavolo.unity`
- Create: `Assets/StreamingAssets/Campagne/Prova/mappe/ingresso/mappa.json` + `immagine.png`
- Create: `Assets/StreamingAssets/Esempi/Escharr_Nefarius.json` (scheda d'esempio ridotta, vedi Step 1)

**Interfaces:**
- Consumes: `TableSession`, `MapLoader`, `ZerollSheet`, `TableStatsLoader`.
- Produces: `public static class GridMath { static Vector3 CellCenter(GridSpec g, GridPos p); static bool TryWorldToCell(GridSpec g, Vector2 world, out GridPos p); }` — 1 casella = 1 unità mondo, riga 0 in alto; `TableBootstrap.Session` (la `TableSession` attiva, usata dal Task 10).

- [ ] **Step 1: Dati d'esempio.** Genera `immagine.png` 1024×768 (16×12 caselle da 64 px: pavimento chiaro, muri scuri sul bordo, una colonna centrale, una zona di colore diverso per il terreno difficile) con `unity command script eval` (Texture2D + `EncodeToPNG`) e scrivi un `mappa.json` coerente. La scheda d'esempio = copia di `C:\Users\Gabriele\Downloads\Escharr_Nefarius.json` senza i campi `personalizzato` e `contenuto` degli oggetti (per il peso), con `avatar` mantenuto, prodotta con uno script (non scritta a mano).
- [ ] **Step 2: Test EditMode** `GridMathTests` (nell'assembly di test, aggiungi il riferimento a `Tavolo.Table`): `CellCenter((0,0))` = `(0.5, -0.5, 0)`; `TryWorldToCell` round-trip su (3,7); punto fuori griglia → false. Run → FAIL, implementa `GridMath`, run → PASS.
- [ ] **Step 3: Implement** i componenti: `MapView` (SpriteRenderer, pixelsPerUnit = `CellSizePx`, allineato con l'offset); `GridOverlay` (una sola Mesh di linee sottili, semitrasparente); `HighlightLayer` (Tilemap con un tile bianco tinto: blu `#3D7DD8` α 0.55 per Move, rosso `#D84040` α 0.6 per Target, ridisegnata su `Session.Changed`); `TokenView` (cerchio con il ritratto da `AvatarDataUrl` decodificato con `Texture2D.LoadImage`, segnaposto con l'iniziale se manca); `TableInput` (Input System `Pointer.current`: clic/tap → `TryWorldToCell` → `Session.ConfirmCell`; ignora i tocchi sopra l'interfaccia); `TableBootstrap` (carica mappa, scheda e sezione calcolata da `StreamingAssets` con `File.ReadAllText` — il tavolo gira solo su Windows —, crea la sessione con `new System.Random().Next(1, sides+1)`, piazza Escharr sulla prima partenza, inquadra la camera ortografica sull'intera mappa). Crea la scena `Tavolo.unity` con la CLI (`scene create`, `gameobject create`, `component add`) e salvala.
- [ ] **Step 4: Verifica** (`unity-verifier`): console senza errori; in Play mode con `script eval`: `BeginMove("escharr")` → `Highlighted.Count > 0` e la Tilemap ha lo stesso numero di tile; `ConfirmCell` su una casella evidenziata sposta la pedina.
- [ ] **Step 5: Commit** `git commit -m "Aggiunge la scena del tavolo con mappa, pedina e evidenziazioni"`.

### Task 10: Pannello provvisorio delle azioni e risultato dei tiri (sul tavolo)

Sostituisce il tablet finché non c'è la rete; verrà rimosso nel piano dei dispositivi.

**Files:**
- Create: `Assets/_Project/Table/UI/TableHud.uxml`, `TableHud.uss`, `TableHudController.cs`
- Modify: `Assets/_Project/Scenes/Tavolo.unity` (UIDocument + PanelSettings)

**Interfaces:**
- Consumes: `TableBootstrap.Session`, `SessionEvent`.

- [ ] **Step 1: Implement** (`unity-ui`): barra in basso con i pulsanti **Muovi**, uno per ogni azione di Escharr (testo = `Nome`), **Annulla**, **Fine turno** (`ResetMovement`); in alto a destra "Movimento: N caselle". Al `ActionUsed` mostra al centro, grande, per 4 secondi: `"<Nome azione>: per colpire <toHit.Text> — danni <damage.Text>"`. Pulsanti alti almeno 48 px, nessuna azione solo al passaggio del mouse.
- [ ] **Step 2: Verifica** (`unity-verifier`): Play mode, premi i pulsanti con `script eval` e controlla `Session.Mode`; uno screenshot del Game view con il movimento evidenziato per conferma visiva.
- [ ] **Step 3: Commit** `git commit -m "Aggiunge il pannello provvisorio delle azioni al tavolo"`.

### Chiusura

- [ ] Tutta la suite: `unity test "<path>" --mode EditMode` → PASS; console senza errori.
- [ ] `unity-reviewer` sull'intero branch dal commit del design (`30af633..HEAD`); correggi i problemi trovati.
