# Oxide.Ext.FerritePort e Carbon.Ext.FerritePort

[English](README.md) | **Italiano**

> **Progetti collegati, compatibili al 100% con Oxide e con Carbon per Ferrite:**
>
> - **[Rust All-in-One Pterodactyl Egg](https://github.com/scalbox/rust-all-in-one-ferrite-pterodactyl-egg)**:
>   un unico egg Pterodactyl per i server Rust classici e per Ferrite (branch `new-engine`), con
>   Vanilla, Oxide e Carbon, e un'immagine Docker dedicata a Ferrite. Installa, aggiorna e ripara
>   da solo il server e il framework scelto, e su Ferrite tiene aggiornate le estensioni più usate
>   senza caricarle a mano.
> - **[rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port)**: gli script, per Windows e
>   Linux, che portano su Ferrite, direttamente sul PC, i plugin (`.cs`) e le estensioni (`.dll`) di
>   Oxide e Carbon scritti per il Rust basato su Unity. Ogni file viene corretto, verificato sugli
>   assembly di Ferrite, di Oxide e di Carbon, e scritto in una cartella a parte, pronto da copiare
>   sul server. Questa estensione usa gli stessi motori: gli script restano utili per controllare
>   i file prima di caricarli, e per i server su cui preferisci non aggiungere un'estensione.

Due DLL, `Oxide.Ext.FerritePort.dll` per **Oxide** e `Carbon.Ext.FerritePort.dll` per **Carbon**,
che portano su **Ferrite**, il motore .NET 11 del server dedicato di Rust, i plugin (`.cs`) e le
estensioni (`Oxide.Ext.*.dll`, e su Carbon anche le altre DLL di `carbon/extensions`) scritti per
il Rust basato su Unity, mentre il server li carica.

- Funziona allo stesso modo su Oxide e su Carbon: una DLL per ciascuno, con le stesse correzioni e
  gli stessi motori (vedi [Perché due DLL](#perché-due-dll)).
- Applica le correzioni di [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port), con
  gli stessi motori: quello che i suoi convertitori fanno sul tuo PC, questa estensione lo fa sul
  server.
- Niente da convertire a mano: copia sul server i plugin e le estensioni originali così come sono.
- Ogni file corretto viene registrato nel log e salvato, con un resoconto di cosa è cambiato.
- Segue ogni file anche dopo la correzione: se il correttore di Ferrite l'ha accettato, se Oxide o
  Carbon l'ha caricato, gli errori che ha dato dopo.
- Le correzioni restano in una cache: un avvio senza novità non costa quasi nulla, e un
  aggiornamento di Ferrite fa ricorreggere tutto partendo dagli originali.
- Scarica da sola le DLL di Unity che servono alle correzioni delle estensioni, e le tiene
  aggiornate.
- Scrive nelle cartelle del framework, come fanno i plugin, e rimette a posto ciò che viene
  cancellato mentre il server gira.
- Si installa da sola in modo da essere caricata prima di ogni altra estensione, e funziona dal
  primo avvio: nessun riavvio necessario.

> **Stato:** compatibile al 100% con **Oxide** per Ferrite e con **Carbon** per Ferrite, allo
> stesso modo: vedi [Oxide e Carbon](#oxide-e-carbon). Ferrite e i suoi framework di modding
> cambiano spesso, e questo progetto li segue a ogni aggiornamento.

> **Cerchiamo volontari!** Se hai un server Ferrite con Oxide o con Carbon e vuoi aiutare a
> provare plugin ed estensioni, o se programmi in C# e vuoi contribuire allo sviluppo,
> contattami: apri una [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) o
> scrivimi su Discord, **Scalbox**: <https://scalbox.com/discord>. Vedi [Contributi](#contributi).

## Plugin o estensioni che non funzionano

Se un plugin o un'estensione continua a non compilarsi o a non funzionare, anche con l'ultima
versione di FerritePort:

1. apri una [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) su questo
   repository;
2. allega questi file, dalla cartella del framework (`oxide/` o `carbon/`):
   - `data/FerritePort/status.txt`;
   - il log del giorno, in `logs/FerritePort`;
   - il resoconto del file, il `.txt` in `data/FerritePort/fixed`;
   - se il problema compare all'avvio del server, il log della console di quell'avvio: il log del
     giorno di FerritePort riporta, delle righe del framework, solo gli avvisi, gli errori e le
     righe di caricamento;
   - su Carbon, se il log dice `This Carbon has no ...` o FerritePort non parte, anche
     `carbon/logs/Carbon.Harmony.log`;
3. al posto del plugin o dell'estensione, metti il nome, la versione e il link alla pagina da cui
   l'hai scaricato.

**Non caricare mai nelle issue il plugin o l'estensione, né le sue copie corrette**, soprattutto se
è a pagamento: una issue è pubblica, e il file appartiene al suo autore.

Se per le prove serve l'originale, te lo chiediamo noi in privato:

- se hai aperto una issue, ti contattiamo da lì per fartelo mandare in privato;
- se ci hai scritto su Discord, con un messaggio privato su Discord.

> **Il file viene usato solo per le prove e poi cancellato.**

Per domande, o se preferisci non aprire una issue, scrivi a **Scalbox** su Discord:
<https://scalbox.com/discord>.

Per capire da solo cosa succede, vedi [Controllare il risultato](#controllare-il-risultato) ed
[Errori frequenti sul server](#errori-frequenti-sul-server).

## Indice

- [Plugin o estensioni che non funzionano](#plugin-o-estensioni-che-non-funzionano)
- [Cosa fa](#cosa-fa)
  - [Plugin](#plugin)
  - [Estensioni](#estensioni)
    - [Il compilatore e le copie caricate](#il-compilatore-e-le-copie-caricate)
  - [Ordine di caricamento](#ordine-di-caricamento)
    - [Il primo avvio](#il-primo-avvio)
    - [Cosa fa l'utente](#cosa-fa-lutente)
    - [I nomi provvisori su Oxide](#i-nomi-provvisori-su-oxide)
    - [Avvio per avvio](#avvio-per-avvio)
    - [Perché funziona così](#perché-funziona-così)
- [Oxide e Carbon](#oxide-e-carbon)
  - [Perché due DLL](#perché-due-dll)
  - [Come sono fatte](#come-sono-fatte)
  - [Dove si installano](#dove-si-installano)
- [Requisiti](#requisiti)
- [Installazione](#installazione)
  - [Cosa vedi al primo avvio](#cosa-vedi-al-primo-avvio)
- [Rimozione](#rimozione)
  - [Togliere l'estensione](#togliere-lestensione)
  - [Togliere anche i suoi file](#togliere-anche-i-suoi-file)
  - [Dopo la rimozione](#dopo-la-rimozione)
- [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni)
  - [A cosa servono](#a-cosa-servono)
  - [Download automatico](#download-automatico)
  - [Aggiungerle a mano](#aggiungerle-a-mano)
  - [Senza le DLL di Unity](#senza-le-dll-di-unity)
- [Gli assembly di Oxide per Ferrite su Carbon](#gli-assembly-di-oxide-per-ferrite-su-carbon)
- [Cosa scrive](#cosa-scrive)
  - [Le cartelle](#le-cartelle)
  - [Ogni file](#ogni-file)
  - [Quando qualcosa viene cancellato](#quando-qualcosa-viene-cancellato)
- [Configurazione](#configurazione)
- [Controllare il risultato](#controllare-il-risultato)
  - [Cosa segue](#cosa-segue)
  - [Lo stato](#lo-stato)
  - [I resoconti](#i-resoconti)
  - [Quando niente corregge un file](#quando-niente-corregge-un-file)
- [Errori frequenti sul server](#errori-frequenti-sul-server)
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
- [Limiti](#limiti)
- [Release](#release)
- [Supporto e contributi](#supporto-e-contributi)
  - [Un plugin o un'estensione non funziona o non si compila](#un-plugin-o-unestensione-non-funziona-o-non-si-compila)
  - [Domande e contatto privato](#domande-e-contatto-privato)
  - [Contributi](#contributi)
- [Codice di terzi](#codice-di-terzi)
- [Licenza](#licenza)
- [Crediti](#crediti)

## Cosa fa

Ferrite non ha `UnityEngine`. Riproduce l'API di Unity con gli stessi nomi di tipo nei namespace
`Ferrite.*`: `Ferrite.Vector3`, `Ferrite.GameObject`, `Ferrite.Networking.UnityWebRequest`, e
così via.

Quando Oxide o Carbon carica un plugin su Ferrite, esegue il correttore ufficiale di Ferrite
(ModFix):

- Oxide in **modalità ridotta**, che in pratica aggiunge solo `using Ferrite;` accanto a
  `using UnityEngine;`;
- Carbon in **modalità completa**, che corregge di più, ma non tutto.

Un plugin che ha bisogno di più di quanto fa ModFix non viene compilato sul server. I casi più
comuni:

- **Nomi di Unity scritti per intero.** Su Ferrite non esistono. La modalità ridotta di Oxide li
  lascia come sono; su Carbon la modalità completa di ModFix ne corregge di più. Quelli che
  restano li corregge questa estensione, su tutti e due:

  | Nel plugin | Su Ferrite |
  |---|---|
  | `UnityEngine.Time.time` | `Ferrite.Time.time` |
  | `using Object = UnityEngine.Object;` | `using Object = Ferrite.Object;` |

- **API con un'altra firma su Ferrite.** ModFix non le corregge in nessuna modalità:

  | Nel plugin | Su Ferrite |
  |---|---|
  | `UnityWebRequestTexture.GetTexture(url)` | `UnityWebRequestTexture.GetTexture(url, false)` |
  | `FindObjectsOfType(typeof(MyComponent))` | `FindObjectsOfType<MyComponent>()` |

- **ModFix rinuncia al file.** Su alcuni sorgenti si ferma con un errore interno, e il log del
  server lo dice (`ModFix couldn't check this file, which is compiled as it is` su Oxide,
  `Ferrite's source fix failed; compiling the file as it is` su Carbon): il plugin viene compilato
  senza le correzioni di ModFix.
- **Assembly di Unity in `// Reference:`.** Oxide e Carbon leggono queste righe prima di qualsiasi
  correttore. Con `// Reference: Unity.Mathematics`, che su Ferrite non esiste, Oxide scarta il
  plugin senza nemmeno compilarlo, e Carbon lo compila senza quel riferimento, quindi con errori.

Le estensioni (`Oxide.Ext.*.dll`, e su Carbon tutte le DLL di `carbon/extensions`) hanno lo
stesso problema, ma sono già compilate:

- ModFix corregge i casi semplici e rifiuta il resto, e un'estensione rifiutata non viene
  caricata;
- su Oxide, anche quando un'estensione si carica, i plugin vengono compilati contro il file
  originale sul disco, quindi vedono ancora i suoi tipi di Unity e non si compilano;
- su Carbon, le estensioni Oxide passano dal convertitore di Carbon, che lascia alcuni riferimenti
  a Oxide che su Ferrite non si risolvono;
- né Oxide né Carbon hanno un ordine di caricamento tra le estensioni, quindi un'estensione
  caricata prima di questa non riceve le correzioni di FerritePort.

Questa estensione colma questa lacuna come **estensione di supporto**: non sostituisce né Ferrite
né il framework, Oxide o Carbon, ma li affianca. Lascia che facciano il loro lavoro e interviene
solo dove non arrivano, con le correzioni di
[rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port), negli stessi momenti e nello
stesso ordine dei suoi convertitori. Un file che non ha bisogno di niente passa così com'è.

### Plugin

Ogni volta che Oxide o Carbon compila un plugin, il sorgente segue questi passaggi:

1. **Il framework legge il file e le sue righe `// Reference:`.** Una riga che nomina un assembly
   di Unity che Ferrite non ha (`Unity.Mathematics`, `Unity.Burst`) viene sostituita qui con
   l'assembly di Ferrite che contiene gli stessi tipi (`Ferrite.Mathematics`, `Ferrite.Jobs`).
   Senza la sostituzione, Oxide scarterebbe il plugin a questo punto, e Carbon lo compilerebbe
   senza quel riferimento. Il file non viene toccato, e il log lo dice:
   ```
   [FerritePort] MyPlugin.cs: '// Reference: Unity.Mathematics' -> Ferrite.Mathematics (Unity.Mathematics.dll does not exist on Ferrite, Oxide would not compile the plugin)
   ```
   Su Carbon la riga finisce con `Carbon would compile the plugin without it`. Se nessun assembly
   di Ferrite contiene quei tipi, il log lo dice (`... names an assembly Ferrite lacks, and no
   Ferrite assembly replaces it`, seguito da `Oxide does not compile the plugin` o
   `Carbon compiles the plugin without it`): serve una correzione ai motori o una versione del
   plugin per Ferrite.

   Su Carbon, un plugin che usa `JetBrains.Annotations` senza una riga `// Reference:` riceve qui
   quell'assembly, che Carbon dà solo ai plugin che lo nominano. Oxide lo dà a tutti.
2. **Il framework esegue ModFix**: Oxide in modalità ridotta, Carbon in modalità completa. Tutti e
   due aggiungono `using Ferrite;` accanto a `using UnityEngine;`.
3. **La cache.** Se niente è cambiato dall'ultima volta, il risultato salvato passa direttamente al
   punto 6 (vedi [La cache delle correzioni](#la-cache-delle-correzioni)).
4. **Il correttore compila il plugin contro il server.** Usa gli stessi assembly e le stesse regole
   di Oxide: assembly resi pubblici, stessi simboli (`OXIDE`, `RUST`, `FERRITE`). Su Carbon lo
   compila anche come lo compila Carbon: il simbolo `CARBON`, il suo traduttore delle API di
   Oxide, i suoi assembly resi pubblici. Lavora sugli errori del compilatore: per ogni errore che
   riconosce guarda il tipo vero di ogni simbolo e corregge la riga. Per esempio:
   - i nomi di Unity scritti per intero: `UnityEngine.Time.time` diventa `Ferrite.Time.time`;
   - le API con un'altra firma su Ferrite: `GetTexture(url)`, `FindObjectsOfType(typeof(T))`,
     `GetComponent("Name")`, `UnityWebRequest.Post` con un dizionario;
   - le patch Harmony che Harmony 3, la versione inclusa in Ferrite, rifiuta al caricamento anche
     se il compilatore non vede niente di sbagliato: il tipo di `__instance` viene corretto solo se
     il plugin compila ancora, altrimenti il resoconto lo segnala come da controllare;
   - le ricerche per reflection che su Ferrite non trovano niente, perché il membro non è più
     pubblico: quando il nome del membro è scritto nel codice, i `BindingFlags` sono espliciti e
     c'è un solo membro che corrisponde; negli altri casi il resoconto lo segnala come da controllare;
   - i tipi e i membri che Ferrite non ha (form multipart, `DownloadHandlerScript`,
     `NavMeshObstacle`, `Rigidbody.maxLinearVelocity`, i drive di `ConfigurableJoint`) e la parte di
     `System.Drawing` usata dai plugin. Vengono ricostruiti dentro il plugin, in fondo al file, in
     `FerriteShims<Plugin>`;
   - un plugin che usa `JetBrains.Annotations` riceve la riga
     `// Reference: JetBrains.Annotations`;
   - su Carbon, anche ciò che solo Carbon rifiuta: un metodo passato dove Carbon vuole una lambda,
     `Interface.Oxide.PluginLoaded`, `library.GetFunction` (approssimata) e l'attributo
     `[OnlinePlayers]`.

   I plugin indicati nelle righe `// Requires:` vengono cercati nella cartella dei plugin, anche
   quelli richiesti a loro volta, e corretti insieme al plugin, solo per il controllo, come fa il
   convertitore: senza di essi, i loro tipi comparirebbero come errori. Il resoconto dice quali
   ha trovato. Non vengono scritti né passati al framework, che li compila ognuno al suo turno.

   Poi ricompila, finché trova qualcosa che sa correggere: una correzione può far emergere errori
   che prima erano nascosti.
5. **Il controllo delle righe.** Le righe originali devono restare ai loro numeri, così gli errori
   che il framework segnala puntano ancora alla riga giusta. Ogni correzione resta sulla riga che
   corregge. Dopo l'ultima riga dell'originale vengono aggiunti solo i tipi ricostruiti, la riga
   `// Reference: JetBrains.Annotations` quando serve e, su Carbon, la parte per l'attributo
   `[OnlinePlayers]`. Se c'è una correzione che sposterebbe una riga, vengono scartate tutte e il
   plugin viene compilato come l'ha lasciato ModFix.
6. **Il framework compila il risultato.** La copia corretta e il suo resoconto vanno in
   `fixed/plugins/`.

Gli errori che il correttore non sa risolvere restano nel resoconto, e il framework li segnala
alla compilazione, come senza questa estensione. Su Carbon contano gli errori della compilazione
come la fa Carbon; quelli della compilazione come Oxide restano nel resoconto, ma non contano (vedi
[I resoconti](#i-resoconti)). Gli avvisi `Carbon check: ...` sono note del controllo come Carbon:
dicono quando un'estensione non si è potuta preparare per quel controllo, che allora la usa così
com'è.

### Estensioni

A ogni avvio del server, ogni estensione segue questi passaggi:

1. **Il framework legge la DLL** dal disco, in memoria. Su Carbon passano da qui tutte le DLL di
   `carbon/extensions`, non solo `Oxide.Ext.*.dll`: Carbon le carica tutte come estensioni.
2. **La cache.** Se niente è cambiato dall'ultima volta, il risultato salvato salta il punto 3.
3. **Il convertitore riscrive la DLL** con Mono.Cecil, sempre in memoria:
   - porta al primo livello i tipi che un offuscatore ha annidato dentro `<Module>`: Mono li
     accetta, .NET 11 rifiuta tutto il file;
   - reindirizza ogni riferimento a un tipo di Unity verso il tipo di Ferrite equivalente. Una
     classe di Unity senza gemello diventa `System.Object`, e le chiamate, i campi e i costruttori
     che la usano diventano vuoti: restituiscono un valore vuoto (`null`, zero). Il resto
     dell'estensione funziona, quelle funzioni no, e il codice che usa quel valore vuoto può dare
     errore. A differenza dei plugin, nelle estensioni non vengono ricostruiti tipi: i
     convertitori fanno lo stesso;
   - sposta i tipi della libreria .NET che su .NET 11 stanno in un altro assembly;
   - aggiunge `IgnoresAccessChecksTo` per ogni assembly di cui l'estensione usa tipi o membri non
     pubblici: era compilata contro assembly resi pubblici, come Assembly-CSharp, e .NET 11 fa
     rispettare le regole di accesso;
   - controlla che ogni riferimento rimasto si risolva su Ferrite, Oxide (su Carbon gli
     [assembly di Oxide per Ferrite](#gli-assembly-di-oxide-per-ferrite-su-carbon)), le altre
     estensioni, .NET 11 e, su Carbon, gli assembly di Carbon. Se qualcosa non si risolve, o un
     tipo di Unity non si può reindirizzare (una struct senza gemello, un tipo usato come classe
     base o interfaccia, più gemelli possibili), la DLL non viene cambiata e passa a ModFix così
     com'è; il resoconto dice perché.

   Per sapere cos'era ogni tipo di Unity servono le DLL di Unity (vedi
   [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni)).
4. **Su Carbon, la conversione di Carbon.** Carbon converte le estensioni Oxide con un convertitore
   suo. Prima di quella conversione FerritePort registra in Carbon le librerie che l'estensione
   registra con `RegisterLibrary`, che Carbon scarterebbe: i plugin che le usano le trovano. Dopo,
   completa la conversione dove Carbon lascia riferimenti che su Ferrite non si risolvono:
   - i tipi scritti negli attributi, che puntano ancora a `Oxide.References`;
   - i tipi annidati che conservano il namespace di Oxide;
   - i campi usati attraverso la classe che li eredita, come `lang` di `RustPlugin`.

   Il log dice cosa è stato completato per ogni estensione. Su Carbon non serve
   `Oxide.Ext.CarbonAliases`: Carbon ha già quei tipi, e con quell'estensione ci sarebbero due
   volte (errore CS0433).

   Queste correzioni le fa solo questa estensione, sul server, dopo la conversione di Carbon. Gli
   script di rust-ferrite-port non possono farle: lavorano prima che Carbon converta l'estensione,
   e il file che scrivono deve funzionare anche su Oxide. Quindi, se converti un'estensione a mano
   con lo script:

   - su Oxide funziona;
   - su Carbon, se l'estensione ha uno di questi casi, dà gli errori della tabella
     [Errori frequenti sul server](#errori-frequenti-sul-server)
     (``Could not load type 'Oxide.Core.Event`2'``, `Field not found: ... lang`,
     `'NullValueHandling' property specified was not found`, librerie che i plugin non trovano), a
     meno che sul server ci sia anche questa estensione.

   I plugin convertiti a mano invece vanno bene su tutti e due: lo script li controlla anche come
   li compila Carbon.
5. **Il framework esegue ModFix** sul risultato: ModFix lo accetta, lo corregge ancora o lo
   rifiuta. Il verdetto va nello [stato](#lo-stato). ModFix da solo rifiuta molte estensioni, e
   un'estensione rifiutata non viene caricata. Intervenendo prima di ModFix, questa estensione gli
   consegna una DLL che può accettare.
6. **Su Oxide, il nome provvisorio, se serve.** Solo al primo avvio, per le estensioni da recuperare
   (vedi [I nomi provvisori su Oxide](#i-nomi-provvisori-su-oxide)).
7. **Il framework carica l'estensione.** La copia corretta dai motori e il resoconto vanno in
   `fixed/extensions/`: su Oxide è quella passata a ModFix, su Carbon quella passata al
   convertitore di Carbon, prima che le chiamate a `RegisterLibrary` vengano reindirizzate, cosa
   che avviene solo in memoria. Su Oxide quella caricata va anche in `loaded/`.

#### Il compilatore e le copie caricate

Questo passaggio serve solo su Oxide. Carbon compila i plugin contro le estensioni come le ha
caricate, quindi già corrette.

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
  successiva, perché l'estensione la tiene anche in memoria;
- se la copia non si può scrivere, il log lo dice e i plugin compilano contro l'originale, con
  l'errore qui sopra.

La copia serve anche al recupero del primo avvio: un'estensione caricata con il nome
provvisorio non ha nessun file con quel nome in `oxide/extensions`, e il compilatore la trova solo
in `loaded/`.

### Ordine di caricamento

Né Oxide né Carbon hanno un ordine di caricamento tra le estensioni: le caricano nell'ordine in cui
il file system le elenca, che è alfabetico su Windows e non su Linux. Tutti e due, però, caricano
prima una loro cartella. Per arrivare prima delle altre estensioni, FerritePort si installa da sola
lì:

| | Oxide | Carbon |
|---|---|---|
| Dove la metti | `oxide/extensions` | `carbon/extensions` |
| Dove si installa al primo avvio | la cartella di Oxide, quella di `Oxide.Core.dll` (`oxide/.oxide` su molti host) | `carbon/managed/packages` |
| Dall'avvio successivo | caricata prima di ogni altra estensione | caricata come pacchetto, prima di ogni estensione e plugin |

Il log lo dice. Su Oxide:

```
[FerritePort] Installed oxide/.oxide/Oxide.Ext.FerritePort.dll and removed it from oxide/extensions: from the next start it loads before every other extension
```

Su Carbon:

```
[FerritePort] Installed carbon/managed/packages/Carbon.Ext.FerritePort.dll and removed it from carbon/extensions: from the next start it loads before every extension and plugin
```

Se lo spostamento non riesce, per esempio perché la cartella non è scrivibile, il log lo dice e
l'estensione continua a caricarsi dalla cartella delle estensioni. Il recupero del primo avvio si
ripete allora a ogni avvio: rendi scrivibile la cartella, oppure copiaci tu la DLL.

Su Oxide, inoltre:

- gli aggiornamenti di Oxide estraggono i loro file sopra la sua cartella e lasciano stare gli
  altri: l'estensione resta al suo posto;
- Oxide avvisa a ogni avvio che un'estensione nella sua cartella andrebbe spostata in
  `oxide/extensions`; per questa il consiglio non vale, e l'estensione nasconde quella riga;
- se la DLL viene caricata da una cartella che non è `oxide/extensions` né la cartella di Oxide,
  non si sposta: il log dice di metterla in `oxide/extensions`.

#### Il primo avvio

A quel primo avvio alcune estensioni possono essere caricate prima di FerritePort, senza le sue
correzioni. Non serve nessun riavvio:

- Quelle che non sono riuscite a caricarsi vengono caricate di nuovo subito, corrette. I plugin
  compilano contro di esse, e il file sul disco non viene toccato. Su Oxide, solo per quell'avvio,
  hanno un nome provvisorio (vedi [I nomi provvisori su Oxide](#i-nomi-provvisori-su-oxide)); su
  Carbon tengono il loro nome.
- Quelle che si sono caricate continuano a girare come le ha lasciate il framework fino all'avvio
  successivo, quando vengono corrette come le altre. I plugin compilano contro di esse lo stesso.
  Per quell'avvio non compaiono in `status.txt`; su Carbon lo dice il log
  (`Oxide.Ext.MyExtension.dll was loaded before FerritePort started: it runs without the fixes until the next start`).
- Queste invece non vengono recuperate subito, ma corrette all'avvio successivo:
  - un'estensione che si è caricata e poi ha dato errore all'avvio del suo codice, perché quel
    codice può aver già agito sul server;
  - un'estensione che non si riesce nemmeno a leggere.

  Il log lo dice per ognuna.
- Su Carbon, quando tutti i plugin sono caricati, quelli che non si erano compilati prima che
  FerritePort partisse vengono compilati di nuovo, corretti.

#### Cosa fa l'utente

| Situazione | Cosa fa l'utente | Risultato |
|---|---|---|
| Prima installazione | mette la DLL in `oxide/extensions` o `carbon/extensions` e avvia | tutto funziona subito, senza riavvio |
| Avvii successivi | niente | FerritePort parte per prima |
| Aggiornamento di FerritePort | mette la nuova DLL nella stessa cartella | su Oxide, stesso giro del primo avvio: recupero, poi la copia nella cartella di Oxide viene sostituita. Su Carbon la nuova versione sostituisce quella in `carbon/managed/packages` e gira dall'avvio successivo; fino ad allora gira quella di prima |
| Un aggiornamento del framework toglie la DLL installata | rimette la DLL nella cartella delle estensioni | stesso giro del primo avvio, senza riavvio |

Su Windows l'ordine è alfabetico, quindi al primo avvio la DLL viene dopo le estensioni che
cominciano con una lettera precedente: scattano il recupero e poi l'installazione.

#### I nomi provvisori su Oxide

Su Oxide un'estensione recuperata al primo avvio si carica, solo per quell'avvio, con un nome
provvisorio. Carbon non ne ha bisogno: ricarica le estensioni fallite con il loro nome.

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

A quel primo avvio anche le correzioni dei plugin che usano l'estensione possono essere diverse:
Oxide rende pubblici i membri degli assembly il cui nome non inizia con `Oxide`, quindi anche
quelli di `FerritePort.Oxide.Ext.MyExtension`, e un plugin può aver bisogno di qualche correzione
in più. Dal secondo avvio le correzioni tornano quelle di sempre.

#### Avvio per avvio

| Avvio | Cosa succede |
|---|---|
| **Primo** (la DLL è nella cartella delle estensioni) | Alcune estensioni si caricano prima di FerritePort, senza le sue correzioni. Quelle che falliscono vengono ricaricate subito, corrette (su Oxide con il nome provvisorio `FerritePort.Oxide.Ext.MyExtension`). Quelle che si caricano girano come le ha lasciate il framework. FerritePort si installa. I plugin vengono corretti tutti. |
| **Secondo** | FerritePort si carica per prima. Tutte le estensioni vengono corrette e si caricano con il loro nome. I plugin vengono corretti un'altra volta, perché le estensioni contro cui compilano sono cambiate. Su Oxide, in `loaded/` i nomi provvisori spariscono. |
| **Dal terzo** | Se niente è cambiato, estensioni e plugin arrivano dalla cache. |
| **Aggiornamento di FerritePort** (nuova DLL nella cartella delle estensioni) | Su Oxide, come un primo avvio: la copia in `oxide/extensions` si carica tardi, quindi tornano il recupero con il nome provvisorio e le estensioni che girano senza le correzioni. Su Carbon gira la versione di prima fino al riavvio. Poi tutto viene corretto di nuovo, perché la versione è cambiata, e dal riavvio successivo tutto torna come al secondo avvio. |
| **Estensione nuova aggiunta** | Si carica dopo FerritePort e viene corretta subito. Anche le altre estensioni e i plugin vengono corretti di nuovo, perché dipendono dalle estensioni presenti. |

#### Perché funziona così

- **Perché l'installazione.** Il recupero del primo avvio è una rete di sicurezza: carica una
  seconda volta un'estensione che ha già fallito. Meglio non usarlo a ogni avvio. Installata nella
  cartella che il framework carica per prima, FerritePort parte per prima, e dal secondo avvio
  tutto si carica una volta sola.
- **Perché le estensioni già caricate restano come sono fino al riavvio.** Il framework le ha
  caricate prima che FerritePort potesse intervenire, e un'estensione caricata non si può
  scaricare. Su Oxide il loro risultato viene però ricalcolato in `loaded/`, così i plugin
  compilano contro ciò che gira davvero.
- **Perché i plugin non perdono niente.** I plugin vengono compilati in memoria a ogni avvio.
  Configurazione e dati sono legati al nome del plugin, non a quello dell'estensione, quindi
  restano dove sono.
- **Perché un nome provvisorio, su Oxide.** Un'estensione che usa tipi di Unity, caricata senza
  correzioni, fallisce: su Ferrite quei tipi non esistono. .NET ricorda il fallimento per quel
  nome finché il server non si ferma, nel contesto in cui Oxide carica le estensioni. Ogni nuovo
  tentativo con lo stesso nome fallisce subito, anche con il file corretto. Con un altro nome .NET
  la tratta come un assembly nuovo, e il caricamento riesce.
- **Perché un prefisso, su Oxide.** Per un plugin che usa `Oxide.Ext.MyExtension`, il compilatore
  di Oxide cerca un'estensione caricata con quel nome. Un nome come
  `Oxide.Ext.MyExtension.FerritePort` sembrerebbe un'altra estensione, `MyExtension.FerritePort`,
  che non è caricata, e Oxide scarterebbe il plugin. `FerritePort.Oxide.Ext.MyExtension` non
  comincia con `Oxide.Ext.`: Oxide continua a vedere l'estensione con il suo nome di sempre, e i
  plugin compilano contro la copia in `loaded/`.
- **Perché solo per un avvio.** Al riavvio FerritePort si carica per prima: l'estensione arriva già
  corretta al primo tentativo, e non c'è nessun fallimento da aggirare.
- **Perché le copie vecchie in `loaded/` vengono cancellate, su Oxide.** Il compilatore usa solo
  quelle dell'avvio in corso, quindi le altre sarebbero solo ingombro. In più la cache dei plugin
  dipende da quella cartella: tenerla pulita evita correzioni inutili.

## Oxide e Carbon

FerritePort è compatibile al 100% con tutti e due i framework e funziona allo stesso modo: stesse
correzioni, stessi motori, stessa configurazione, stesso stato, stessa cache, con una DLL per
ciascuno (vedi [Perché due DLL](#perché-due-dll)). Cambiano solo i nomi e le cartelle:

| | Oxide | Carbon |
|---|---|---|
| La DLL | `Oxide.Ext.FerritePort.dll` | `Carbon.Ext.FerritePort.dll` |
| Dove metterla | `oxide/extensions` | `carbon/extensions` |
| Dove si installa da sola | la cartella di Oxide (`oxide/.oxide` su molti host) | `carbon/managed/packages` |
| Plugin ed estensioni originali | `oxide/plugins`, `oxide/extensions` | `carbon/plugins`, `carbon/extensions` |
| Configurazione | `oxide/config/FerritePort.json` | `carbon/configs/FerritePort.json` |
| Log | `oxide/logs/FerritePort/` | `carbon/logs/FerritePort/` |
| Stato, copie corrette, cache | `oxide/data/FerritePort/` | `carbon/data/FerritePort/` |
| Ricaricare un plugin | `oxide.reload MyPlugin` | `c.reload MyPlugin` |
| `ferriteport.status` | console del server, RCON, admin anche in chat | console del server, RCON, console F1 di un owner (auth level 2) |
| Cartelle in più in `data/FerritePort` | `loaded/` (vedi [Il compilatore e le copie caricate](#il-compilatore-e-le-copie-caricate)) | `oxide/` (vedi [Gli assembly di Oxide per Ferrite su Carbon](#gli-assembly-di-oxide-per-ferrite-su-carbon)) |
| Estensioni che si aggiornano da sole | scrivono nella cartella di Oxide: FerritePort le sposta in `oxide/extensions` | scrivono già in `carbon/extensions`: niente da fare |

Nel resto di questo README, i percorsi senza la cartella del framework davanti, come
`data/FerritePort`, `logs/FerritePort` o `config/FerritePort.json`, stanno in `oxide/` su Oxide e
in `carbon/` su Carbon, con la configurazione in `carbon/configs`. Gli esempi di log e di stato
vengono da Oxide: su Carbon sono uguali, con `carbon/`, `configs/` e `Carbon` al posto di
`oxide/`, `config/` e `Oxide`.

### Perché due DLL

Una DLL sola, per tutti e due i framework, non può funzionare:

- **Ognuno dei due framework legge tutti i tipi della DLL che carica.** Una DLL che citasse sia
  Oxide sia Carbon fallirebbe su un server Oxide, dove i tipi di Carbon non ci sono, e su un
  server Carbon per i tipi di Oxide. Non si caricherebbe su nessuno dei due.
- **Il punto in cui FerritePort si aggancia è diverso.** Su Oxide è un'estensione Oxide, e lavora
  dentro il caricatore di Oxide: le estensioni prima di ModFix, i plugin dopo ModFix, il
  compilatore che legge le copie caricate. Su Carbon è un pacchetto e un'estensione di Carbon, e
  lavora dentro il caricatore di Carbon: le estensioni prima e dopo il suo convertitore, i plugin
  dopo ModFix e prima della compilazione.
- **Su Carbon, una DLL che cita gli assembly di Oxide viene presa per un'estensione Oxide** e
  passa dal convertitore di Carbon. Per questo `Carbon.Ext.FerritePort.dll` non cita nessun
  assembly di Oxide: quelli che servono ai motori li scarica a parte e li usa solo come
  riferimento (vedi
  [Gli assembly di Oxide per Ferrite su Carbon](#gli-assembly-di-oxide-per-ferrite-su-carbon)).
- **Oxide carica da `oxide/extensions` solo i file che si chiamano `Oxide.*.dll`.** Il nome
  `Carbon.Ext.FerritePort.dll` resta fuori da Oxide, e dice a colpo d'occhio a quale framework va.

Le due DLL quindi non sono intercambiabili: usa quella del framework installato. Su un server
Oxide, `Carbon.Ext.FerritePort.dll` viene ignorata; su un server Carbon,
`Oxide.Ext.FerritePort.dll` non funziona.

### Come sono fatte

- **Vengono dagli stessi sorgenti, compilati due volte:** una volta con il codice che si aggancia
  a Oxide, una volta con quello che si aggancia a Carbon (vedi [Compilazione](#compilazione)).
  Tutto il resto è uguale nelle due DLL: i motori di rust-ferrite-port, le correzioni, la cache,
  lo stato, la configurazione, i download, il ripristino dei file cancellati.
- **Ogni release le contiene tutte e due**, con la stessa versione e gli stessi motori.
- **I nomi non cambiano mai tra una versione e l'altra.** La copia installata e una nuova messa
  nella cartella delle estensioni devono essere la stessa estensione per il framework: è così che
  un aggiornamento sostituisce la versione installata.

### Dove si installano

Tutte e due vanno messe nella cartella delle estensioni del loro framework, e al primo avvio si
spostano da sole dove il framework le carica per prime:

- `Oxide.Ext.FerritePort.dll` si sposta nella cartella di Oxide, quella di `Oxide.Core.dll`
  (`oxide/.oxide` su molti host). Oxide carica le estensioni di quella cartella prima di quelle di
  `oxide/extensions`.
- A differenza di Oxide, `Carbon.Ext.FerritePort.dll` non va in una cartella `.oxide`: si sposta in
  `carbon/managed/packages`, la cartella dei pacchetti, che Carbon carica prima di ogni estensione
  e di ogni plugin. Lì la DLL non è più un'estensione ma un pacchetto di Carbon, e parte prima di
  tutto ciò che deve correggere.

Su Oxide, nella cartella di Oxide l'unica estensione deve essere FerritePort. Alcune estensioni si
aggiornano da sole mentre il server gira, e scrivono la nuova versione nella "cartella delle
estensioni" che Oxide indica: su Unity era quella giusta, su Oxide per Ferrite è la cartella di
Oxide. Al riavvio Oxide troverebbe due copie della stessa estensione e ne rifiuterebbe una,
insieme ai plugin che ne hanno bisogno. Per questo FerritePort sposta in `oxide/extensions` ogni
`Oxide.Ext.*.dll` che trova nella cartella di Oxide, al posto della copia che c'era, all'avvio e
ogni 30 secondi, e lo scrive nel log. Se l'estensione è già caricata, un avviso in console chiede
di riavviare il server: fino al riavvio resta in uso la copia caricata. Su Carbon quella cartella
è `carbon/extensions`, e il problema non c'è.

Come succede, avvio per avvio, è in [Ordine di caricamento](#ordine-di-caricamento).

## Requisiti

- Un server dedicato di Rust su Ferrite (il branch `new-engine`), Windows o Linux.
- Oxide per Ferrite o Carbon per Ferrite installato sul server, con la DLL di FerritePort per quel
  framework.
- Per le estensioni che usano tipi di Unity: le DLL di Unity, che l'estensione scarica da sola,
  vedi [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni).

Tutto il resto che l'estensione usa (Roslyn, Mono.Cecil, Harmony, ModFix) è già su un server
Ferrite. Su Carbon l'estensione scarica da sola anche gli
[assembly di Oxide per Ferrite](#gli-assembly-di-oxide-per-ferrite-su-carbon) che servono ai
motori.

## Installazione

1. Scarica dall'[ultima release](https://github.com/scalbox/Oxide.Ext.FerritePort/releases/latest)
   la DLL del tuo framework: `Oxide.Ext.FerritePort.dll` per Oxide, `Carbon.Ext.FerritePort.dll`
   per Carbon.
2. Copiala nella cartella delle estensioni del server, `oxide/extensions` o `carbon/extensions`. Al
   primo avvio si sposta da sola: su Oxide nella cartella di Oxide (`oxide/.oxide` su molti host),
   su Carbon in `carbon/managed/packages` (vedi [Dove si installano](#dove-si-installano)).
3. Copia i plugin originali nella cartella dei plugin (`oxide/plugins` o `carbon/plugins`) e le
   estensioni originali nella cartella delle estensioni, così come sono.
4. Avvia il server, o riavvialo.

### Cosa vedi al primo avvio

Il primo avvio dura un po' di più: l'estensione scarica le DLL di Unity, se un'estensione le usa,
e su Carbon gli [assembly di Oxide per Ferrite](#gli-assembly-di-oxide-per-ferrite-su-carbon). Gli
avvii successivi non ne hanno bisogno.

Nel log, in ordine:

1. la versione:
   ```
   [FerritePort] Version 1.1.1, engines of rust-ferrite-port v1.2.4
   ```
2. i download, se servono: su Carbon `Downloading Oxide for Ferrite's assemblies into
   data/FerritePort/oxide ...`, poi `Downloading the Unity assemblies from Steam ...`;
3. le estensioni recuperate, se ce ne sono, ognuna seguita dalle sue correzioni (vedi
   [Il primo avvio](#il-primo-avvio)):
   ```
   [FerritePort] Oxide.Ext.MyExtension.dll was not loaded before FerritePort started: loading it again with the fixes, as FerritePort.Oxide.Ext.MyExtension until the next start
   ```
   su Carbon la riga finisce a `with the fixes`;
4. lo spostamento:
   ```
   [FerritePort] Installed carbon/managed/packages/Carbon.Ext.FerritePort.dll and removed it from carbon/extensions: from the next start it loads before every extension and plugin
   ```
   su Oxide, `Installed oxide/.oxide/Oxide.Ext.FerritePort.dll ...`;
5. le righe `[FerritePort]` con le correzioni delle altre estensioni e di ogni plugin; su Carbon,
   dopo i plugin, anche
   `MyPlugin.cs failed to compile before FerritePort started: compiling it again with the fixes`.

**Al secondo avvio** FerritePort parte per prima, dalla cartella in cui si è installata: niente
riga `Installed`, niente recuperi. Per controllare com'è andato ogni file, guarda lo
[stato](#lo-stato): `data/FerritePort/status.txt`, o il comando `ferriteport.status`.

## Rimozione

**Prima ferma il server.** Mentre gira, l'estensione rimette a posto ogni 30 secondi le sue
cartelle cancellate (vedi [Quando qualcosa viene cancellato](#quando-qualcosa-viene-cancellato)).

### Togliere l'estensione

La DLL può essere in due posti, anche tutti e due insieme:

| Quando è lì | Oxide | Carbon |
|---|---|---|
| dopo il primo avvio: l'estensione si è spostata lì | la cartella di Oxide, quella di `Oxide.Core.dll` (`oxide/.oxide` su molti host) | `carbon/managed/packages` |
| se il server non è più ripartito da quando ce l'hai messa, o se l'installazione non è riuscita | `oxide/extensions` | `carbon/extensions` |

Cancellala da tutti e due. Il log dice dove si è installata, nella riga `Installed ...` del primo
avvio, o `Updated ...` dopo un aggiornamento. Su Linux le cartelle che iniziano con un punto, come
`.oxide`, sono nascoste: con `ls -a` si vedono. Se accanto alla DLL installata resta un file
`.dll.new`, avanzato da una copia interrotta, cancella anche quello.

### Togliere anche i suoi file

L'estensione scrive solo in tre posti, tutti con il suo nome:

| Oxide | Carbon | Contenuto |
|---|---|---|
| `oxide/config/FerritePort.json` | `carbon/configs/FerritePort.json` | le opzioni |
| `oxide/logs/FerritePort/` | `carbon/logs/FerritePort/` | i log |
| `oxide/data/FerritePort/` | `carbon/data/FerritePort/` | lo stato, le copie corrette, la cache, le DLL di Unity, DepotDownloader; su Carbon gli assembly di Oxide per Ferrite; su Oxide le copie caricate; file di lavoro |

Non registra permessi né file di lingua nel framework, e non tocca nient'altro. Se vuoi tenere le
copie corrette come riferimento, per esempio per portare un plugin a mano, copia prima
`data/FerritePort/fixed/` da un'altra parte.

Su Linux, dalla cartella del server:

```bash
# Oxide: l'estensione, in tutti e due i posti, e i suoi file
rm -f oxide/.oxide/Oxide.Ext.FerritePort.dll oxide/extensions/Oxide.Ext.FerritePort.dll
rm -rf oxide/config/FerritePort.json oxide/logs/FerritePort oxide/data/FerritePort

# Carbon: l'estensione, in tutti e due i posti, e i suoi file
rm -f carbon/managed/packages/Carbon.Ext.FerritePort.dll carbon/extensions/Carbon.Ext.FerritePort.dll
rm -rf carbon/configs/FerritePort.json carbon/logs/FerritePort carbon/data/FerritePort
```

Su Windows, in PowerShell:

```powershell
# Oxide: l'estensione, in tutti e due i posti, e i suoi file
Remove-Item D:\Servers\Ferrite\oxide\.oxide\Oxide.Ext.FerritePort.dll, D:\Servers\Ferrite\oxide\extensions\Oxide.Ext.FerritePort.dll -ErrorAction SilentlyContinue
Remove-Item D:\Servers\Ferrite\oxide\config\FerritePort.json, D:\Servers\Ferrite\oxide\logs\FerritePort, D:\Servers\Ferrite\oxide\data\FerritePort -Recurse -ErrorAction SilentlyContinue

# Carbon: l'estensione, in tutti e due i posti, e i suoi file
Remove-Item D:\Servers\Ferrite\carbon\managed\packages\Carbon.Ext.FerritePort.dll, D:\Servers\Ferrite\carbon\extensions\Carbon.Ext.FerritePort.dll -ErrorAction SilentlyContinue
Remove-Item D:\Servers\Ferrite\carbon\configs\FerritePort.json, D:\Servers\Ferrite\carbon\logs\FerritePort, D:\Servers\Ferrite\carbon\data\FerritePort -Recurse -ErrorAction SilentlyContinue
```

Se la cartella di Oxide sul tuo server non è `oxide/.oxide`, usa quella del tuo server.

### Dopo la rimozione

Gli originali nella cartella dei plugin e in quella delle estensioni non sono mai stati
modificati, quindi non c'è niente da ripristinare. Al prossimo avvio il framework li carica come
se l'estensione non ci fosse mai stata. I plugin e le estensioni che avevano bisogno delle sue
correzioni tornano a fallire come prima: non si compilano, oppure ModFix li rifiuta.

Configurazione e dati dei plugin non dipendono da questa estensione e restano dove sono.

Per lasciare stare solo alcuni file, senza togliere l'estensione, basta metterli nelle liste di
esclusione della [configurazione](#configurazione).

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

Vanno in `data/FerritePort/unity`. DepotDownloader viene scaricato una volta sola, dalla sua
release su GitHub, in `data/FerritePort/tools`, e verificato con l'hash che GitHub pubblica; se
GitHub non ne pubblica uno, il log lo dice e DepotDownloader viene usato senza verifica.

| Situazione | Cosa succede |
|---|---|
| Mancano, e un'estensione usa tipi di Unity | scaricate subito: l'avvio aspetta, solo questa volta, e il log dice perché; DepotDownloader ha al massimo 15 minuti, oltre i quali il download conta come fallito |
| Mancano, e nessuna estensione le usa | scaricate in background, pronte per dopo |
| Presenti | dopo l'avvio, un controllo in background scarica solo i file cambiati su Steam: su Oxide quando tutte le estensioni sono caricate, su Carbon quando il server è partito |
| Cancellate mentre il server gira | riscaricate in background |
| Download fallito (niente rete, Steam non disponibile) | un avviso; le estensioni che ne hanno bisogno passano a ModFix così come sono; nuovo tentativo al prossimo avvio |

In background DepotDownloader ha al massimo 60 minuti.

Quando cambiano, la [cache delle correzioni](#la-cache-delle-correzioni) se ne accorge e tutte le
estensioni vengono corrette di nuovo al loro prossimo caricamento. Per quelle che non usano tipi di
Unity il risultato non cambia. Le DLL di Unity non fanno parte della release: appartengono a Unity
e Facepunch, e ogni server le scarica da Steam per conto suo.

### Aggiungerle a mano

Quando il server non può scaricare da Steam (rete bloccata, un host che non lascia avviare
programmi), o per fornirle tu:

1. Nella [configurazione](#configurazione), metti `"DownloadUnityAssemblies": false`. Con il
   download attivo, il primo controllo scaricherebbe comunque quelle di Steam, che hanno la
   precedenza.
2. Copia tutte le DLL di `RustDedicated_Data/Managed` di un server Rust basato su Unity, con Oxide
   per Unity installato, in `data/FerritePort/unity`: direttamente nella cartella, senza
   sottocartelle. Se in `data/FerritePort/unity` c'è `RustDedicated_Data` da un download
   precedente, cancellala prima: finché c'è, viene usata quella.
3. Riavvia il server: le estensioni che usano tipi di Unity vengono corrette con queste DLL.

L'estensione le considera presenti quando trova `UnityEngine.CoreModule.dll`. I convertitori di
rust-ferrite-port scaricano le stesse DLL in
`porting/sdk/oxide-unity-linux/RustDedicated_Data/Managed`: si possono copiare anche da lì.

### Senza le DLL di Unity

Quando mancano e il download è disattivato, il log dice quali estensioni non si possono correggere:

```
[FerritePort] No Unity assemblies in data/FerritePort/unity, and their download is off in config/FerritePort.json: Oxide.Ext.MyExtension.dll cannot be fixed
```

Quelle estensioni passano a ModFix così come sono, come senza questa estensione. I plugin e le
altre estensioni vengono corretti lo stesso.

## Gli assembly di Oxide per Ferrite su Carbon

I motori leggono gli assembly di Oxide, come i convertitori: le estensioni da correggere sono
compilate contro di essi, e i plugin vengono controllati con il publicizer di Oxide. Su Oxide sono
già sul server. Su Carbon l'estensione li scarica da downloads.oxidemod.com in
`carbon/data/FerritePort/oxide`. Lo fa all'avvio in cui mancano, di solito solo al primo: l'avvio
aspetta il download. Dopo l'avvio del server li riscarica in background e sostituisce solo i file
cambiati.

Con loro arriva `oxide/bin`: le DLL che il pacchetto di Oxide mette sopra quelle di Steam, come
Assembly-CSharp con gli hook di Oxide. I plugin vengono controllati con queste, come su un server
Oxide.

Servono solo come riferimento: Oxide non viene installato né caricato, a parte il suo publicizer,
che gira isolato dal resto del server. Lo stato ha una riga `Oxide for Ferrite's assemblies:`. Se
il download fallisce e non ci sono ancora, i plugin passano a Carbon così come sono, e le
estensioni che usano tipi di Oxide non si possono correggere e passano così come sono. Il download
viene ritentato quando il server è partito, e all'avvio successivo.

**A cosa serve il publicizer.** I plugin usano spesso membri del gioco che non sono pubblici: campi
e metodi `private` o `internal` di Assembly-CSharp. Oxide li compila contro copie degli assembly
del gioco «rese pubbliche»: il suo publicizer, `Oxide.Publicize`, riscrive quelle copie rendendo
pubblici tutti i tipi e i membri, così il compilatore accetta il plugin. Il correttore dei plugin
compila ogni plugin come lo compila Oxide, quindi gli servono le stesse copie, fatte dallo stesso
publicizer: altrimenti segnalerebbe come errori accessi a membri non pubblici che sul server vanno
bene. Su Oxide il publicizer è già sul server; su Carbon, che per la compilazione come Carbon usa
un publicizer suo, quello di Oxide arriva con gli assembly di Oxide per Ferrite. Le estensioni non
ne hanno bisogno: per loro il convertitore aggiunge `IgnoresAccessChecksTo`.

**Dove sta il publicizer.** Il publicizer di Oxide (`Oxide.Publicize.dll`, con
`Oxide.References.dll` che gli serve) resta in `carbon/data/FerritePort/oxide`: non viene copiato
in nessun'altra cartella del server. FerritePort lo legge da lì e lo carica in memoria in un
contesto tutto suo, che vedono solo i motori; Carbon e i plugin non lo vedono. È importante,
perché Carbon toglie `Oxide.References` di proposito: se fosse caricato dove lo vede tutto il
server, le estensioni con attributi JSON non leggerebbero più la loro configurazione
(`'NullValueHandling' property specified was not found`).

Se il log dice `Could not load Oxide's publicizer from data/FerritePort/oxide`, i plugin non
vengono corretti: a server fermo cancella `carbon/data/FerritePort/oxide`, che viene riscaricata al
prossimo avvio.

## Cosa scrive

### Le cartelle

Dopo il primo avvio, su un server Oxide:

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
        |       |-- Oxide.Ext.MyExtension.dll       dopo le correzioni dei motori
        |       `-- Oxide.Ext.MyExtension.dll.txt
        |-- loaded/                           le estensioni come caricate, lette dal compilatore
        |   `-- Oxide.Ext.MyExtension.dll
        |-- unity/                            le DLL di Unity
        |   |-- RustDedicated_Data/Managed/   quelle scaricate da Steam
        |   `-- .DepotDownloader/             i manifest di Steam, per gli aggiornamenti
        |-- tools/
        |   |-- depotdownloader/              DepotDownloader
        |   `-- unity.filelist.txt            i file da chiedere a Steam
        |-- cache/                            interna: da cosa dipendeva ogni correzione
        |   |-- plugins/MyPlugin.cs.json
        |   `-- extensions/Oxide.Ext.MyExtension.dll.json
        `-- temp/                             interna: file di lavoro, svuotata a ogni avvio
```

La cartella di Oxide è `oxide/.oxide` su molti host; su altri ha un altro nome, ed è sempre quella
di `Oxide.Core.dll`.

Su un server Carbon è lo stesso, sotto `carbon/`, con queste differenze:

```
carbon/
|-- managed/packages/
|   `-- Carbon.Ext.FerritePort.dll            questa estensione, spostata qui al primo avvio
|-- configs/
|   `-- FerritePort.json                      le opzioni
`-- data/
    `-- FerritePort/                          come su Oxide, senza loaded/, e in più:
        `-- oxide/                            gli assembly di Oxide per Ferrite, solo come riferimento
            `-- bin/                          le DLL che Oxide mette sopra quelle di Steam
```

Su Oxide le due copie di un'estensione, in `fixed/` e in `loaded/`, non sono la stessa cosa:

- `fixed/extensions/Oxide.Ext.MyExtension.dll` è l'estensione dopo le correzioni di questa
  estensione, prima di ModFix: è quella che viene passata a ModFix;
- `loaded/Oxide.Ext.MyExtension.dll` è l'estensione dopo tutto: le correzioni, ModFix ed
  eventualmente il nome provvisorio. È esattamente quella che gira sul server, ed è quella contro
  cui compilano i plugin.

Un'estensione che nessuno ha dovuto cambiare non ha copia in `loaded/`: il compilatore usa
l'originale.

Al primo avvio, `loaded/` è un po' diversa:

- le estensioni recuperate subito (vedi [Il primo avvio](#il-primo-avvio)) hanno il nome
  provvisorio: `FerritePort.Oxide.Ext.MyExtension.dll`;
- le estensioni caricate prima di questa ci sono con il risultato del solo ModFix.

A ogni avvio, una volta caricate tutte le estensioni, le copie che quell'avvio non ha fatto
vengono cancellate. Dal secondo avvio il nome provvisorio sparisce e resta
`Oxide.Ext.MyExtension.dll`, con le correzioni complete. Sparisce anche la copia di un'estensione
che è stata tolta.

### Ogni file

Come un plugin, l'estensione scrive nelle tre cartelle del framework, ogni volta sotto il proprio
nome:

| Percorso | Contenuto |
|---|---|
| `config/FerritePort.json` (su Carbon `configs/`) | Le opzioni, vedi [Configurazione](#configurazione) |
| `logs/FerritePort/ferriteport_YYYY-MM-DD.txt` | Il log del giorno: i messaggi di FerritePort, più gli avvisi, gli errori e le righe di caricamento del framework e di ModFix |
| `data/FerritePort/status.txt` | Cosa è successo a ogni file, vedi [Lo stato](#lo-stato) |
| `data/FerritePort/fixed/plugins/MyPlugin.cs` | Il plugin come è stato compilato, dopo tutte le correzioni |
| `data/FerritePort/fixed/plugins/MyPlugin.cs.txt` | Il resoconto, vedi [I resoconti](#i-resoconti) |
| `data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll` | L'estensione dopo le correzioni dei motori: su Oxide quella passata a ModFix, su Carbon quella passata al convertitore di Carbon, prima che le chiamate a `RegisterLibrary` vengano reindirizzate in memoria |
| `data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll.txt` | Il resoconto, vedi [I resoconti](#i-resoconti) |
| `data/FerritePort/loaded/Oxide.Ext.MyExtension.dll` | Solo Oxide: l'estensione come Oxide l'ha caricata, dopo ModFix; i plugin compilano contro di essa |
| `data/FerritePort/oxide/` | Solo Carbon: gli assembly di Oxide per Ferrite, vedi [Gli assembly di Oxide per Ferrite su Carbon](#gli-assembly-di-oxide-per-ferrite-su-carbon) |
| `data/FerritePort/unity/` | Le DLL di Unity, vedi [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni) |
| `data/FerritePort/tools/` | DepotDownloader, scaricato insieme alle DLL di Unity |
| `data/FerritePort/cache/` | Interna: da cosa dipendeva ogni correzione, vedi [La cache delle correzioni](#la-cache-delle-correzioni) |
| `data/FerritePort/temp/` | Interna: file di lavoro, svuotata a ogni avvio |

In `fixed/` la copia c'è solo quando il file è stato cambiato. Quando non lo è stato (nessuna
correzione, correzioni scartate, estensione che non si può correggere) c'è solo il resoconto, se
ha qualcosa da dire; una copia e un resoconto rimasti da prima vengono cancellati.

Gli admin trovano le opzioni accanto a quelle dei plugin, e il log accanto a quello del framework.
Un wipe che svuota `data` toglie solo ciò che l'estensione rifà da sola, mentre la configurazione,
con le sue liste di esclusione, resta.

Gli originali nella cartella dei plugin e in quella delle estensioni non vengono mai modificati. I
file in `fixed/` e `loaded/` non sono copie di sicurezza degli originali: sono le versioni
corrette che il server usa davvero. L'unico file che l'estensione sposta è il suo, vedi
[Ordine di caricamento](#ordine-di-caricamento).

Nel log, un file corretto senza niente da controllare è una riga informativa; un file con
correzioni approssimate, errori rimasti, tipi neutralizzati, chiamate rese vuote, cose da
controllare a mano o correzioni scartate (perché avrebbero spostato le righe), o un'estensione che
non si è potuta correggere, è un avviso. Si tengono i log degli ultimi 7 giorni; il numero è nella
[configurazione](#configurazione).

### Quando qualcosa viene cancellato

Ogni 30 secondi l'estensione controlla i suoi file, e rimette a posto ciò che è stato cancellato a
mano mentre il server gira. Ogni riparazione della configurazione, di `data/FerritePort`, di
`status.txt`, del log e dei download è una riga nel log.

| Cancellato | Cosa succede |
|---|---|
| `config/FerritePort.json` (su Carbon `configs/`) | riscritto con le opzioni in uso; per tornare ai valori predefiniti, cancellalo a server fermo |
| `data/FerritePort`, `status.txt` | ricreati, e lo stato riscritto subito; le DLL di Unity, DepotDownloader e, su Carbon, `oxide/` vengono riscaricati in background, come nelle righe sotto |
| il file di log del giorno | ricreato alla riga successiva, o entro 30 secondi se non arrivano righe, con una riga che dice che era stato cancellato: nessuna riga va persa |
| `unity/` | riscaricata in background, quando `DownloadUnityAssemblies` è attivo |
| `tools/` | DepotDownloader riscaricato in background, quando `DownloadUnityAssemblies` è attivo |
| `oxide/` (Carbon) | riscaricata in background, vedi [Gli assembly di Oxide per Ferrite su Carbon](#gli-assembly-di-oxide-per-ferrite-su-carbon) |
| `fixed/`, `cache/` | ricreate al prossimo caricamento di ogni file; i file già caricati continuano a funzionare. Su Carbon le copie delle estensioni vengono riscritte dalla memoria appena un plugin ne ha bisogno |
| `loaded/` (Oxide) | riscritta quando il compilatore ne ha bisogno |
| `temp/` | ricreata quando serve |
| la DLL installata (nella cartella di Oxide o in `carbon/managed/packages`) | rimettila nella cartella delle estensioni: al prossimo avvio si risposta da sola |

Un download fallito non viene ritentato ogni 30 secondi: aspetta il prossimo avvio.

## Configurazione

Il file è `oxide/config/FerritePort.json` su Oxide e `carbon/configs/FerritePort.json` su Carbon,
con le stesse opzioni. Viene scritto con i valori predefiniti al primo avvio:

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
| `LogDays` | `7` | Giorni di log tenuti in `logs/FerritePort`; i più vecchi vengono cancellati a ogni avvio. `0` li tiene tutti |
| `IgnoredPlugins` | `[]` | I plugin che l'estensione lascia stare, per nome: `"MyPlugin"` o `"MyPlugin.cs"` |
| `IgnoredExtensions` | `[]` | Le estensioni che l'estensione lascia stare, per nome: `"Oxide.Ext.MyExtension"` o `"Oxide.Ext.MyExtension.dll"`; su Carbon qualsiasi DLL di `carbon/extensions`, con il suo nome |

Un plugin o un'estensione nelle liste di esclusione non viene considerato affatto: nessuna
correzione, nessuna cache, nessuno stato. Il framework e ModFix lo caricano come farebbero senza
questa estensione. Servono per i file che i loro autori hanno già portato su Ferrite, o per
confrontare un file con e senza le correzioni.

Quando le liste di esclusione non sono vuote, a ogni avvio il log le elenca:
`Left alone, as config/FerritePort.json says: ...`.

Un esempio:

```json
{
  // DLL di Unity copiate a mano in data/FerritePort/unity
  "DownloadUnityAssemblies": false,
  "LogDays": 14,
  "IgnoredPlugins": [ "MyPlugin" ],
  "IgnoredExtensions": [ "Oxide.Ext.MyExtension.dll" ]
}
```

Il file viene riletto ogni volta che cambia, senza riavviare:

| Modifica | Quando vale |
|---|---|
| `IgnoredPlugins` | al prossimo caricamento del plugin (`oxide.reload MyPlugin` su Oxide, `c.reload MyPlugin` su Carbon) |
| `IgnoredExtensions` | al prossimo riavvio: le estensioni si caricano solo all'avvio |
| `DownloadUnityAssemblies` | al prossimo riavvio per il download all'avvio; il ripristino dei file cancellati lo segue subito |
| `LogDays` | al prossimo riavvio |

Commenti `//` e virgole finali sono ammessi. Se il file non è JSON valido, l'estensione lo dice
nel log e usa i valori predefiniti finché non viene corretto, senza riscriverlo. Se viene
cancellato mentre il server gira, viene riscritto con le opzioni in uso; per tornare ai valori
predefiniti, cancellalo a server fermo.

## Controllare il risultato

Una correzione viene verificata prima di essere usata: un plugin viene compilato su Ferrite e deve
mantenere i numeri di riga, i riferimenti di un'estensione devono esistere su Ferrite. Che un file compili non dimostra che
funzioni in gioco, quindi l'estensione segue anche quello che gli succede dopo.

### Cosa segue

| Controllo | Plugin | Estensioni |
|---|---|---|
| Correzioni applicate, errori rimasti | sì | sì |
| Verdetto del correttore di Ferrite (ModFix) | lavora prima delle correzioni | accettata, oppure rifiutata con il motivo |
| Caricato da Oxide o Carbon | compilato, inizializzato, caricato | caricata, oppure perché no |
| Errori dopo il caricamento | errori nei suoi hook, nei suoi timer e nei callback delle sue richieste web | errori che nominano l'estensione, se questa estensione l'ha cambiata |

Oxide e Carbon riportano quasi tutte queste cose solo nel loro log: l'estensione legge il log
mentre viene scritto e associa ogni messaggio al suo file.

### Lo stato

`data/FerritePort/status.txt` viene riscritto a ogni avvio e dopo ogni cambiamento: un
caricamento, un ricaricamento, un errore. Il comando `ferriteport.status` mostra la stessa cosa,
dalla console del server, da RCON o da un admin: su Oxide anche in chat (`/ferriteport.status`), e
agli altri giocatori risponde che è riservato; su Carbon dalla console F1 di un owner
(auth level 2).

```
FerritePort 1.1.1 for Oxide, engines of rust-ferrite-port v1.2.4
Server started 2026-12-12 18:28:40, updated 2026-12-12 18:30:00 (times are UTC+00:00)

Needs attention: MyPlugin.cs
Left alone (config/FerritePort.json): MyOtherPlugin
Unity assemblies: present, up to date, checked 2026-12-12 18:29:40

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
    run time:       2026-12-12 18:29:55  2 errors, last: hook OnPlayerConnected: NullReferenceException: Object reference not set to an instance of an object.
```

Su Carbon la prima riga dice `for Carbon`, e c'è anche la riga `Oxide for Ferrite's assemblies:`
(vedi [Gli assembly di Oxide per Ferrite su Carbon](#gli-assembly-di-oxide-per-ferrite-su-carbon)).

Ogni riga ha l'ora del proprio evento, nell'ora locale del server, come nel log del giorno, così
ogni riga corrisponde a una riga del log: quando il file è stato corretto (o preso dalla cache),
giudicato da ModFix, caricato, e quando ha dato il suo ultimo errore. Un plugin caricato di nuovo
dopo l'avvio dice `reloaded`; su Oxide un'estensione recuperata al primo avvio dice `loaded as
FerritePort.Oxide.Ext.MyExtension until the next start`, vedi
[I nomi provvisori su Oxide](#i-nomi-provvisori-su-oxide). Quando il server si ferma, la riga
`Server started` dice `stopped` e quando, al posto di `updated`, e ogni file conserva l'esito avuto
mentre il server girava: i plugin che il framework scarica dalla memoria mentre si chiude non
vengono segnati `unloaded`.

Un file appena preso in carico dice `loading` finché il framework non dice com'è andata. Se resta
così, il framework non ha segnalato né il caricamento né un errore che l'estensione riconosce, per
esempio per un plugin fermo perché gli manca una dipendenza.

La riga `Unity assemblies:` dice se ci sono e com'è andato l'ultimo controllo:
`update check after ...` finché non parte, poi `downloading`, `up to date`, `updated`,
`download failed` con il motivo; oppure `automatic download off`.

Per segnalare un problema, di solito `status.txt` e il file del giorno in `logs/FerritePort`
raccontano tutta la storia.

Un file richiede attenzione quando ha correzioni approssimate, errori rimasti, tipi neutralizzati,
chiamate rese vuote o cose da controllare a mano, quando le sue correzioni sono state scartate o
non si è potuto correggere, quando è stato rifiutato o non caricato, o quando ha dato errori dopo
il caricamento.

### I resoconti

Ogni file corretto, o con qualcosa da dire, ha il suo resoconto in `fixed/`.

**Plugin** (`fixed/plugins/MyPlugin.cs.txt`), una riga per voce:

- `Requires X: ...`: i plugin richiesti, e se sono stati trovati;
- `Line N [rule]`, poi `- before` e `+ after`: una correzione; `(approximate)` se è approssimata;
- `Note:`: cosa è successo a `using Ferrite;`, niente da controllare;
- `To check:`: ciò che il correttore ha visto ma non può correggere da solo (ricerche per
  reflection, patch Harmony, `// Reference:` senza sostituto): va controllato a mano;
- `Not applied: these fixes would move line numbers.`: le correzioni scartate;
- `Error left: line N, column M: CSxxxx ...`: gli errori rimasti; su Carbon `line 0` indica una
  riga aggiunta da Carbon;
- su Carbon, `Compiled as Oxide would (does not count on Carbon)`: gli errori della compilazione
  come Oxide, che non contano.

**Estensioni** (`fixed/extensions/Oxide.Ext.MyExtension.dll.txt`): una sezione `--- Title` per
ogni tipo di modifica: tipi reindirizzati, tipi neutralizzati, chiamate rese vuote, tipi .NET
spostati, accesso ai membri non pubblici, convertitori JSON tolti, attributi, versioni, riferimenti
tolti, operatori di conversione spostati, tipi portati fuori da `<Module>`, i membri che il
gioco ha semplificato (`EncryptedValue` tolto, proprietà diventate campi), le correzioni per
Carbon, errori, riferimenti non trovati. Da controllare a mano:
`Strings that name Unity`, `Resources that look like embedded assemblies` e
`Default values of .NET enums left as they are`.

### Quando niente corregge un file

Il log ha un avviso per quel file, e il suo resoconto elenca cosa resta: gli errori con la loro
riga, oppure i tipi e i membri che su Ferrite non esistono. Se un plugin o un'estensione continua
a non compilarsi o a non funzionare:

- apri una [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) su questo repository,
  oppure scrivimi su Discord: <https://scalbox.com/discord>. Allega `status.txt`, il log del
  giorno e il resoconto del file (vedi [Supporto e contributi](#supporto-e-contributi)). Se la
  correzione va aggiunta ai motori, viene fatta in
  [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port) e arriva sul server con una
  release di questa estensione;
- oppure l'autore del plugin o dell'estensione lo aggiorna per Ferrite.

I risultati devono essere identici a quelli dei convertitori di rust-ferrite-port sul PC: le
estensioni corrette sul server sono state confrontate con quelle dei convertitori, byte per byte.
Se un file corretto qui è diverso da quello che produce il convertitore, è un bug di questa
estensione: apri una issue con i due file.

Un errore dopo il caricamento non viene sempre dalle correzioni: spesso è del plugin o della sua
configurazione. Per capirlo, prova lo stesso plugin convertito con il convertitore sul PC, o
guarda se dà lo stesso errore su un server Unity.

L'avviso `Ignored '// Reference: UnityEngine.UnityWebRequestModule' in plugin 'MyPlugin', no such
assembly` di Oxide non è un errore: su Ferrite quei tipi sono in `Ferrite.Engine`, che Oxide passa
già a ogni plugin, e il plugin compila.

Se il log dice `This Oxide has no ...`, `This Carbon has no ...`,
`This Carbon does not say which extensions it loaded before FerritePort` o
`Carbon has no library cache`, il framework è cambiato e questa versione dell'estensione non trova
un punto in cui agganciarsi: la parte indicata non funziona, il resto sì. Aggiorna l'estensione o
apri una issue con la versione del framework. `shims.json is missing` o `Shim X is missing` indicano una DLL
danneggiata: scaricala di nuovo.

## Errori frequenti sul server

Questi errori sono comparsi nelle prove su server Oxide e Carbon, e l'estensione li corregge da
sola. Se ne vedi ancora uno, controlla di avere l'ultima versione dell'estensione, poi apri una
issue (vedi [Supporto e contributi](#supporto-e-contributi)). Gli errori che vengono dal plugin
stesso, come una `NullReferenceException` in un suo hook, sono un'altra cosa: vedi
[Quando niente corregge un file](#quando-niente-corregge-un-file).

| Errore | Dove | Causa | Cosa fa questa estensione |
|---|---|---|---|
| `The type 'Image.Type' is defined in an assembly that is not referenced. You must add a reference to assembly 'UnityEngine.UI'` | Oxide, compilando un plugin | Oxide compila il plugin contro il file originale dell'estensione, scritto per Unity | il compilatore riceve la copia caricata, vedi [Il compilatore e le copie caricate](#il-compilatore-e-le-copie-caricate) |
| un plugin con `// Reference: Unity.Mathematics` scartato da Oxide, o compilato da Carbon senza quel riferimento | Oxide e Carbon | quell'assembly su Ferrite non esiste | la riga punta all'assembly di Ferrite con gli stessi tipi |
| `CS0246: The type or namespace name 'JetBrains' could not be found` | Carbon, compilando un plugin | Carbon dà `JetBrains.Annotations` solo ai plugin che lo nominano in una riga `// Reference:` | aggiunge quell'assembly al plugin che lo usa |
| errori sui tipi di un altro plugin, per esempio `CS0246` su un tipo di `MyOtherPlugin`, nel resoconto | Oxide e Carbon | il plugin lo richiede con `// Requires: MyOtherPlugin` | corregge il plugin richiesto insieme al plugin, solo per il controllo |
| `CS0433: The type 'SteamInventory' exists in both 'Facepunch.Steamworks.Posix' and 'Facepunch.Steamworks.Win64'`, nel resoconto | Carbon | sul server ci sono le librerie Steam di tutti e due i sistemi | il controllo usa solo quella del sistema del server |
| centinaia di errori sui tipi di `Oxide.Ext.CarbonAliases`, nel resoconto, sotto `Compiled as Oxide would (does not count on Carbon)` | Carbon | la compilazione come Oxide non ha quell'estensione, che su Carbon non serve | non contano: contano solo gli errori della compilazione come Carbon |
| ``Could not load type 'Oxide.Core.Event`2' from assembly 'Carbon.Oxide'`` | Carbon, caricando un'estensione Oxide | il convertitore di Carbon lascia ai tipi annidati il namespace di Oxide | lo corregge dopo la conversione di Carbon |
| `Field not found: 'Oxide.Plugins.RustPlugin.lang'` | Carbon | l'estensione usa un campo attraverso la classe che lo eredita | fa puntare il campo alla classe che lo dichiara |
| `'NullValueHandling' property specified was not found`, `'MemberSerialization' property specified was not found`, oppure un'estensione che dice di non trovare i suoi file (per esempio dei template), anche se ci sono | Carbon, quando un'estensione o un plugin legge un JSON | gli attributi JSON dell'estensione nominano ancora `Oxide.References`, che Carbon toglie di proposito | li fa puntare a `Newtonsoft.Json`, e non carica mai `Oxide.References` dove il resto del server lo vede |
| `NullReferenceException` in un plugin che usa le librerie di un'estensione | Carbon | Carbon scarta le chiamate a `RegisterLibrary` dell'estensione | registra le librerie in Carbon |
| `Derived method ... cannot reduce access` | Carbon, caricando un'estensione | Carbon rende pubblici i membri del gioco, e un override rimasto protetto non va più bene | rende pubblico l'override |
| `Failed to resolve System.StringComparison` | Carbon, caricando un'estensione | Carbon non riesce a riscrivere il valore predefinito di un enum di .NET | sposta il valore in un overload |
| `Method not found: ... Plugin.AddCovalenceCommand` | Carbon | Carbon ha quei metodi in `RustPlugin`, non in `Plugin` | sposta la chiamata su `CSPlugin` |
| in `status.txt`, i plugin segnati `unloaded` dopo lo spegnimento del server | Oxide e Carbon | il framework scarica dalla memoria tutti i plugin quando il server si ferma | lo stato conserva l'esito di ogni file mentre il server girava |
| `ModFix couldn't check this file, which is compiled as it is` su Oxide, `Ferrite's source fix failed; compiling the file as it is` su Carbon | Oxide e Carbon, compilando un plugin | ModFix si ferma con un errore interno su quel sorgente | il plugin riceve lo stesso le correzioni di questa estensione |
| `MyPlugin.cs: 0 fixes, see ...` nel log, per molti plugin | Oxide e Carbon | ModFix aveva solo spostato `using Ferrite;`, e non c'era niente da correggere | il plugin passa così com'è, senza riga nel log |
| al primo avvio, un'estensione che non si carica | Oxide e Carbon | il framework l'ha caricata prima di FerritePort, senza correzioni | la carica di nuovo subito, corretta, vedi [Il primo avvio](#il-primo-avvio) |
| al primo avvio, un plugin che non si compila prima che FerritePort parta | Carbon | Carbon l'ha compilato prima di FerritePort, senza correzioni | quando tutti i plugin sono caricati lo compila di nuovo, corretto |
| errori falsi nel resoconto di un plugin dopo aver cancellato `data/FerritePort/fixed` a server avviato | Carbon | il controllo leggeva le estensioni originali, scritte per Unity | le copie corrette vengono riscritte dalla memoria |
| `A different copy of assembly 'Oxide.Ext.MyExtension' is already loaded`, e i plugin che usano quell'estensione non si caricano | Oxide, caricando un'estensione | l'estensione si è aggiornata da sola e ha scritto la nuova versione nella cartella di Oxide, che Oxide carica prima di `oxide/extensions` | sposta il file in `oxide/extensions` al posto della copia che c'era, all'avvio e ogni 30 secondi; se l'estensione è già caricata, un avviso chiede di riavviare il server |

## La cache delle correzioni

### Gli originali non vengono mai toccati

Il framework legge ogni plugin ed estensione dal disco e ne tiene una copia in memoria.
L'estensione corregge quella copia, e il framework compila o carica il risultato. I file nella
cartella dei plugin e in quella delle estensioni restano come li hai copiati, byte per byte:

- per aggiornare un plugin o un'estensione, sostituisci l'originale come sempre: la versione nuova
  viene corretta da capo;
- per togliere questa estensione, basta toglierla: al prossimo avvio il framework carica gli
  originali come se non ci fosse mai stata.

Il risultato viene salvato a parte, in `data/FerritePort` (vedi [Cosa scrive](#cosa-scrive)):

- in `fixed/`, la copia corretta di ogni file, con il suo resoconto `.txt`;
- su Oxide, in `loaded/`, le estensioni come Oxide le ha caricate, per il compilatore;
- in `cache/`, da cosa dipendeva ogni correzione.

Un file che non ha bisogno di correzioni non ha copia in `fixed/`: il framework usa l'originale.

Non modificare le copie in `fixed/`: non servono a questo. Una copia che non corrisponde più a
quella salvata viene scartata, e il file viene corretto di nuovo dall'originale. Per cambiare un
plugin, modifica l'originale nella cartella dei plugin.

### Quando un file viene corretto

Nel momento in cui il framework lo carica, mai in un altro momento:

| File | Quando |
|---|---|
| Plugin | ogni volta che il framework lo compila: all'avvio del server, quando il `.cs` cambia sul disco (Oxide e Carbon lo ricaricano da soli), con `oxide.reload MyPlugin` o `oxide.load MyPlugin` su Oxide, `c.reload MyPlugin` o `c.load MyPlugin` su Carbon |
| Estensione | all'avvio del server: Oxide e Carbon caricano le estensioni solo allora |

Ogni volta, prima di correggere, l'estensione guarda nella cache.

### Quando la cache vale

Correggere richiede tempo: il correttore dei plugin legge tutte le DLL del server prima della sua
prima correzione. Per questo ogni risultato viene salvato in `cache/` insieme a ciò da cui
dipende:

- il file stesso; per i plugin, com'è dopo ModFix;
- la versione di questa estensione e dei motori, e la DLL stessa: due build diverse con lo stesso
  numero di versione non usano gli stessi risultati;
- le DLL del server: Ferrite, il framework (su Carbon anche gli assembly di Oxide per Ferrite), le
  altre estensioni e, per le estensioni, le DLL di Unity;
- per i plugin, i simboli con cui vengono compilati e i plugin che richiedono (`// Requires:`).

Se il file viene caricato di nuovo e niente di questo è cambiato, il risultato salvato viene usato
subito, senza nemmeno avviare il motore. Se qualcosa cambia, il file viene corretto di nuovo,
sempre dall'originale:

| Cosa cambia | Cosa viene corretto di nuovo |
|---|---|
| un plugin o un'estensione (nuova versione, una modifica) | quel file |
| un'altra estensione, aggiunta, tolta o aggiornata | tutti i plugin e tutte le estensioni, che dipendono da essa |
| un plugin richiesto con `// Requires:` | i plugin che lo richiedono |
| le DLL di Unity (un aggiornamento da Steam) | le estensioni |
| Ferrite o .NET (un aggiornamento del server), Oxide su Oxide | tutto |
| Carbon (un aggiornamento) | tutto |
| gli assembly di Oxide per Ferrite, su Carbon | tutto |
| questa estensione o i suoi motori (una nuova release) | tutto |

Un file viene corretto di nuovo anche quando la sua copia in `fixed/` è stata cancellata o
modificata, il suo resoconto cancellato, o la sua voce in `cache/` cancellata o danneggiata.

Dopo il primissimo avvio i plugin vengono corretti un'altra volta, al secondo: le estensioni contro
cui compilano sono state corrette tutte, e su Oxide passano anche dai nomi provvisori ai loro nomi
(vedi [Ordine di caricamento](#ordine-di-caricamento)). Dal terzo avvio in poi vengono dalla cache.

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

Lo stesso progetto compila due DLL, una per Oxide e una per Carbon, dagli stessi sorgenti. Ognuna
viene compilata contro le DLL del suo server, scaricate in `sdk` al primo uso:

- `sdk/oxide-ferrite-linux`: le DLL del server da Steam, Oxide per Ferrite da
  downloads.oxidemod.com;
- `sdk/carbon-ferrite-linux`: le stesse DLL del server, Carbon per Ferrite dalla sua release su
  GitHub.

Su **Windows**:

```powershell
.\Build-Extension.ps1
```

Su **Linux**:

```bash
./Build-Extension.sh
```

Oppure con server Ferrite già presenti sul disco, senza scaricare le DLL del server.

Su **Windows**:

```powershell
.\Build-Extension.ps1 -FerriteRoot D:\Servers\Ferrite -CarbonRoot D:\Servers\FerriteCarbon
```

Su **Linux**:

```bash
./Build-Extension.sh -FerriteRoot /srv/ferrite -CarbonRoot /srv/ferrite-carbon
```

`-FerriteRoot` è un server con Oxide, `-CarbonRoot` uno con Carbon. Con `-Framework Oxide` o
`-Framework Carbon` viene compilata una sola DLL, e serve solo il suo server. Le DLL vengono
scritte in `dist/Oxide.Ext.FerritePort.dll` e `dist/Carbon.Ext.FerritePort.dll`. `-Help` elenca
tutti i parametri. Su Linux funzionano anche le opzioni in stile GNU: `--help`,
`--ferrite-root /srv/ferrite`, `--carbon-root /srv/ferrite-carbon`, `--framework Carbon`.

Altri parametri:

- `-Version 1.2.3` dà una versione alla DLL; senza, è `0.0.0`. La cache sul server dipende anche
  dalla DLL stessa: una build con codice cambiato rifà le correzioni da sola, anche con la stessa
  versione.
- `-Update` aggiorna le DLL del server in `sdk` prima di compilare: serve dopo un aggiornamento di
  Rust, Oxide o Carbon.

Su Windows i motori devono esserci già: clona con `--recursive`, oppure esegui
`.\Update-Engines.ps1`. Su Linux li scaricano i lanciatori.

### Cosa serve agli script

| Strumento | Su Windows | Su Linux |
|---|---|---|
| **PowerShell 7** | da installare a mano: gli script `.ps1` girano lì dentro | cercato sul sistema o in `sdk/tools/linux-x64/pwsh`; altrimenti l'archivio ufficiale (7.7 o successivo, su .NET 11) viene scaricato lì da GitHub, con controllo SHA-256 |
| **SDK di .NET 11** | cercato sul sistema o in `sdk/tools/win-x64/dotnet-sdk`; altrimenti l'archivio ufficiale viene scaricato lì da Microsoft, con controllo SHA-512 | lo stesso, in `sdk/tools/linux-x64/dotnet-sdk` |
| **git** | da installare a mano; quando manca, `Update-Engines.ps1` dà il comando: `winget install --id Git.Git -e` | installato con il gestore di pacchetti, vedi sotto |
| **DepotDownloader** | scaricato in `sdk/tools/win-x64/depotdownloader` insieme alle DLL del server | lo stesso, in `sdk/tools/linux-x64/depotdownloader` |

A parte git e i pacchetti di sistema di Linux, sul sistema non viene installato niente: gli
strumenti portabili restano in `sdk/tools`. Ogni sistema ha la sua cartella, quindi Windows e
Linux possono lavorare sulla stessa cartella del progetto (WSL, un dual boot, una cartella di
rete). Per ripartire da zero, cancella `sdk`.

### Pacchetti di sistema su Linux

`Build-Extension.sh` e `Update-Engines.sh` preparano il sistema, poi eseguono lo script `.ps1`
con lo stesso nome e gli stessi parametri. A ogni esecuzione, tranne quando mostrano l'aiuto,
controllano:

- `git`;
- i comandi `curl`, `tar` e `gzip`, e i certificati CA;
- le librerie ICU, OpenSSL (3 o 1.1), zlib, libstdc++ e libgcc, che servono a PowerShell e a .NET.

Se manca qualcosa, lo installano con il gestore di pacchetti che trovano: `apt-get` (Debian,
Ubuntu), `dnf` o `yum` (Fedora, RHEL, Rocky, Alma), `zypper` (openSUSE) o `pacman` (Arch).

- Eseguono il gestore di pacchetti direttamente come root, altrimenti tramite `sudo`, che può
  chiedere la tua password.
- Quando non manca niente non installano niente e non hanno bisogno di privilegi.
- Se ICU non si può installare, .NET gira senza, in modalità globalization-invariant: alla
  compilazione non serve.
- È supportato solo x86_64 con glibc: non ARM, e non Alpine o gli altri sistemi basati su musl,
  per cui DepotDownloader non ha una build.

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
  Oxide.Ext.FerritePort.csproj   il progetto: ModFramework=Oxide o Carbon sceglie la DLL
  Build-Extension.ps1            compila le due DLL in dist
  Build-Extension.sh             lo stesso su Linux: prepara il sistema, poi esegue il .ps1
  Update-Engines.ps1             scarica o sposta i motori
  Update-Engines.sh              lo stesso su Linux: prepara il sistema, poi esegue il .ps1
  linux/setup.sh                 ciò che i due lanciatori Linux condividono: git, pacchetti di sistema, pwsh
  src/                           ciò che le due DLL condividono
    PortInfo.cs                    versione, motori e framework della DLL
    PluginFixes.cs                 le correzioni dei plugin
    ReferenceFixes.cs              le righe '// Reference: Unity.X' dei plugin
    AssemblyFixes.cs               le correzioni delle estensioni
    ShimCatalog.cs                 i tipi ricostruiti nei plugin, dallo shims.json dei motori
    FixCache.cs, Fingerprint.cs    la cache delle correzioni e gli hash su cui si basa
    StatusBoard.cs                 cosa è successo a ogni file: status.txt
    UnityAssemblies.cs             scarica e aggiorna le DLL di Unity
    PortConfig.cs                  config/FerritePort.json
    PortLog.cs, PortFileLog.cs     i messaggi, nel log del framework e in logs/FerritePort
    SelfRepair.cs                  rimette a posto ciò che viene cancellato mentre il server gira
    ServerPaths.cs                 le cartelle del server e quelle dell'estensione
  src/Oxide/                     solo Oxide.Ext.FerritePort.dll
    FerritePortExtension.cs        l'estensione Oxide: caricamento, versione, recupero
    LoadHooks.cs                   dove le correzioni si agganciano a Oxide
    ExtensionRescue.cs             ricarica le estensioni fallite prima di questa
    LoadedCopies.cs                le estensioni come caricate, per il compilatore
    SelfInstall.cs                 sposta l'estensione nella cartella di Oxide
    StrayExtensions.cs             sposta in oxide/extensions le estensioni scritte nella cartella di Oxide
    LogWatch.cs                    legge il log di Oxide per gli errori di caricamento, degli hook, dei timer e delle richieste web
    StatusCommand.cs               il comando ferriteport.status
  src/Carbon/                    solo Carbon.Ext.FerritePort.dll
    FerritePortCarbon.cs           pacchetto ed estensione Carbon: avvio, recupero, installazione, comando
    CarbonHooks.cs                 dove le correzioni si agganciano a Carbon
    CarbonCompatFixes.cs           completa la conversione di Carbon delle estensioni Oxide
    CarbonLibraries.cs             registra in Carbon le librerie delle estensioni
    CarbonPlugins.cs               i riferimenti e i simboli con cui Carbon compila i plugin
    CarbonLogWatch.cs              legge il log di Carbon per gli errori di caricamento, degli hook, dei timer e delle richieste web
    OxidePackage.cs                scarica gli assembly di Oxide per Ferrite che servono ai motori
  external/rust-ferrite-port/    i motori (submodule git)
  .github/                       il workflow delle release, le sue note e il changelog
```

Cartelle che git ignora: `sdk` (DLL del server e strumenti portabili), `dist` (le DLL), `work`
(file di lavoro), `bin` e `obj` (file intermedi della compilazione).

## Limiti

- **Plugin che richiedono altri plugin** (`// Requires:`): il plugin richiesto viene cercato solo
  nella cartella dei plugin. Se non c'è, i suoi tipi compaiono come errori rimasti nel resoconto,
  che lo dice. Le correzioni che non dipendono da quei tipi vengono applicate lo stesso.
- **Estensioni caricate prima di questa**, solo al suo primo avvio e, su Oxide, al primo avvio
  dopo un suo aggiornamento: quelle che si sono caricate girano senza le sue correzioni fino
  all'avvio successivo. Su Oxide, in quelle recuperate con un nome provvisorio può fallire una
  ricerca del proprio nome come testo, cosa rara. Vedi [Il primo avvio](#il-primo-avvio).
- **Estensioni aggiornate mentre il server gira**, su Oxide: la nuova versione viene spostata in
  `oxide/extensions`, ma fino al riavvio resta in uso quella già caricata. Un avviso in console lo
  ricorda. Se l'aggiornamento arriva mentre il server si spegne, dopo l'ultimo controllo, il file
  viene spostato all'avvio successivo.
- **Correzioni approssimate**: alcune funzionalità non hanno un corrispondente esatto:
  `Rigidbody.maxLinearVelocity` (la velocità può superare il limite per un passo della fisica),
  `NavMeshObstacle` (non modifica la navmesh) e, su Carbon, `GetFunction` delle librerie. Il
  resoconto le segnala, e meritano una prova in gioco.
- **Patch Harmony sui metodi asincroni del gioco**: su Ferrite alcuni metodi del gioco
  restituiscono `ValueTask`, come `CompanionServer.Handlers.MapMarkers.Execute`, e Harmony non
  riesce ad applicare una patch a quel metodo (`Method not found: '?'`), prima ancora di arrivare
  al codice del plugin. Questa estensione non può correggerlo: serve un aggiornamento del plugin o
  di Harmony in Oxide e Carbon. Il plugin si carica senza quella patch.
- **Prestazioni**: il primo plugin corretto dopo un avvio richiede qualche secondo in più,
  mentre il correttore legge le DLL del server; i successivi le riusano, finché non cambiano i
  riferimenti o i simboli della compilazione: un plugin con righe `// Reference:` diverse, o un
  nuovo gruppo di compilazione, le fa rileggere. Su Carbon il controllo come Carbon aggiunge
  un'altra lettura. I plugin presi dalla [cache](#la-cache-delle-correzioni) evitano questo
  passaggio.
- **Errori dopo il caricamento**: vengono riconosciuti da quello che Oxide, o Carbon, scrive nel
  suo log. Un errore nel codice di un'estensione le viene attribuito solo quando il messaggio la
  nomina, e solo per le estensioni che questa estensione ha cambiato.
- **Download dal server**: per le DLL di Unity il server deve raggiungere Steam, GitHub e
  downloads.oxidemod.com. Dove l'host li blocca, forniscile tu, vedi
  [Le DLL di Unity per le estensioni](#le-dll-di-unity-per-le-estensioni). Oxide per Unity viene
  scaricato senza verifica: oxidemod.com non pubblica un hash per i suoi pacchetti. Su Carbon il
  server deve raggiungere downloads.oxidemod.com anche per gli
  [assembly di Oxide per Ferrite](#gli-assembly-di-oxide-per-ferrite-su-carbon), scaricati senza
  verifica per lo stesso motivo.

## Release

Ogni versione ha il suo tag git, `vMAJOR.MINOR.PATCH`. Ogni tag inviato a GitHub avvia il
workflow `Release`, che:

- compila `Oxide.Ext.FerritePort.dll` e `Carbon.Ext.FerritePort.dll`, con la versione del tag;
- le allega a una release GitHub intitolata
  `Oxide.Ext.FerritePort and Carbon.Ext.FerritePort <tag>`, accanto agli archivi dei sorgenti che
  GitHub aggiunge;
- scrive la descrizione della release: prima le novità di quella versione, da
  `.github/changelog/<tag>.md` (che è anche il messaggio del tag annotato), poi la versione di
  rust-ferrite-port da cui vengono i motori, poi `.github/release-notes.md`, la parte uguale per
  ogni versione.

Un tag cancellato e inviato di nuovo ricostruisce la sua release da zero.

## Supporto e contributi

### Un plugin o un'estensione non funziona o non si compila

1. Apri una [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) su questo repository.
2. Allega `status.txt`, il log del giorno, il resoconto del file e, se serve, il log della console
   o `Carbon.Harmony.log`: quando e dove trovarli è spiegato in
   [Plugin o estensioni che non funzionano](#plugin-o-estensioni-che-non-funzionano).
3. Al posto del plugin o dell'estensione, metti il nome, la versione e il link alla pagina da cui
   l'hai scaricato.

**Non caricare mai nelle issue il plugin o l'estensione, né le sue copie corrette**, soprattutto se
è a pagamento: una issue è pubblica, e il file appartiene al suo autore.

Se per le prove serve l'originale, te lo chiediamo noi in privato:

- se hai aperto una issue, ti contattiamo da lì per fartelo mandare in privato;
- se ci hai scritto su Discord, con un messaggio privato su Discord.

> **Il file viene usato solo per le prove e poi cancellato.**

### Domande e contatto privato

Per domande, apri una [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) su questo
repository, oppure scrivimi in privato su Discord, **Scalbox**: <https://scalbox.com/discord>.

### Contributi

> **Cerchiamo volontari per test e sviluppo.**

Come puoi aiutare:

- **Test:** prova plugin ed estensioni sul tuo server Ferrite, con Oxide o con Carbon, e segnala
  cosa non funziona (vedi
  [Un plugin o un'estensione non funziona o non si compila](#un-plugin-o-unestensione-non-funziona-o-non-si-compila));
- **Sviluppo:** correzioni e funzionalità nuove, in C#.

Per proporti, apri una issue o scrivimi su Discord, **Scalbox**: <https://scalbox.com/discord>.

## Codice di terzi

I plugin e le estensioni che questa estensione corregge sono prodotti di altri. Le copie salvate
in `data/FerritePort`, su Oxide come su Carbon, sono copie modificate:

- usale solo sul tuo server;
- non ridistribuirle.

## Licenza

[MIT](LICENSE).

## Crediti

Sviluppato con l'aiuto di [Claude Code](https://claude.com/claude-code).
