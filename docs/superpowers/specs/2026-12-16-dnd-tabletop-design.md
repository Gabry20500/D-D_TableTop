# D&D TableTop — Design

Data: 2026-12-16 · Stato: da approvare

## 1. Intento

Un tavolo digitale per giocare a D&D 5ª edizione **in presenza** con gli amici. Un PC collegato a uno schermo condiviso fa da "tavolo": mostra la mappa a griglia, le pedine, le caselle raggiungibili e i tiri. Ogni giocatore gestisce il proprio personaggio da un tablet Android o da un PC Windows; anche il Master ha il suo dispositivo. L'ispirazione per l'interazione sono i giochi tattici a griglia: sul dispositivo scegli *cosa* fare, sul tavolo si illuminano le caselle valide e scegli *dove*.

Perché: rendere le sessioni più scorrevoli e coinvolgenti della carta, con ognuno che ha in mano la propria scheda, e poter costruire avventure con mappe collegate tra loro.

Il Master resta l'arbitro: l'app non applica le regole di D&D, ma mostra, misura, tira i dadi e tiene lo stato.

## 2. Obiettivi, non obiettivi, anti-obiettivi

**Obiettivi (prima versione):** giocare una piccola avventura (alcune stanze collegate, nemici, un boss, porte e forzieri) con le schede vere dei giocatori, e alla fine esportare le schede aggiornate.

**Non obiettivi (per ora):** regole automatiche (colpito/mancato, CA contro tiro, effetti degli incantesimi, condizioni automatiche); gruppo diviso su più mappe; mappe isometriche o con altezze; gioco via Internet; tiri nascosti del Master; suoni ed effetti elaborati; iPad/iOS.

**Anti-obiettivi (fallimento anche se "funziona"):**
- L'app decide al posto del Master o gli impedisce di correggere qualcosa.
- Un tablet che va in standby o perde il Wi-Fi rovina la partita.
- L'export rovina o perde dati della scheda Zeroll (campi che l'app non conosce, immagini, storia).
- Un crash fa perdere la sessione in corso.

## 3. Vincoli

- Unity 6 (progetto 2D URP già impostato), una sola app con build Windows e Android.
- Rete locale di casa (Wi-Fi), stessa stanza; 3–7 dispositivi.
- Schede nel formato JSON `zeroll-personaggio` v1 (app Zeroll dell'utente, non ancora accessibile come codice). Un file d'esempio pesa 2,6 MB, quasi tutto immagini base64 negli oggetti.
- Il Master può correggere qualsiasi valore in qualsiasi momento.
- Testo dell'interfaccia in italiano.

## 4. Approcci considerati

**Rete**
- A. Netcode for GameObjects (pacchetto ufficiale Unity), tavolo come host. Connessioni e ricollegamento già pronti, ma pensato anche per giochi in tempo reale.
- **B. Protocollo LAN su misura — scelto dall'utente.** Più leggero e trasparente; connessione, controllo messaggi e ricollegamento vanno scritti e testati da noi. Le linee guida Unity sconsigliano la rete fatta a mano senza un motivo: qui il motivo è la scelta esplicita dell'utente per un gioco a turni su LAN. Il rischio si contiene con le regole di §8.
- C. Tablet come pagina web servita dal tavolo. Scartato: l'utente vuole un'app Android/Windows e sarebbero due programmi.

**Chi calcola i valori di gioco** (CA, bonus per colpire, danni, gittate, velocità — la scheda Zeroll salva solo le scelte, non i valori calcolati)
- **A. Zeroll li aggiunge all'export (orientamento attuale, da confermare con il gruppo).** Regole in un solo posto.
- B. Unity ricalcola tutto da un catalogo 5e proprio. Scartato per ora: è un progetto a sé.
- C. Il Master li inserisce a mano. Resta come ripiego sempre disponibile.

La decisione è **aperta**, ma non blocca: Unity legge sempre una **sezione calcolata** in un formato definito da noi (§7.2). Chi la produce è indifferente al tavolo.

**Stile della mappa**
- A. Dall'alto a tessere. B. **Dall'alto con immagine disegnata + griglia — scelto.** C. Isometrica con altezze (scartata: raddoppia editor e regole).

## 5. Ruoli e dispositivi

All'avvio l'app chiede il ruolo:

- **Tavolo** (PC + schermo condiviso; touch o mouse): server e unica autorità sullo stato. Mostra mappa, griglia, pedine, caselle illuminate, ordine di iniziativa, risultati dei tiri, zone nascoste coperte.
- **Giocatore** (tablet Android o PC Windows): carica la propria scheda, sceglie azioni, conferma i passaggi, esporta a fine sessione.
- **Master** (tablet Android o PC Windows): vista completa della mappa (anche zone nascoste), mostri e PNG, iniziativa, rivelare zone, risolvere interazioni, correggere qualsiasi valore, forzare o bloccare i cambi mappa, salvare/caricare la partita.
- **Editor mappe** (solo PC Windows, modalità separata, non in rete).

Ogni giocatore controlla solo i personaggi assegnati al suo dispositivo (di solito uno; il Master può assegnarne altri, ad esempio quello di un amico assente). Il Master controlla tutto. C'è un solo Master per partita, e usa sempre un dispositivo suo, mai il PC del tavolo (lo schermo condiviso non deve mostrare informazioni segrete).

## 6. Flussi di gioco

**6.1 Preparazione e connessione**
1. Il Master (o chi gestisce il tavolo) avvia il Tavolo e sceglie una campagna (cartella) e, se esiste, un salvataggio da riprendere.
2. Giocatori e Master avviano l'app: il tavolo viene trovato da solo sulla rete; ripiego: indirizzo inserito a mano.
3. Il giocatore carica la propria scheda JSON dal dispositivo; il tavolo la riceve, crea la pedina (ritratto = `avatar` della scheda) e la piazza su un punto di partenza.

**6.2 Turno di un personaggio**
1. Sul dispositivo: **Muovi**, **Attacca/Azione** (lista dalla sezione calcolata), **Interagisci**, **Fine turno**.
2. Sul tavolo si illuminano le caselle valide: blu per il movimento (velocità residua, muri e ostacoli bloccano, terreno difficile costa doppio, le pedine nemiche bloccano), rosse per la gittata dell'azione (muri bloccano la linea di vista).
3. Si sceglie la casella/il bersaglio sul tavolo (touch o mouse) **oppure** dal dispositivo (mia scelta: entrambi, così chi è lontano dallo schermo può giocare).
4. Movimento: la pedina si sposta. Azione: l'app tira i dadi indicati e mostra il risultato grande sul tavolo; chi preferisce i dadi veri inserisce il risultato a mano. Il Master giudica e applica danni/effetti dal suo dispositivo (o il giocatore aggiorna i propri PF; il Master può correggere).
5. Risorse (slot, usi, munizioni, PF) si aggiornano sulla scheda.

**6.3 Iniziativa**
Il Master avvia il combattimento; ognuno tira (o inserisce) l'iniziativa; i mostri tirano dal tablet del Master. Il tavolo mostra la fila dei turni e il turno attivo. Fuori combattimento ci si muove liberamente (il movimento non ha limite di velocità, ma muri e ostacoli valgono). Il Master può riordinare, aggiungere o togliere combattenti.

**6.4 Interazioni**
Un personaggio vicino (casella adiacente) a porta, forziere o leva sceglie **Interagisci** e la seleziona. Il Master riceve la richiesta e: apre/attiva, chiede una prova (il giocatore tira la caratteristica/abilità indicata), oppure rifiuta. Gli oggetti di un forziere li assegna il Master a un personaggio e entrano nel suo inventario. Porte chiuse bloccano movimento e visuale; porte chiuse a chiave si aprono solo per decisione del Master.

**6.5 Zone nascoste**
Le stanze segnate nell'editor come nascoste sono coperte sul tavolo, e i mostri e gli oggetti al loro interno non si vedono (né sul tavolo né sui dispositivi dei giocatori: il tavolo non li invia proprio). Il Master le rivela (tutte insieme o una alla volta) dal suo dispositivo, e può anche nascondere o mostrare un singolo mostro. Nessuna visione automatica dei personaggi.

**6.6 Cambio mappa**
1. Quando più della metà dei personaggi giocanti è sulle caselle di uno stesso passaggio, i dispositivi dei giocatori mostrano «Andare a <mappa>?».
2. Quando la maggioranza dei personaggi conferma, il tavolo carica la mappa collegata; tutti i personaggi compaiono attorno al punto d'arrivo (anche chi non era sul passaggio).
3. Il Master può bloccare un passaggio o forzare il cambio mappa in qualsiasi momento.
4. Ogni mappa ricorda il proprio stato (zone rivelate, porte, forzieri, mostri): tornandoci la si ritrova com'era.

**6.7 Fine sessione**
- Il Master salva la partita (si può riprendere la volta dopo esattamente da lì). Il tavolo salva anche da solo dopo ogni azione accettata (lo stato è piccolo), quindi un crash fa perdere al massimo l'ultima azione.
- Ogni giocatore esporta la propria scheda aggiornata in JSON `zeroll-personaggio` da reimportare in Zeroll. L'export crea un file nuovo (`<nome> <data>.json`), non sovrascrive l'originale. Su Android caricamento ed export usano il selettore di file del sistema (il giocatore sceglie dove, ad esempio Download); su Windows la normale finestra di apertura/salvataggio.

## 7. Dati

**7.1 Scheda Zeroll (lettura ed export)**
- L'app conserva l'intero documento JSON così com'è e modifica **solo** i campi che gestisce; tutto il resto (immagini, storia, campi sconosciuti, ordine dove possibile) esce invariato.
- Campi modificati in gioco: `dati.pfAttuali`, `dati.pfTemporanei`, `dati.slotUsati`, `dati.slotPattoUsati`, `dati.risorseUsate`, `dati.dadiVitaUsati`, `dati.tsMorteSuccessi`, `dati.tsMorteFallimenti`, `dati.morto`, `dati.condizioni`, `dati.ispirazione`, `dati.inventario` (quantità, nuovi oggetti, rimozioni), `dati.monete`.
- Le immagini pesanti degli oggetti (`personalizzato`) non viaggiano in rete durante il gioco: il tavolo riceve la scheda una volta, i messaggi di gioco portano solo i campi cambiati.

**7.2 Sezione calcolata** (formato nostro, v1)
Può stare come chiave in cima alla scheda (`"tavolo": {...}`, se Zeroll la aggiunge all'export) **oppure** in un file a parte accanto alla scheda (`<nome>.tavolo.json`). Se manca, il personaggio si gioca lo stesso: il Master inserisce i valori a mano.
```json
{
  "versione": 1,
  "ca": 16, "velocitaM": 9, "pfMassimi": 62, "iniziativa": 5,
  "tiriSalvezza": { "FOR": 1, "DES": 8, "COS": 2, "INT": 0, "SAG": 2, "CAR": -1 },
  "abilita": { "furtivita": 8, "percezione": 5 },
  "azioni": [
    { "id": "arco-lungo", "nome": "Arco lungo +2", "tipo": "attacco",
      "tiroPerColpire": 10, "danni": "1d8+7 perforanti",
      "gittataM": 45, "gittataLungaM": 180, "portataM": null,
      "area": null, "costo": { "munizioni": "Frecce" }, "descrizione": "..." },
    { "id": "passo-velato", "nome": "Passo velato", "tipo": "incantesimo",
      "livello": 2, "tiroPerColpire": null, "cd": 15, "danni": null,
      "gittataM": 9, "area": null, "costo": { "slot": 2 }, "descrizione": "..." }
  ],
  "risorse": [ { "id": "slot-1", "nome": "Slot 1° livello", "max": 4 } ]
}
```
Le gittate e le velocità in metri si convertono in caselle arrotondando per difetto (1 casella = 1,5 m; 9 m = 6 caselle).

**Editor della sezione calcolata (nella prima versione, mia scelta):** finché Zeroll non la esporta, questa sezione non esiste per nessun personaggio, e senza di essa il menu Azioni è vuoto. Perciò l'app include un modulo per crearla e modificarla (CA, velocità, PF massimi, iniziativa, elenco azioni e risorse), usabile dal giocatore sul proprio personaggio e dal Master su tutti. Il risultato si salva come `<nome>.tavolo.json` accanto alla scheda. Se in seguito la scheda arriva con la chiave `tavolo`, quella ha la precedenza.

**7.3 Mostri e PNG**
Stesso formato della sezione calcolata + `nome`, `pedina` (immagine), `pf`. Il Master li crea con un modulo veloce sul suo dispositivo o come JSON nella cartella `bestiario/` della campagna; un mostro creato si riusa (ogni copia piazzata ha i propri PF). Boss = mostro normale.

**7.4 Campagna** (una cartella, copiabile)
```
<Campagna>/
  campagna.json        nome, mappa iniziale, elenco mappe
  mappe/<id>/mappa.json + immagine.png
  bestiario/*.json
  salvataggi/*.json
```
`mappa.json`: immagine; griglia (dimensione casella in pixel, offset, colonne/righe); caselle speciali (muro, ostacolo, terreno difficile); zone nascoste (insiemi di caselle con nome); passaggi (caselle → mappa di destinazione + punto d'arrivo); oggetti (tipo porta/forziere/leva, casella, nome, descrizione, stato iniziale, chiuso a chiave, contenuto); punti di partenza dei personaggi; mostri piazzati (riferimento al bestiario + casella).

**7.5 Salvataggio partita**
Lo stato completo del tavolo in un file: mappa attiva, stato di ogni mappa visitata, pedine e posizioni, mostri e PF, iniziativa, stato delle schede dei giocatori. Scrittura sicura (file temporaneo poi sostituzione) per non corrompere il salvataggio in caso di crash.

## 8. Rete (approccio B)

Regole decise:
- Il tavolo è l'unica autorità. I dispositivi mandano **richieste** («muovi X in (c,r)», «usa azione Y su Z», «interagisci con O», «conferma passaggio»); il tavolo controlla tutto (che il personaggio sia di quel dispositivo, che sia il suo turno, che la casella sia raggiungibile) e diffonde il risultato. Il Master ha permessi completi.
- Ogni messaggio ha tipo, versione del protocollo e numero progressivo. Messaggi malformati o sconosciuti vengono scartati e registrati, mai un crash.
- Ogni dispositivo ha un identificativo persistente: se si ricollega (standby, Wi-Fi) riprende il proprio ruolo e personaggio e riceve lo **stato completo**, poi solo aggiornamenti.
- La rete gira fuori dal thread principale; le modifiche allo stato avvengono sul thread principale tramite una coda.
- Dimensione dei messaggi e delle code limitata.

Mie scelte tecniche (correggibili): TCP per i messaggi (affidabile e ordinato, adatto ai turni) con messaggi JSON preceduti dalla lunghezza; UDP broadcast per far trovare il tavolo; heartbeat per accorgersi dei dispositivi scollegati; il tavolo mostra chi è connesso. Nessuna password: si assume la rete di casa fidata. Il tavolo mostra sempre a schermo il proprio indirizzo e un codice di 4 cifre: il codice serve solo a evitare collegamenti per errore (ad esempio a un altro tavolo in prova), l'indirizzo è il ripiego quando router o firewall bloccano la ricerca automatica. Al primo avvio su Windows il tavolo va autorizzato nel firewall per le reti private.

Immagini (mappe, ritratti, pedine dei mostri) si inviano una volta sola e i dispositivi le tengono in cache per impronta (hash): lo "stato completo" al ricollegamento contiene solo riferimenti, non le immagini. Limiti di riferimento: immagini di mappa fino a 4096×4096 px; tablet Android 10 o superiore, fascia media.

## 9. Editor mappe (prima versione, essenziale)

Su PC: crea campagna/mappa; importa immagine; allinea la griglia (dimensione casella e offset, con anteprima sovrapposta); pennello per muri, ostacoli, terreno difficile, zone nascoste; posiziona passaggi scegliendo la mappa di destinazione e il punto d'arrivo; posiziona porte, forzieri (con contenuto), leve; punti di partenza; mostri dal bestiario; vista dei collegamenti tra mappe. Salva nella struttura di §7.4.

## 10. Scelte di costruzione

- Logica di gioco (griglia, percorsi, gittate, stato, regole di turno, mapping JSON) in C# puro senza dipendenze Unity, testata in EditMode. Unity per presentazione, input, rete.
- Interfaccia: UI Toolkit (mia scelta) per tablet, Master, HUD del tavolo ed editor.
- Diagonali: regola base 5e, un passo in diagonale costa come uno dritto (1 casella = 1,5 m), non la variante 1,5/3/1,5 m (mia scelta).
- Linea di vista per le gittate: dal centro della casella al centro della casella, bloccata da muri e porte chiuse (mia scelta).
- JSON: libreria Newtonsoft (pacchetto Unity ufficiale) per poter conservare i campi sconosciuti della scheda.

## 11. Ordine di costruzione proposto

1. Modello dati e lettura/export della scheda Zeroll (round-trip senza perdite) + sezione calcolata di Escharr scritta a mano come esempio di riferimento (il modulo per crearla arriva con i passi 4–5).
2. Tavolo da solo: mappa con griglia, pedine, movimento e gittate illuminate (input mouse/touch), senza rete.
3. Rete: connessione, ricerca del tavolo, ricollegamento, stato completo.
4. Dispositivo Giocatore: scheda, azioni, movimento e attacco via tavolo, dadi.
5. Dispositivo Master: mostri, iniziativa, correzioni, zone nascoste, interazioni.
6. Editor mappe essenziale e campagna con passaggi; cambio mappa a maggioranza.
7. Salvataggio/ripresa partita, export finale, build Android e Windows, prova con l'avventura vera.

## 12. Decisioni aperte

- Chi produce la sezione calcolata (Zeroll export v2 o altro): in attesa del gruppo e dell'accesso al repository di Zeroll.
- Dettaglio delle schede mostro oltre al formato base.

## 13. Lasciato a chi costruisce

Struttura delle cartelle e degli assembly, nomi dei messaggi, grafica di pedine ed evidenziazioni, layout di dettaglio delle schermate, algoritmo di percorso, formato interno del salvataggio (purché rispetti §7.5).
