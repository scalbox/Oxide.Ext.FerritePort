# Oxide.Ext.FerritePort

[English](README.md) | **Italiano**

Un'estensione Oxide che porta su **Ferrite**, il motore .NET 11 del server dedicato di Rust, i
plugin (`.cs`) e le estensioni (`Oxide.Ext.*.dll`) scritti per il Rust basato su Unity, mentre il
server li carica.

- Applica le correzioni di [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port), con
  gli stessi motori: quello che i suoi convertitori fanno sul tuo PC, questa estensione lo fa sul
  server.
- Niente da convertire a mano: copia sul server i plugin e le estensioni originali così come sono.
- Ogni file corretto viene scritto nel log e salvato, con un resoconto di cosa è cambiato.
- Segue ogni file anche dopo la correzione: se il correttore di Ferrite l'ha accettato, se Oxide
  l'ha caricato, gli errori che ha dato dopo.
- Le correzioni restano in una cache: un avvio senza novità non costa quasi nulla, e un
  aggiornamento di Ferrite fa ricorreggere tutto partendo dagli originali.
- Scarica da sola le DLL di Unity che servono alle correzioni delle estensioni, e le tiene
  aggiornate.
- Scrive nelle cartelle di Oxide, come fanno i plugin, e rimette a posto ciò che viene cancellato
  mentre il server gira.
- Si installa da sola in modo da essere caricata prima di ogni altra estensione, e funziona dal
  primo avvio: nessun riavvio necessario.

> **Stato:** Ferrite e i suoi framework di modding sono in pieno sviluppo, e così questo progetto.
> - **Oxide** per Ferrite: in sviluppo, la prima versione è in prova sui server.
> - **Carbon** per Ferrite: il prossimo passo.

## Indice

- [Cosa fa](#cosa-fa)
  - [Plugin](#plugin)
  - [Estensioni](#estensioni)
    - [Il compilatore e le copie caricate](#il-compilatore-e-le-copie-caricate)
  - [Ordine di caricamento](#ordine-di-caricamento)
    - [Cosa fa l'utente](#cosa-fa-lutente)
    - [I nomi, avvio per avvio](#i-nomi-avvio-per-avvio)
    - [Avvio per avvio](#avvio-per-avvio)
    - [Perché funziona così](#perché-funziona-così)
- [Requisiti](#requisiti)
- [Installazione](#installazione)
- [Rimozione](#rimozione)
  - [Togliere l'estensione](#togliere-lestensione)
  - [Togliere anche i suoi file](#togliere-anche-i-suoi-file)
  - [Dopo la rimozione](#dopo-la-rimozione)
- [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni)
  - [A cosa servono](#a-cosa-servono)
  - [Download automatico](#download-automatico)
  - [Aggiungerle a mano](#aggiungerle-a-mano)
  - [Senza le DLL di Unity](#senza-le-dll-di-unity)
- [Cosa scrive](#cosa-scrive)
  - [Le cartelle](#le-cartelle)
  - [Ogni file](#ogni-file)
  - [Quando qualcosa viene cancellato](#quando-qualcosa-viene-cancellato)
- [Configurazione](#configurazione)
- [Controllare il risultato](#controllare-il-risultato)
  - [Cosa segue](#cosa-segue)
  - [Lo stato](#lo-stato)
  - [Quando niente corregge un file](#quando-niente-corregge-un-file)
- [La cache delle correzioni](#la-cache-delle-correzioni)
  - [Gli originali non vengono mai toccati](#gli-originali-non-vengono-mai-toccati)
  - [Quando un file viene corretto](#quando-un-file-viene-corretto)
  - [Quando la cache vale](#quando-la-cache-vale)
  - [Cosa si vede nel log](#cosa-si-vede-nel-log)
- [Compilazione](#compilazione)
  - [Cosa serve agli script](#cosa-serve-agli-script)
  - [Pacchetti di sistema su Linux](#pacchetti-di-sistema-su-linux)
- [Aggiornare i motori](#aggiornare-i-motori)
- [Struttura del progetto](#struttura-del-progetto)
- [Carbon](#carbon)
- [Limiti](#limiti)
- [Release](#release)
- [Supporto e contributi](#supporto-e-contributi)
- [Codice di terzi](#codice-di-terzi)
- [Licenza](#licenza)
- [Crediti](#crediti)

## Cosa fa

Ferrite non ha `UnityEngine`. Riproduce l'API di Unity con gli stessi nomi di tipo nei namespace
`Ferrite.*`: `Ferrite.Vector3`, `Ferrite.GameObject`, `Ferrite.Networking.UnityWebRequest`, e
così via.

Quando Oxide carica un plugin su Ferrite:

- esegue il correttore ufficiale di Ferrite (ModFix) in **modalità ridotta**;
- in pratica, aggiunge solo `using Ferrite;` accanto a `using UnityEngine;`;
- un plugin che ha bisogno di più di questo non viene compilato sul server.

I casi più comuni:

- **Nomi Unity scritti per intero.** La modalità ridotta li lascia come sono, e su Ferrite non
  esistono:

  | Nel plugin | Su Ferrite |
  |---|---|
  | `UnityEngine.Time.time` | `Ferrite.Time.time` |
  | `using Object = UnityEngine.Object;` | `using Object = Ferrite.Object;` |

- **API con un'altra firma su Ferrite.** ModFix non le corregge in nessuna modalità:

  | Nel plugin | Su Ferrite |
  |---|---|
  | `UnityWebRequestTexture.GetTexture(url)` | `UnityWebRequestTexture.GetTexture(url, false)` |
  | `FindObjectsOfType(typeof(MyComponent))` | `FindObjectsOfType<MyComponent>()` |

- **ModFix rinuncia al file.** Su alcuni sorgenti si ferma con un errore interno e il log del
  server dice `ModFix couldn't check this file, which is compiled as it is`: a parte il
  `using Ferrite;` che aggiunge Oxide, il plugin viene compilato senza nessuna correzione.
- **Assembly Unity in `// Reference:`.** Oxide legge queste righe prima di qualsiasi correttore:
  con `// Reference: Unity.Mathematics`, che su Ferrite non esiste, il plugin viene scartato
  senza nemmeno essere compilato.

Le estensioni (`Oxide.Ext.*.dll`) hanno lo stesso problema, già compilato:

- ModFix corregge i casi semplici e rifiuta il resto, e un'estensione rifiutata non viene
  caricata;
- anche quando si carica, Oxide compila i plugin contro il file originale sul disco, quindi i
  plugin che la usano vedono ancora i suoi tipi Unity e non si compilano;
- Oxide non ha un ordine di caricamento, quindi un'estensione caricata prima di questa non riceve
  le correzioni.

Questa estensione chiude quel vuoto come **estensione di supporto**: non sostituisce né Ferrite
né Oxide, li affianca. Lascia che facciano il loro lavoro e interviene solo dove non arrivano, con
le correzioni di [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port), negli stessi
momenti e nello stesso ordine dei suoi convertitori. Un file che non ha bisogno di niente passa
così com'è.

### Plugin

Ogni volta che Oxide compila un plugin, il sorgente passa da questi passaggi:

1. **Oxide legge il file e le sue righe `// Reference:`.** Una riga che nomina un assembly di
   Unity che Ferrite non ha (`Unity.Mathematics`, `Unity.Burst`) viene sostituita qui con
   l'assembly di Ferrite che contiene gli stessi tipi (`Ferrite.Mathematics`, `Ferrite.Jobs`).
   Senza la sostituzione, Oxide scarterebbe il plugin a questo punto. Il file non viene toccato, e
   il log lo dice:
   ```
   [FerritePort] MyPlugin.cs: '// Reference: Unity.Mathematics' -> Ferrite.Mathematics (Unity.Mathematics.dll does not exist on Ferrite, Oxide would not compile the plugin)
   ```
2. **Oxide esegue ModFix** in modalità ridotta, che aggiunge `using Ferrite;` accanto a
   `using UnityEngine;`.
3. **La cache.** Se niente è cambiato dall'ultima volta, il risultato salvato passa direttamente al
   punto 6 (vedi [La cache delle correzioni](#la-cache-delle-correzioni)).
4. **Il correttore compila il plugin contro il server.** Usa le stesse DLL e le stesse regole di
   Oxide: assembly resi pubblici, stessi simboli (`OXIDE`, `RUST`, `FERRITE`). Lavora sugli errori
   del compilatore: per ogni errore che riconosce guarda il tipo vero di ogni simbolo e corregge la
   riga. Per esempio:
   - i nomi di Unity scritti per intero: `UnityEngine.Time.time` diventa `Ferrite.Time.time`;
   - le API con un'altra firma su Ferrite: `GetTexture(url)`, `FindObjectsOfType(typeof(T))`,
     `GetComponent("Name")`, `UnityWebRequest.Post` con un dizionario;
   - le patch Harmony che Harmony 3, la versione di Ferrite, rifiuta al caricamento anche se il
     compilatore non vede niente di sbagliato;
   - le ricerche per reflection che su Ferrite non trovano niente, perché il membro non è più
     pubblico;
   - i tipi di Unity che Ferrite non ha per niente (form multipart, `DownloadHandlerScript`,
     `NavMeshObstacle`, la parte di `System.Drawing` usata dai plugin). Vengono ricostruiti dentro
     il plugin, in fondo al file, in `FerriteShims<Plugin>`.

   Poi ricompila, finché trova qualcosa che sa correggere: una correzione può far emergere errori
   che prima erano nascosti.
5. **Il controllo delle righe.** Le righe originali devono restare ai loro numeri, così gli errori
   che Oxide segnala puntano ancora alla riga giusta. Ogni correzione resta sulla riga che
   corregge, e i tipi ricostruiti sono l'unico blocco aggiunto, dopo l'ultima riga
   dell'originale. Se una correzione spostasse una riga, vengono scartate tutte e il plugin viene
   compilato come l'ha lasciato ModFix.
6. **Oxide compila il risultato.** La copia corretta e il suo resoconto vanno in
   `fixed/plugins/`.

Gli errori che il correttore non sa risolvere restano nel resoconto, e Oxide li segnala alla
compilazione, come senza questa estensione.

### Estensioni

A ogni avvio del server, ogni estensione passa da questi passaggi:

1. **Oxide legge la DLL** dal disco, in memoria.
2. **La cache.** Se niente è cambiato dall'ultima volta, il risultato salvato passa direttamente al
   punto 4.
3. **Il convertitore riscrive la DLL** con Mono.Cecil, sempre in memoria:
   - porta al primo livello i tipi che un offuscatore ha annidato dentro `<Module>`: Mono li
     accetta, .NET 11 rifiuta tutto il file;
   - punta ogni riferimento a un tipo di Unity al tipo di Ferrite equivalente. I tipi di Unity
     senza gemello diventano `System.Object`, e le chiamate che li usano diventano chiamate vuote:
     il resto dell'estensione funziona, quelle funzioni no;
   - sposta i tipi della libreria .NET che su .NET 11 stanno in un altro assembly;
   - aggiunge `IgnoresAccessChecksTo` dove l'estensione usa membri non pubblici del gioco: era
     compilata contro un Assembly-CSharp reso pubblico, e .NET 11 fa rispettare le regole di
     accesso;
   - controlla che ogni riferimento rimasto si risolva su Ferrite, Oxide e .NET 11. Se qualcosa non
     si risolve, la DLL non viene cambiata e passa a ModFix così com'è.

   Per sapere cos'era ogni tipo di Unity servono le DLL di Unity (vedi
   [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni)).
4. **Oxide esegue ModFix** sul risultato, che lo accetta, lo corregge ancora o lo rifiuta. Il
   verdetto va nello [stato](#lo-stato). ModFix da solo rifiuta molte estensioni, e un'estensione
   rifiutata non viene caricata. Passando per prima, questa estensione gli consegna una DLL che può
   accettare.
5. **Il nome provvisorio, se serve.** Solo al primo avvio, per le estensioni da salvare (vedi
   [Ordine di caricamento](#ordine-di-caricamento)).
6. **Oxide carica l'estensione.** La copia passata a ModFix e il resoconto vanno in
   `fixed/extensions/`, quella caricata in `loaded/`.

#### Il compilatore e le copie caricate

Per compilare un plugin che usa un'estensione, il compilatore deve conoscere i tipi
dell'estensione, e per conoscerli legge il suo file. Oxide gli indica quello in
`oxide/extensions`, cioè l'originale, scritto per Unity.

Se l'estensione usa, per esempio, un tipo legato a `Image.Type` di `UnityEngine.UI`, il
compilatore cerca `UnityEngine.UI`. Su Ferrite non c'è, e il plugin non si compila:

```
The type 'Image.Type' is defined in an assembly that is not referenced. You must add a reference to assembly 'UnityEngine.UI'
```

Eppure in memoria gira l'estensione corretta, dove quel tipo punta già al suo gemello di Ferrite.
Server e compilatore guarderebbero due versioni diverse della stessa estensione. Per questo:

1. quando Oxide carica un'estensione, questa estensione ne salva la versione caricata davvero
   (dopo le correzioni e dopo ModFix) in `oxide/data/FerritePort/loaded/Oxide.Ext.MyExtension.dll`;
2. quando il compilatore chiede a Oxide dove trovare `Oxide.Ext.MyExtension.dll`, la risposta
   diventa quella copia, invece del file in `oxide/extensions`;
3. il compilatore legge i tipi di Ferrite, e il plugin compila.

Cosa resta com'è:

- il file originale in `oxide/extensions` non viene toccato;
- un'estensione che nessuno ha dovuto cambiare non ha copia in `loaded/`: il compilatore legge
  l'originale;
- se `loaded/` viene cancellata mentre il server gira, la copia viene riscritta alla compilazione
  successiva, perché l'estensione la tiene anche in memoria.

La copia serve anche al salvataggio del primo avvio: un'estensione caricata con il nome
provvisorio non ha nessun file con quel nome in `oxide/extensions`, e il compilatore la trova solo
in `loaded/`.

### Ordine di caricamento

Oxide non ha un ordine di caricamento per le estensioni. Carica le sue, poi quelle del gioco, poi
le altre: prima quelle nella sua cartella, quella di `Oxide.Core.dll` (`oxide/.oxide` su molti
hosting), poi quelle di `oxide/extensions`, nell'ordine in cui il file system le elenca. Quell'ordine
è alfabetico su Windows, non su Linux.

Per arrivare per prima, l'estensione si installa nella cartella di Oxide:

1. Metti `Oxide.Ext.FerritePort.dll` in `oxide/extensions`, come qualsiasi altra estensione.
2. A quell'avvio si copia nella cartella di Oxide e si toglie da `oxide/extensions`. Il log dice:
   ```
   [FerritePort] Installed oxide/.oxide/Oxide.Ext.FerritePort.dll and removed it from oxide/extensions: from the next start it loads before every other extension
   ```
3. Dall'avvio successivo viene caricata prima di ogni altra estensione.

A quel primo avvio alcune estensioni possono essere caricate prima di lei, senza le sue
correzioni. Non serve nessun riavvio:

- Quelle che non sono riuscite a caricarsi vengono caricate di nuovo subito, corrette. .NET non
  permette di riusare un nome che non è riuscito a caricarsi finché il server non si ferma, quindi
  solo per quell'avvio il loro assembly si chiama `FerritePort.Oxide.Ext.MyExtension`. Oxide le
  mostra con il loro nome solito, i plugin compilano su di esse, e il file sul disco non viene
  toccato. Dall'avvio successivo vengono caricate con il loro nome.
- Quelle che si sono caricate continuano a girare come le ha lasciate ModFix fino all'avvio
  successivo, quando vengono corrette come le altre. I plugin compilano su di esse lo stesso.

Gli aggiornamenti di Oxide estraggono i loro file sopra la sua cartella e lasciano stare gli
altri: l'estensione resta al suo posto.

Oxide avvisa a ogni avvio che un'estensione nella sua cartella andrebbe spostata in
`oxide/extensions`. Per questa il consiglio non vale, e l'estensione nasconde quella riga.

#### Cosa fa l'utente

| Situazione | Cosa fa l'utente | Risultato |
|---|---|---|
| Prima installazione | mette `Oxide.Ext.FerritePort.dll` in `oxide/extensions` e avvia | tutto funziona subito, senza riavvio |
| Avvii successivi | niente | FerritePort parte per primo |
| Aggiornamento di FerritePort | mette la nuova DLL in `oxide/extensions` | stesso giro del primo avvio: salvataggio, poi la copia nella cartella di Oxide viene sostituita |
| Un aggiornamento di Oxide cancella la sua cartella | rimette la DLL in `oxide/extensions` | stesso giro, senza riavvio |

Su Windows è lo stesso. Lì l'ordine è alfabetico, quindi al primo avvio
`Oxide.Ext.FerritePort.dll` viene dopo le estensioni che cominciano con una lettera precedente:
scattano il salvataggio e poi l'installazione nella cartella di Oxide.

#### I nomi, avvio per avvio

Per un'estensione salvata al primo avvio:

| | Primo avvio | Dal secondo avvio |
|---|---|---|
| File in `oxide/extensions` | `Oxide.Ext.MyExtension.dll`, mai toccato | `Oxide.Ext.MyExtension.dll`, mai toccato |
| Nome dell'assembly in memoria | `FerritePort.Oxide.Ext.MyExtension` | `Oxide.Ext.MyExtension` |
| Copia in `fixed/extensions/` | `Oxide.Ext.MyExtension.dll` | `Oxide.Ext.MyExtension.dll` |
| Copia in `loaded/` | `FerritePort.Oxide.Ext.MyExtension.dll` | `Oxide.Ext.MyExtension.dll` (quella vecchia viene cancellata) |
| Nome nei comandi e nei log di Oxide | `MyExtension` | `MyExtension` |

Il nome che Oxide mostra non cambia mai, perché lo dichiara l'estensione stessa e non dipende dal
nome dell'assembly. Il blocco di .NET su un nome vive solo nella memoria del processo, quindi
sparisce allo spegnimento. Al riavvio l'estensione si carica già corretta con il suo nome, e il
nome provvisorio non compare più da nessuna parte.

#### Avvio per avvio

| Avvio | Cosa succede |
|---|---|
| **Primo** (la DLL è in `oxide/extensions`) | Alcune estensioni si caricano prima di FerritePort, senza le sue correzioni. Quelle che falliscono vengono ricaricate subito, corrette, con il nome provvisorio `FerritePort.Oxide.Ext.MyExtension`. Quelle che si caricano girano con il solo ModFix. FerritePort si copia nella cartella di Oxide. I plugin vengono corretti tutti. |
| **Secondo** | FerritePort si carica per primo. Tutte le estensioni vengono corrette e si caricano con il loro nome. In `loaded/` i nomi provvisori spariscono. I plugin vengono corretti un'altra volta, perché le estensioni su cui compilano sono cambiate. |
| **Dal terzo** | Se niente è cambiato, estensioni e plugin arrivano dalla cache. |
| **Aggiornamento di FerritePort** (nuova DLL in `oxide/extensions`) | Come un primo avvio. Oxide usa la copia in `oxide/extensions`, che si carica tardi, quindi tornano il salvataggio con il nome provvisorio e le estensioni che girano con il solo ModFix. Tutto viene corretto di nuovo, perché la versione è cambiata. Al riavvio dopo, tutto torna come al secondo avvio. |
| **Estensione nuova aggiunta** | Si carica dopo FerritePort e viene corretta subito. I plugin vengono corretti di nuovo, perché dipendono dalle estensioni. |

#### Perché funziona così

- **Perché un nome provvisorio.** Un'estensione che usa tipi Unity, caricata senza correzioni,
  fallisce: su Ferrite quei tipi non esistono. .NET ricorda il fallimento per quel nome finché il
  server non si ferma. Ogni nuovo tentativo con lo stesso nome fallisce subito, anche con il file
  corretto. Con un altro nome .NET la tratta come un assembly nuovo, e il caricamento riesce.
- **Perché un prefisso.** Per un plugin che usa `Oxide.Ext.MyExtension`, il compilatore di Oxide
  cerca un'estensione caricata con quel nome. Un nome come `Oxide.Ext.MyExtension.FerritePort`
  sembrerebbe un'altra estensione, `MyExtension.FerritePort`, che non è caricata, e Oxide
  scarterebbe il plugin. `FerritePort.Oxide.Ext.MyExtension` non comincia con `Oxide.Ext.`: Oxide
  continua a vedere l'estensione con il suo nome di sempre, e i plugin compilano contro la copia in
  `loaded/`.
- **Perché solo per un avvio.** Al riavvio FerritePort si carica per primo: l'estensione arriva già
  corretta al primo tentativo, e non c'è nessun fallimento da aggirare.
- **Perché anche l'installazione, e non solo il salvataggio.** Il salvataggio è una rete di
  sicurezza: carica una seconda volta un'estensione che ha già fallito, con un nome diverso dal
  suo. Meglio non usarlo a ogni avvio. Installata nella cartella di Oxide, FerritePort parte per
  primo, e dal secondo avvio tutto si carica una volta sola, con i nomi normali.
- **Perché i plugin non perdono niente.** I plugin vengono compilati in memoria a ogni avvio. Al
  primo si collegano al nome provvisorio, dal secondo a quello normale. Configurazione e dati sono
  legati al nome del plugin, non a quello dell'estensione, quindi restano dove sono.
- **Perché le estensioni già caricate restano come sono fino al riavvio.** Oxide le ha caricate
  prima che FerritePort potesse intervenire. Un'estensione caricata non si può scaricare: Oxide lo
  permette solo a quelle che lo dichiarano. Il loro risultato viene però ricalcolato in `loaded/`,
  così i plugin compilano contro ciò che gira davvero.
- **Perché le copie vecchie in `loaded/` vengono cancellate.** Il compilatore usa solo quelle
  dell'avvio in corso, quindi le altre sarebbero solo ingombro. In più la cache dei plugin dipende
  da quella cartella: tenerla pulita evita correzioni inutili.

## Requisiti

- Un server dedicato di Rust su Ferrite (il branch `new-engine`), Windows o Linux.
- Oxide per Ferrite installato.
- Per le estensioni che usano tipi di Unity: le DLL di Unity, che l'estensione scarica da sola,
  vedi [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni).

Tutto il resto che l'estensione usa (Roslyn, Mono.Cecil, Harmony, ModFix) è già su un server
Ferrite.

## Installazione

1. Scarica `Oxide.Ext.FerritePort.dll` dall'
   [ultima release](https://github.com/scalbox/Oxide.Ext.FerritePort/releases/latest).
2. Copiala nella cartella `oxide/extensions` del server. Al primo avvio si sposta da sola nella
   cartella di Oxide, vedi [Ordine di caricamento](#ordine-di-caricamento).
3. Copia i plugin originali in `oxide/plugins` e le estensioni originali in `oxide/extensions`,
   così come sono.
4. Avvia il server, o riavvialo.

Quando l'estensione si carica, il log mostra:

```
[FerritePort] Version 1.0.0, engines of rust-ferrite-port v1.1.5
```

## Rimozione

**Prima ferma il server.** Mentre gira, l'estensione rimette a posto ogni 30 secondi le sue
cartelle cancellate (vedi [Quando qualcosa viene cancellato](#quando-qualcosa-viene-cancellato)).

### Togliere l'estensione

La DLL può essere in due posti, anche tutti e due insieme:

| Dove | Quando è lì |
|---|---|
| la cartella di Oxide, quella di `Oxide.Core.dll` (`oxide/.oxide` su molti host) | dopo il primo avvio: l'estensione si è spostata lì |
| `oxide/extensions` | se il server non è ancora partito dopo averla messa lì, o se l'installazione nella cartella di Oxide non è riuscita |

Cancella `Oxide.Ext.FerritePort.dll` da tutti e due. Il log dice dove si è installata, nella riga
`Installed ...` del primo avvio. Su Linux le cartelle che iniziano con un punto, come `.oxide`,
sono nascoste: con `ls -a` si vedono.

### Togliere anche i suoi file

L'estensione scrive solo in tre posti, tutti con il suo nome:

| Percorso | Contenuto |
|---|---|
| `oxide/config/FerritePort.json` | le opzioni |
| `oxide/logs/FerritePort/` | i log |
| `oxide/data/FerritePort/` | lo stato, le copie corrette, la cache, le DLL di Unity, DepotDownloader |

Non registra permessi né file di lingua in Oxide, e non tocca nient'altro. Se vuoi tenere le
copie corrette come riferimento, per esempio per portare un plugin a mano, copia prima
`oxide/data/FerritePort/fixed/` da un'altra parte.

Su Linux, dalla cartella del server:

```bash
# L'estensione, in tutti e due i posti
rm -f oxide/.oxide/Oxide.Ext.FerritePort.dll oxide/extensions/Oxide.Ext.FerritePort.dll
# I suoi file
rm -rf oxide/config/FerritePort.json oxide/logs/FerritePort oxide/data/FerritePort
```

Su Windows, in PowerShell:

```powershell
# L'estensione, in tutti e due i posti
Remove-Item D:\Servers\Ferrite\oxide\.oxide\Oxide.Ext.FerritePort.dll, D:\Servers\Ferrite\oxide\extensions\Oxide.Ext.FerritePort.dll -ErrorAction SilentlyContinue
# I suoi file
Remove-Item D:\Servers\Ferrite\oxide\config\FerritePort.json, D:\Servers\Ferrite\oxide\logs\FerritePort, D:\Servers\Ferrite\oxide\data\FerritePort -Recurse -ErrorAction SilentlyContinue
```

Se la cartella di Oxide sul tuo server non è `oxide/.oxide`, usa la sua.

### Dopo la rimozione

Gli originali in `oxide/plugins` e `oxide/extensions` non sono mai stati modificati, quindi non
c'è niente da ripristinare. Al prossimo avvio Oxide li carica come se l'estensione non ci fosse
mai stata. I plugin e le estensioni che avevano bisogno delle sue correzioni tornano a fallire come
prima: non si compilano, oppure ModFix li rifiuta.

Configurazione e dati dei plugin non dipendono da questa estensione e restano dove sono.

Per lasciare stare solo alcuni file, senza togliere l'estensione, basta metterli nelle liste da
ignorare della [configurazione](#configurazione).

## Le DLL di Unity per le estensioni

### A cosa servono

Per reindirizzare un'estensione, il motore deve sapere cos'era ogni tipo di Unity che usa: una
classe, una struct, un enum, con quali membri. Ferrite non ha le DLL di Unity, quindi l'estensione
se le procura, come fanno i convertitori di rust-ferrite-port.

Servono solo alle estensioni che usano tipi di Unity, quelle con riferimenti a `UnityEngine.*` o
`Unity.*`. I plugin non ne hanno mai bisogno, e nemmeno le estensioni che non usano tipi di Unity:
vengono corretti lo stesso.

### Download automatico

È attivo di default (`"DownloadUnityAssemblies": true`). L'estensione scarica:

- le DLL di `RustDedicated_Data/Managed` della versione Unity di Rust (il branch `public` del
  server dedicato su Steam), tramite [DepotDownloader](https://github.com/SteamRE/DepotDownloader),
  con accesso anonimo: solo quelle DLL, non il server intero;
- sopra di esse Oxide per Unity, da downloads.oxidemod.com: molte estensioni usano i suoi tipi.

Vanno in `oxide/data/FerritePort/unity`. DepotDownloader viene scaricato una volta sola, dalla sua
release su GitHub, in `oxide/data/FerritePort/tools`, e verificato con l'hash che GitHub
pubblica.

| Situazione | Cosa succede |
|---|---|
| Mancano, e un'estensione usa tipi di Unity | scaricate subito: l'avvio aspetta, solo questa volta, e il log dice perché |
| Mancano, e nessuna estensione le usa | scaricate in background, pronte per dopo |
| Presenti | quando tutte le estensioni sono caricate, un controllo in background scarica solo i file cambiati su Steam |
| Cancellate mentre il server gira | riscaricate in background |
| Download fallito (niente rete, Steam non disponibile) | un avviso; le estensioni che ne hanno bisogno passano a ModFix così come sono; nuovo tentativo al prossimo avvio |

Quando cambiano, la [cache delle correzioni](#la-cache-delle-correzioni) se ne accorge, e le
estensioni che le usano vengono corrette di nuovo al loro prossimo caricamento. Le DLL di Unity
non fanno parte della release: appartengono a Unity e Facepunch, e ogni server le scarica da Steam
per conto suo.

### Aggiungerle a mano

Quando il server non può scaricare da Steam (rete bloccata, un host che non lascia avviare
programmi), o per fornirle tu:

1. In `oxide/config/FerritePort.json`, metti `"DownloadUnityAssemblies": false`. Con il download
   attivo, il primo controllo scaricherebbe comunque quelle di Steam, che hanno la precedenza.
2. Copia tutte le DLL di `RustDedicated_Data/Managed` di un server Rust basato su Unity, con Oxide
   per Unity installato, in `oxide/data/FerritePort/unity`: direttamente nella cartella, senza
   sottocartelle.
3. Riavvia il server: le estensioni che usano tipi di Unity vengono corrette con queste DLL.

L'estensione le considera presenti quando trova `UnityEngine.CoreModule.dll`. I convertitori di
rust-ferrite-port scaricano le stesse DLL in `porting/sdk/unity-linux`: si possono copiare anche
da lì.

### Senza le DLL di Unity

Quando mancano e il download è spento, il log dice quali estensioni non si possono correggere:

```
[FerritePort] No Unity assemblies in data/FerritePort/unity, and their download is off in config/FerritePort.json: Oxide.Ext.MyExtension.dll cannot be fixed
```

Quelle estensioni passano a ModFix così come sono, come senza questa estensione. I plugin e le
altre estensioni vengono corretti lo stesso.

## Cosa scrive

### Le cartelle

Dopo il primo avvio, sul server:

```
oxide/
|-- .oxide/                                   la cartella di Oxide, quella di Oxide.Core.dll
|   `-- Oxide.Ext.FerritePort.dll             questa estensione, spostata qui al primo avvio
|-- extensions/                               le estensioni originali, mai modificate
|   |-- Oxide.Ext.MyExtension.dll
|   `-- Oxide.Ext.OtherExtension.dll
|-- plugins/                                  i plugin originali, mai modificati
|   `-- MyPlugin.cs
|-- config/
|   `-- FerritePort.json                      le opzioni
|-- logs/
|   `-- FerritePort/
|       `-- ferriteport_2026-12-13.txt        il log del giorno
`-- data/
    `-- FerritePort/
        |-- status.txt                        cosa è successo a ogni file
        |-- fixed/                            le copie corrette, con i resoconti
        |   |-- plugins/
        |   |   |-- MyPlugin.cs
        |   |   `-- MyPlugin.cs.txt
        |   `-- extensions/
        |       |-- Oxide.Ext.MyExtension.dll       come è stata passata a ModFix
        |       `-- Oxide.Ext.MyExtension.dll.txt
        |-- loaded/                           le estensioni come caricate, lette dal compilatore
        |   `-- Oxide.Ext.MyExtension.dll
        |-- unity/                            le DLL di Unity
        |   |-- RustDedicated_Data/Managed/   quelle scaricate da Steam
        |   `-- .DepotDownloader/             i manifest di Steam, per gli aggiornamenti
        |-- tools/
        |   `-- depotdownloader/              DepotDownloader
        |-- cache/                            interna: da cosa dipendeva ogni correzione
        |   |-- plugins/MyPlugin.cs.json
        |   `-- extensions/Oxide.Ext.MyExtension.dll.json
        `-- temp/                             interna: file di lavoro, svuotata a ogni avvio
```

La cartella di Oxide è `oxide/.oxide` su molti host; su altri ha un altro nome, ed è sempre quella
di `Oxide.Core.dll`.

Le due copie di un'estensione, in `fixed/` e in `loaded/`, non sono la stessa cosa:

- `fixed/extensions/Oxide.Ext.MyExtension.dll` è l'estensione dopo le correzioni di questa
  estensione, prima di ModFix: è quella che viene passata a ModFix;
- `loaded/Oxide.Ext.MyExtension.dll` è l'estensione dopo tutto: le correzioni, ModFix ed
  eventualmente il nome provvisorio. È esattamente quella che gira sul server, ed è quella su cui
  compilano i plugin.

Un'estensione che nessuno ha dovuto cambiare non ha copia in `loaded/`: il compilatore usa
l'originale.

Al primo avvio, `loaded/` è un po' diversa:

- le estensioni salvate subito (vedi [Ordine di caricamento](#ordine-di-caricamento)) hanno il
  nome provvisorio: `FerritePort.Oxide.Ext.MyExtension.dll`;
- le estensioni caricate prima di questa ci sono con il risultato del solo ModFix.

A ogni avvio, una volta caricate tutte le estensioni, le copie che quell'avvio non ha fatto
vengono cancellate. Dal secondo avvio il nome provvisorio sparisce e resta
`Oxide.Ext.MyExtension.dll`, con le correzioni complete. Sparisce anche la copia di un'estensione
che è stata tolta.

### Ogni file

Come un plugin, l'estensione scrive nelle tre cartelle di Oxide, ogni volta sotto il proprio nome:

| Percorso | Contenuto |
|---|---|
| `oxide/config/FerritePort.json` | Le opzioni, vedi [Configurazione](#configurazione) |
| `oxide/logs/FerritePort/ferriteport_AAAA-MM-GG.txt` | Il log del giorno: i messaggi di FerritePort, più gli avvisi, gli errori e le righe di caricamento di Oxide e ModFix |
| `oxide/data/FerritePort/status.txt` | Cosa è successo a ogni file, vedi [Lo stato](#lo-stato) |
| `oxide/data/FerritePort/fixed/plugins/MyPlugin.cs` | Il plugin come è stato compilato, dopo tutte le correzioni |
| `oxide/data/FerritePort/fixed/plugins/MyPlugin.cs.txt` | Ogni correzione con la sua riga, prima e dopo; gli errori rimasti |
| `oxide/data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll` | L'estensione come è stata passata a ModFix |
| `oxide/data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll.txt` | I tipi reindirizzati, neutralizzati, resi innocui; ciò che non è stato risolto |
| `oxide/data/FerritePort/loaded/Oxide.Ext.MyExtension.dll` | L'estensione come Oxide l'ha caricata, dopo ModFix: i plugin compilano su di essa |
| `oxide/data/FerritePort/unity/` | Le DLL di Unity, vedi [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni) |
| `oxide/data/FerritePort/tools/` | DepotDownloader, scaricato insieme alle DLL di Unity |
| `oxide/data/FerritePort/cache/` | Interna: da cosa dipendeva ogni correzione, vedi [La cache delle correzioni](#la-cache-delle-correzioni) |
| `oxide/data/FerritePort/temp/` | Interna: file di lavoro, svuotata a ogni avvio |

Gli admin trovano le opzioni accanto a quelle dei plugin, e il log accanto a quello di Oxide. Un
wipe che svuota `oxide/data` toglie solo ciò che l'estensione rifà da sola, mentre la
configurazione, con le sue liste da ignorare, resta.

Gli originali in `oxide/plugins` e `oxide/extensions` non vengono mai modificati. I file in
`fixed/` e `loaded/` non sono copie di sicurezza degli originali: sono le versioni corrette che il
server usa davvero. L'unico file che l'estensione sposta è il suo, nella cartella di Oxide, vedi
[Ordine di caricamento](#ordine-di-caricamento).

Nel log, un file corretto senza niente da controllare è una riga informativa; un file con
correzioni approssimate o errori rimasti è un avviso che rimanda al suo resoconto. Si tengono i
log degli ultimi 7 giorni; il numero è nella [configurazione](#configurazione).

### Quando qualcosa viene cancellato

Ogni 30 secondi l'estensione controlla i suoi file, e rimette a posto ciò che è stato cancellato a
mano mentre il server gira. Ogni riparazione è una riga nel log.

| Cancellato | Cosa succede |
|---|---|
| `config/FerritePort.json` | riscritto con le opzioni in uso; per tornare ai valori predefiniti, cancellalo a server fermo |
| `data/FerritePort`, `status.txt` | ricreati, e lo stato riscritto subito |
| il file di log del giorno | ricreato alla riga successiva, con una riga che dice che era stato cancellato: nessuna riga va persa |
| `unity/` | riscaricata in background, quando `DownloadUnityAssemblies` è attivo |
| `tools/` | DepotDownloader riscaricato in background, quando `DownloadUnityAssemblies` è attivo |
| `fixed/`, `cache/` | ricreate al prossimo caricamento di ogni file; i file già caricati continuano a funzionare |
| `loaded/` | riscritta quando il compilatore ne ha bisogno |
| `temp/` | ricreata quando serve |
| `Oxide.Ext.FerritePort.dll` nella cartella di Oxide | rimettila in `oxide/extensions`: si risposta da sola a quell'avvio |

Un download fallito non viene ritentato ogni 30 secondi: aspetta il prossimo avvio.

## Configurazione

`oxide/config/FerritePort.json` viene scritto con i valori predefiniti al primo avvio:

```json
{
  "DownloadUnityAssemblies": true,
  "LogDays": 7,
  "IgnoredPlugins": [],
  "IgnoredExtensions": []
}
```

| Opzione | Predefinito | Significato |
|---|---|---|
| `DownloadUnityAssemblies` | `true` | `true`: scarica le DLL di Unity da Steam e le tiene aggiornate. `false`: non scarica niente; le fornisci tu, vedi [Aggiungerle a mano](#aggiungerle-a-mano), oppure le estensioni che ne hanno bisogno passano a ModFix così come sono |
| `LogDays` | `7` | Giorni di log tenuti in `oxide/logs/FerritePort`; i più vecchi vengono cancellati a ogni avvio. `0` li tiene tutti |
| `IgnoredPlugins` | `[]` | I plugin che l'estensione lascia stare, per nome: `"MyPlugin"` o `"MyPlugin.cs"` |
| `IgnoredExtensions` | `[]` | Le estensioni che l'estensione lascia stare, per nome: `"Oxide.Ext.MyExtension"` o `"Oxide.Ext.MyExtension.dll"` |

Un plugin o un'estensione nelle liste da ignorare non viene considerato affatto: nessuna
correzione, nessuna cache, nessuno stato. Oxide e ModFix lo caricano come farebbero senza questa
estensione. Servono per i file che i loro autori hanno già portato su Ferrite, o per confrontare un
file con e senza le correzioni.

Un esempio:

```json
{
  // DLL di Unity copiate a mano in oxide/data/FerritePort/unity
  "DownloadUnityAssemblies": false,
  "LogDays": 14,
  "IgnoredPlugins": [ "MyPlugin" ],
  "IgnoredExtensions": [ "Oxide.Ext.MyExtension.dll" ]
}
```

Il file viene riletto ogni volta che cambia, senza riavviare:

| Modifica | Quando vale |
|---|---|
| `IgnoredPlugins` | al prossimo caricamento del plugin (`oxide.reload MyPlugin`) |
| `IgnoredExtensions` | al prossimo riavvio: le estensioni si caricano solo all'avvio |
| `DownloadUnityAssemblies` | al prossimo riavvio per il download all'avvio; il ripristino dei file cancellati lo segue subito |
| `LogDays` | al prossimo riavvio |

Commenti `//` e virgole finali sono ammessi. Se il file non è JSON valido, l'estensione lo dice
nel log e usa i valori predefiniti finché non viene corretto, senza riscriverlo. Se viene
cancellato mentre il server gira, viene riscritto con le opzioni in uso; per tornare ai valori
predefiniti, cancellalo a server fermo.

## Controllare il risultato

Una correzione viene verificata prima di essere usata: un plugin deve compilare su Ferrite, i
riferimenti di un'estensione devono esistere su Ferrite. Che un file compili non dimostra che
funzioni in gioco, quindi l'estensione segue anche quello che gli succede dopo.

### Cosa segue

| Controllo | Plugin | Estensioni |
|---|---|---|
| Correzioni applicate, errori rimasti | sì | sì |
| Verdetto del correttore di Ferrite (ModFix) | lavora prima delle correzioni | accettata, oppure rifiutata con il motivo |
| Caricato da Oxide | compilato, inizializzato, caricato | caricata, oppure perché no |
| Errori dopo il caricamento | errori nei suoi hook | errori che nominano l'estensione |

Oxide riporta quasi tutte queste cose solo nel suo log: l'estensione legge il log mentre viene
scritto e associa ogni messaggio al suo file.

### Lo stato

`oxide/data/FerritePort/status.txt` viene riscritto a ogni avvio e dopo ogni cambiamento: un
caricamento, un reload, un errore. Il comando `ferriteport.status`, dalla console del server, da
RCON o da un admin, mostra la stessa cosa:

```
FerritePort 1.0.0, engines of rust-ferrite-port v1.1.5
Server started 2026-12-12 18:28:40, updated 2026-12-12 18:30:00 (times are UTC+00:00)

Needs attention: MyPlugin.cs
Left alone (config/FerritePort.json): MyOtherPlugin
Unity assemblies: present, up to date, checked 2026-12-12 18:31:12

Extensions (1)
  Oxide.Ext.MyExtension.dll
    fixes:          2026-12-12 18:28:44  fixed for Ferrite, 12 Unity types remapped, 0 neutralized, 0 calls stubbed, see data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll.txt (from cache)
    Ferrite fixer:  2026-12-12 18:28:44  accepted
    load:           2026-12-12 18:28:44  loaded
    run time:       no errors

Plugins (1)
  MyPlugin.cs  [needs attention]
    fixes:          2026-12-12 18:29:10  3 fixes (1 approximate), see data/FerritePort/fixed/plugins/MyPlugin.cs.txt
    load:           2026-12-12 18:29:12  loaded
    run time:       2026-12-12 18:29:55  2 errors, last: hook OnPlayerConnected: NullReferenceException: Object reference not set to an instance of an object
```

Ogni riga ha l'ora del proprio evento, nell'ora locale del server, come nel log del giorno, così
ogni riga corrisponde a una riga del log: quando il file è stato corretto (o preso dalla cache),
giudicato da ModFix, caricato, e quando ha dato il suo ultimo errore. Un plugin caricato di nuovo
dopo l'avvio dice `reloaded`; un'estensione recuperata al primo avvio dice `loaded as
FerritePort.Oxide.Ext.MyExtension until the next start`, vedi
[Ordine di caricamento](#ordine-di-caricamento). Quando il server si ferma, la prima riga dice
`stopped` e quando, e ogni file mantiene com'è andato mentre il server girava: i plugin che Oxide
scarica uscendo non vengono segnati `unloaded`.

Per segnalare un problema, di solito `status.txt` e il file del giorno in `oxide/logs/FerritePort`
raccontano tutta la storia.

Un file richiede attenzione quando ha correzioni approssimate o errori rimasti, quando è stato
rifiutato o non caricato, o quando ha dato errori dopo il caricamento.

### Quando niente corregge un file

Il log ha un avviso per quel file, e il suo resoconto elenca cosa resta: gli errori con la loro
riga, oppure i tipi e i membri che su Ferrite non esistono. Da lì:

- la correzione va aggiunta ai motori: apri una issue su
  [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port/issues) con il resoconto. Quando
  una release dei motori contiene la correzione, una release di questa estensione la porta sul
  server;
- oppure l'autore del plugin o dell'estensione lo aggiorna per Ferrite.

## La cache delle correzioni

### Gli originali non vengono mai toccati

Oxide legge ogni plugin ed estensione dal disco e ne tiene una copia in memoria. L'estensione
corregge quella copia, e Oxide compila o carica il risultato. I file in `oxide/plugins` e
`oxide/extensions` restano come li hai copiati, byte per byte:

- per aggiornare un plugin o un'estensione, sostituisci l'originale come sempre: la versione nuova
  viene corretta da capo;
- per togliere questa estensione, basta toglierla: al prossimo avvio Oxide carica gli originali
  come se non ci fosse mai stata.

Il risultato viene salvato a parte, in `oxide/data/FerritePort` (vedi [Cosa scrive](#cosa-scrive)):

- in `fixed/`, la copia corretta di ogni file, con il suo resoconto `.txt`;
- in `loaded/`, le estensioni come Oxide le ha caricate, per il compilatore;
- in `cache/`, da cosa dipendeva ogni correzione.

Un file che non ha bisogno di correzioni non ha copia in `fixed/`: Oxide usa l'originale.

Non modificare le copie in `fixed/`: non servono a questo. Una copia che non corrisponde più a
quella salvata viene scartata, e il file viene corretto di nuovo dall'originale. Per cambiare un
plugin, modifica l'originale in `oxide/plugins`.

### Quando un file viene corretto

Nel momento in cui Oxide lo carica, mai in un altro momento:

| File | Quando |
|---|---|
| Plugin | ogni volta che Oxide lo compila: all'avvio del server, quando il `.cs` cambia sul disco (Oxide lo ricarica da solo), con `oxide.reload MyPlugin` o `oxide.load MyPlugin` |
| Estensione | all'avvio del server: Oxide carica le estensioni solo allora |

Ogni volta, prima di correggere, l'estensione guarda nella cache.

### Quando la cache vale

Correggere richiede tempo: il correttore dei plugin legge tutte le DLL del server prima della sua
prima correzione. Per questo ogni risultato viene salvato in `cache/` insieme a ciò da cui
dipende:

- il file stesso; per i plugin, com'è dopo ModFix;
- la versione di questa estensione e dei motori;
- le DLL del server: Ferrite, Oxide, le altre estensioni, le DLL di Unity.

Se il file viene caricato di nuovo e niente di questo è cambiato, il risultato salvato viene usato
subito, senza nemmeno avviare il motore. Se qualcosa cambia, il file viene corretto di nuovo,
sempre dall'originale:

| Cosa cambia | Cosa viene corretto di nuovo |
|---|---|
| un plugin o un'estensione (nuova versione, una modifica) | quel file |
| un'altra estensione, aggiunta, tolta o aggiornata | tutti i plugin e tutte le estensioni, che dipendono da essa |
| le DLL di Unity (un aggiornamento da Steam) | le estensioni |
| Ferrite o Oxide (un aggiornamento del server) | tutto |
| questa estensione o i suoi motori (una nuova release) | tutto |

Un file viene corretto di nuovo anche quando la sua copia in `fixed/`, il resoconto o la voce in
`cache/` sono stati cancellati o modificati.

Dopo il primissimo avvio i plugin vengono corretti un'altra volta, al secondo: le estensioni su cui
compilano passano dai nomi provvisori ai loro nomi (vedi
[Ordine di caricamento](#ordine-di-caricamento)). Dal terzo avvio in poi vengono dalla cache.

La cache si può cancellare in qualsiasi momento: ogni file viene corretto di nuovo al suo prossimo
caricamento.

### Cosa si vede nel log

Una correzione presa dalla cache finisce con `(from cache)`:

```
[FerritePort] MyPlugin.cs: 2 fixes, see data/FerritePort/fixed/plugins/MyPlugin.cs.txt (from cache)
```

La cache ricorda anche com'è andato il file l'ultima volta. Se un file corretto non si era
caricato o aveva dato errori, il log lo ricorda appena il file viene caricato di nuovo:

```
[FerritePort] MyPlugin.cs: the last time it was loaded like this: loaded, then errors at run time: hook OnServerInitialized: NullReferenceException: Object reference not set to an instance of an object.
```

## Compilazione

Clona il repository con il suo submodule, che contiene i motori:

```powershell
git clone --recursive https://github.com/scalbox/Oxide.Ext.FerritePort.git
```

Compila con le DLL del server, scaricate in `sdk` al primo uso (le DLL del server da Steam, Oxide
per Ferrite da downloads.oxidemod.com).

Su **Windows**:

```powershell
.\Build-Extension.ps1
```

Su **Linux**:

```bash
./Build-Extension.sh
```

Oppure con un server Ferrite già presente sul disco, senza scaricare le DLL del server.

Su **Windows**:

```powershell
.\Build-Extension.ps1 -FerriteRoot D:\Servers\Ferrite
```

Su **Linux**:

```bash
./Build-Extension.sh -FerriteRoot /srv/ferrite
```

La DLL viene scritta in `dist/Oxide.Ext.FerritePort.dll`. `-Help` elenca tutti i parametri. Su
Linux funzionano anche le opzioni in stile GNU: `--help`, `--ferrite-root /srv/ferrite`.

### Cosa serve agli script

| Strumento | Su Windows | Su Linux |
|---|---|---|
| **PowerShell 7** | da installare a mano: gli script `.ps1` girano lì dentro | cercato sul sistema o in `sdk/tools/linux-x64/pwsh`; altrimenti l'archivio ufficiale (7.7 o successivo, su .NET 11) viene scaricato lì da GitHub, con controllo SHA-256 |
| **SDK di .NET 11** | cercato sul sistema o in `sdk/tools/win-x64/dotnet-sdk`; altrimenti l'archivio ufficiale viene scaricato lì da Microsoft, con controllo SHA-512 | lo stesso, in `sdk/tools/linux-x64/dotnet-sdk` |
| **git** | da installare a mano; quando manca, gli script danno il comando: `winget install --id Git.Git -e` | installato con il gestore di pacchetti, vedi sotto |
| **DepotDownloader** | scaricato in `sdk/tools/win-x64/depotdownloader` insieme alle DLL del server | lo stesso, in `sdk/tools/linux-x64/depotdownloader` |

A parte git e i pacchetti di sistema di Linux, sul sistema non viene installato niente: gli
strumenti portabili restano in `sdk/tools`. Ogni sistema ha la sua cartella, quindi Windows e
Linux possono lavorare sulla stessa cartella del progetto (WSL, un dual boot, una cartella di
rete). Per ripartire da zero, cancella `sdk`.

### Pacchetti di sistema su Linux

`Build-Extension.sh` e `Update-Engines.sh` preparano il sistema, poi eseguono lo script `.ps1`
con lo stesso nome e gli stessi parametri. A ogni avvio, tranne che per l'aiuto, controllano:

- `git`;
- i comandi `curl`, `tar` e `gzip`, e i certificati CA;
- le librerie ICU, OpenSSL (3 o 1.1), zlib, libstdc++ e libgcc, che servono a PowerShell e a .NET.

Se manca qualcosa, lo installano con il gestore di pacchetti che trovano: `apt-get` (Debian,
Ubuntu), `dnf` o `yum` (Fedora, RHEL, Rocky, Alma), `zypper` (openSUSE) o `pacman` (Arch).

- Eseguono il gestore di pacchetti direttamente come root, altrimenti tramite `sudo`, che può
  chiedere la tua password.
- Quando non manca niente non installano niente e non chiedono privilegi.
- Se ICU non si può installare, .NET gira senza, in modalità globalization-invariant: alla
  compilazione non serve.
- È supportato solo x86_64 con glibc: Alpine e gli altri sistemi basati su musl, e ARM, no,
  perché DepotDownloader non ha una build per loro.

I controlli delle librerie e di PowerShell sono quelli del lanciatore Linux dei motori,
`external/rust-ferrite-port/linux/bootstrap.sh`, quindi i due progetti installano le stesse cose.
Quando i motori mancano, `Update-Engines.sh` e `Build-Extension.sh` installano prima git e poi li
scaricano.

## Aggiornare i motori

I motori vengono da rust-ferrite-port, un submodule git in `external/rust-ferrite-port`, fissato
su una delle sue release. `Update-Engines` lo scarica quando manca e lo sposta su un'altra
release.

Su **Windows**:

```powershell
# Mostra la versione attuale e quelle pubblicate
.\Update-Engines.ps1 -List

# Passa all'ultima release
.\Update-Engines.ps1

# Passa a una release precisa
.\Update-Engines.ps1 -Version v1.1.5
```

Su **Linux**:

```bash
# Mostra la versione attuale e quelle pubblicate
./Update-Engines.sh -List

# Passa all'ultima release
./Update-Engines.sh

# Passa a una release precisa
./Update-Engines.sh -Version v1.1.5
```

Prepara la modifica per il commit e scrive `work/commit-message.txt`. Poi:

1. compila con `.\Build-Extension.ps1`, o `./Build-Extension.sh` su Linux;
2. fai il commit con `git commit -F work/commit-message.txt`.

Si usano solo le release, mai l'ultimo commit del branch main di rust-ferrite-port: ogni release
dell'estensione dice con quale release dei motori è stata compilata.

## Struttura del progetto

```
Oxide.Ext.FerritePort/
  Oxide.Ext.FerritePort.csproj   il progetto, compilato come Oxide.Ext.FerritePort.dll
  Build-Extension.ps1            compila la DLL in dist
  Build-Extension.sh             lo stesso su Linux: prepara il sistema, poi esegue il .ps1
  Update-Engines.ps1             scarica o sposta i motori
  Update-Engines.sh              lo stesso su Linux: prepara il sistema, poi esegue il .ps1
  linux/setup.sh                 ciò che i due lanciatori Linux condividono: git, pacchetti, pwsh
  src/                           l'estensione
    FerritePortExtension.cs        l'estensione Oxide: caricamento, versione, recupero
    LoadHooks.cs                   dove le correzioni si agganciano a Oxide
    PluginFixes.cs                 le correzioni dei plugin
    ReferenceFixes.cs              le righe '// Reference: Unity.X' dei plugin
    AssemblyFixes.cs               le correzioni delle estensioni
    ExtensionRescue.cs             ricarica le estensioni fallite prima di questa
    LoadedCopies.cs                le estensioni come caricate, per il compilatore
    SelfInstall.cs                 sposta l'estensione nella cartella di Oxide
    ShimCatalog.cs                 i tipi ricostruiti nei plugin, dallo shims.json dei motori
    FixCache.cs, Fingerprint.cs    la cache delle correzioni e gli hash su cui si basa
    StatusBoard.cs                 cosa è successo a ogni file: status.txt
    LogWatch.cs                    legge il log di Oxide per gli errori di caricamento e degli hook
    StatusCommand.cs               il comando ferriteport.status
    UnityAssemblies.cs             scarica e aggiorna le DLL di Unity
    PortConfig.cs                  config/FerritePort.json
    PortLog.cs, PortFileLog.cs     i messaggi, nel log di Oxide e in logs/FerritePort
    SelfRepair.cs                  rimette a posto ciò che viene cancellato mentre il server gira
    ServerPaths.cs                 le cartelle del server e quelle dell'estensione
  external/rust-ferrite-port/    i motori (submodule git)
  .github/                       il workflow delle release, le sue note e il changelog
```

Cartelle che git ignora: `sdk` (DLL del server e strumenti portabili), `dist` (la DLL), `work`
(file di lavoro).

## Carbon

Anche Carbon carica le estensioni Oxide, ma compila i plugin e carica le estensioni con il suo
caricatore, che non passa dai punti a cui questa estensione si aggancia. Il supporto a Carbon è il
prossimo passo, se possibile nella stessa DLL, che riconoscerà il framework su cui gira.

## Limiti

- **Plugin che richiedono altri plugin** (`// Requires:`): il correttore non conosce i tipi del
  plugin richiesto, che compaiono come errori rimasti nel resoconto. Le correzioni che non
  dipendono da essi vengono applicate lo stesso.
- **Estensioni caricate prima di questa**, solo al suo primo avvio e al primo avvio dopo un suo
  aggiornamento: quelle che si sono caricate
  girano senza le sue correzioni fino all'avvio successivo; quelle recuperate con un nome
  provvisorio possono non trovarsi se cercano il proprio nome come testo, cosa rara. Vedi
  [Ordine di caricamento](#ordine-di-caricamento).
- **Correzioni approssimate**: alcune funzioni di Unity non hanno un corrispondente esatto in
  Ferrite. Il resoconto le segnala, e meritano una prova in gioco.
- **Prestazioni**: il primo plugin corretto dopo un avvio richiede qualche secondo in più,
  mentre il correttore legge le DLL del server; i successivi le riusano. I plugin presi dalla
  [cache](#la-cache-delle-correzioni) evitano questo passaggio.
- **Errori dopo il caricamento**: vengono riconosciuti da quello che Oxide scrive nel suo log. Un
  errore nel codice di un'estensione le viene attribuito solo quando il messaggio la nomina.
- **Download dal server**: per le DLL di Unity il server deve raggiungere Steam, GitHub e
  downloads.oxidemod.com. Dove l'hosting li blocca, forniscile tu, vedi
  [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni). Oxide per Unity viene
  scaricato senza verifica: oxidemod.com non pubblica un hash per i suoi pacchetti.

## Release

Ogni versione ha il suo tag git, `vMAJOR.MINOR.PATCH`. Ogni tag inviato a GitHub avvia il
workflow `Release`, che:

- compila `Oxide.Ext.FerritePort.dll`, con la versione del tag;
- la allega a una release GitHub con lo stesso nome, accanto agli archivi dei sorgenti che GitHub
  aggiunge da solo;
- scrive la descrizione della release: prima le novità di quella versione, da
  `.github/changelog/<tag>.md` (che è anche il messaggio del tag annotato), poi la versione di
  rust-ferrite-port da cui vengono i motori, poi `.github/release-notes.md`, la parte uguale per
  ogni versione.

Un tag cancellato e inviato di nuovo ricostruisce la sua release da zero.

## Supporto e contributi

- **Problemi o domande:** apri una
  [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues), con
  `oxide/data/FerritePort/status.txt`, il file del giorno in `oxide/logs/FerritePort` e il
  resoconto del file, in `oxide/data/FerritePort/fixed`.
- **Contatto privato:** scrivi a **Scalbox** su Discord: <https://scalbox.com/discord>.
- **Contributi:** volontari per test e sviluppo sono i benvenuti. Contattami tramite una issue o
  su Discord.

## Codice di terzi

I plugin e le estensioni che questa estensione corregge sono prodotti di altri. Le copie salvate
in `oxide/data/FerritePort` sono copie modificate:

- usale solo sul tuo server;
- non ridistribuirle.

## Licenza

[MIT](LICENSE).

## Crediti

Sviluppato con l'aiuto di [Claude Code](https://claude.com/claude-code).
