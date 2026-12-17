# D&D TableTop

Tavolo digitale per D&D 5e in presenza: un PC "tavolo" fa da server e mostra la griglia su uno schermo condiviso; giocatori e Master usano tablet Android o PC Windows. Il Master giudica, l'app non applica le regole: mostra, calcola distanze/gittate, tira dadi, tiene lo stato.

## Decisioni prese (non riaprirle senza l'utente)
- Unity 2D (URP), una sola app con tre ruoli scelti all'avvio: Tavolo, Giocatore, Master. Build: Windows e Android.
- Rete: protocollo LAN scritto su misura (scelta dell'utente al posto di Netcode for GameObjects). Il tavolo è l'unica autorità; i client mandano richieste, il tavolo valida e diffonde lo stato. Snapshot completo al ricollegamento.
- Schede personaggio: formato JSON `zeroll-personaggio` (export dell'app Zeroll dell'utente). L'export finale deve conservare ogni campo non gestito. I valori calcolati (CA, attacchi, gittate, velocità) arrivano in una sezione separata, ancora da definire; chi la produce (Zeroll o altro) è una decisione aperta.
- Mappe: immagine disegnata + griglia allineata (1 casella = 1,5 m) + caselle speciali (muri, ostacoli, terreno difficile), passaggi tra mappe, zone nascoste, oggetti interattivi (porte, forzieri, leve). Una campagna = cartella di mappe collegate.
- Cambio mappa: quando la maggioranza dei PG è su un passaggio e conferma; il Master può bloccare o forzare. Una sola mappa attiva.
- Testo per l'utente in italiano.

Design completo: `docs/superpowers/specs/` (quando presente).

## Come lavorare
- Logica di gioco in C# puro senza `UnityEngine`, testata in EditMode. Unity solo per presentazione, input e rete.
- Pilota l'Editor con la Unity CLI (`unity command ... --project-path <questo checkout>`), mai un Editor aperto su un altro checkout. Mai `console clear`.
- Prima di un'API Unity non verificata: agente `unity-docs`.
- Sub-agent del progetto in `.claude/agents/`: `unity-implementer` (logica), `net-protocol` (rete), `unity-ui` (schermate), `unity-verifier` (test e Play mode), `unity-reviewer` (revisione prima del commit), `unity-docs` (documentazione).
- Un test che può bloccarsi (cicli su input enormi) gira con `[Timeout]`, mai nell'Editor condiviso senza.

## Git e feature
- Branch: `main` = versioni stabili (solo da `develop`, a rilascio). `develop` = integrazione. Ogni lavoro nasce da `develop` su un branch suo: `feature/<area>-<cosa>` (es. `feature/net-discovery`), `fix/<cosa>`, `chore/<cosa>`.
- Una feature = un branch = una Pull Request verso `develop`. Piccola e completa: compila, test verdi, console pulita. Niente lavoro di due feature nello stesso branch.
- Claude committa a nome dell'utente; **non fa mai push** né apre PR: l'utente pusha da Fork e apre la PR. A fine feature Claude scrive titolo e descrizione della PR (template in `.github/pull_request_template.md`).
- Prima del merge: `unity-reviewer` sul diff `develop..HEAD`; i problemi importanti si correggono nel branch.
- Commit piccoli, uno per passo logico, messaggio **in inglese**, imperativo e chiaro: `Add line of sight and range cells`, `Fix wrong total for 1d8+1d6`. Corpo opzionale per il perché. Ultima riga: il `Co-Authored-By` di Claude.
- Committa per percorso (`git add <file>`), mai `git add -A`: le modifiche che Unity fa da sola a `ProjectSettings/*` non entrano in una feature salvo che la feature le richieda.
- Binari (png, audio, modelli, font) passano da Git LFS; fine riga e Smart Merge di Unity sono in `.gitattributes`. Ogni nuovo clone esegue una volta:
  `git lfs install` e `git config merge.unityyamlmerge.driver "\"<Unity>/Editor/Data/Tools/UnityYAMLMerge.exe\" merge -h -p --force %O %B %A %A"`.
