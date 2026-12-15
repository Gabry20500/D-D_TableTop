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
