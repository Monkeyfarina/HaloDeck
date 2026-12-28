# FarinaBook per Windows 11

[Scarica FarinaBook-Setup.exe](https://github.com/Monkeyfarina/HaloDeck/releases/download/v0.9.0/FarinaBook-Setup.exe) · [Note e SHA-256](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.9.0) · [English](../README.md)

Un solo installer per il pannello Win+A, il trackpad, i gesti e HaloDeck. La versione 0.9.0 è una beta per Windows 11 x64 e non ha una firma digitale.

1. Scegli **Italiano** e decidi se avviare FarinaBook all’accesso.
2. Avvia **FarinaBook** da Start. Premi **Win+A** o fai clic sull’area del volume. La colonna si apre accanto alle impostazioni rapide. Per chiuderla basta chiudere il pannello Windows.
3. Apri **Trackpad** per regolare i gesti. Uno scorrimento orizzontale lungo con due dita invia Indietro o Avanti alle app compatibili. I browser con gesti nativi sono esclusi.
4. In **HaloDeck** scegli **Anteprima** per provare la barra sullo schermo. Per usare la Touch Bar fisica chiudi prima l’anteprima e gli altri gestori della barra.

## Nuova beta sperimentale · 0.11.0

[Scarica la beta](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.11.0) · [Guida a Strumenti](TOOLS.md#italiano) · [Verifiche](VERIFICATION-0.11.0.md)

![Strumenti sulla Touch Bar con lettore PDF, mixer, timer, gioco e preparazione per le chiamate](tools-it.png)

Apri **Win+A → Strumenti** o tocca **‹ → Strumenti** dalla Home. Trascina il cursore per vedere le miniature dei PDF, regola il volume di una sola app, avvia un timer silenzioso o controlla i dispositivi prima di una call. Puoi salvare un invito Webex con la sua icona. Sono incluse pagine automatiche per alcune app Office desktop, PDF e giochi.

La beta senza firma digitale sostituisce la versione installata e richiede una nuova compilazione locale del modulo fisico. Il download in alto resta la 0.9.0. Consulta la [tabella dei modelli](WINDOWS-COMPATIBILITY.md) prima di aggiornare.

## Beta sperimentale precedente · 0.10.0

[Prova la beta sperimentale](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.10.0) · [Controlla il tuo modello](WINDOWS-COMPATIBILITY.md#italiano) · [Segnala il risultato](https://github.com/Monkeyfarina/HaloDeck/issues/new?template=compatibility.md)

Apri **Win+A → HaloDeck → Compatibilità** per vedere la diagnosi locale. Decidi tu se condividerla. La beta aggiunge Esc sulla barra larga e la scelta dello schermo esteso in modalità desktop. I profili T2 sono stati provati offline. Sui Mac T1 è disponibile HaloDeck Desktop. Ci aiutano anche le segnalazioni di prove riuscite.

Il download in alto resta la 0.9.0. La beta sperimentale è priva di firma digitale, sostituisce la versione installata e richiede una nuova compilazione locale del modulo fisico. Conserva l'installer precedente.

## Riunioni su Touch Bar e Win+A

![Anteprima della Touch Bar con una chiamata Webex simulata](meeting.png)

Porta in primo piano la schermata di ingresso o la chiamata. La Touch Bar mostra i comandi riconosciuti per microfono, video, condivisione e mano. Per uscire tieni premuto **Esci** per 1,2 secondi e rilascia sullo stesso tasto. Premi **Win+A** per gli altri comandi.

Abbiamo verificato il rilevamento con **Webex desktop** e **Google Meet su Brave**. Per le riunioni sul web carica l’[estensione inclusa nell’installer](MEETINGS.md#italiano). Teams, Zoom, Chrome ed Edge restano da provare in riunioni reali.

## Touch Bar e Fn

Su un Mac già [predisposto con USB/IP](HARDWARE.md), apri **Win+A → HaloDeck → Configura**. Conferma la compilazione sul PC. Servono Internet e circa 2 GB liberi. L’installer non modifica i driver Apple. Dopo un aggiornamento ripeti la configurazione hardware.

Il tasto fisico Fn richiede **HaloDeck Fn - Attiva** nel menu Start e la conferma di amministratore. Il componente è facoltativo e separato. Per disattivarlo scegli **HaloDeck Fn - Rimuovi**. La suite funziona anche senza Fn. Fotocamera, retroilluminazione e gesti dipendono dall’hardware e dai driver disponibili.

## Recuperare i preferiti

Se la lista è illeggibile, FarinaBook prova a caricare la copia precedente e mostra un avviso. Verifica le app prima di salvare. I file `preferiti.json.bak` e `preferiti.json.damaged` possono contenere percorsi personali. Conserva una copia separata prima di intervenire manualmente.

## Aggiornamento e rimozione

Se usi HaloDeck 0.1.3, chiudilo e disattiva eventuali avvii automatici personalizzati. I preferiti restano in `%LOCALAPPDATA%\HaloDeck\Data`. Non pubblicare questa cartella perché può contenere percorsi personali.

Per uscire apri **Win+A → ingranaggio → Esci da FarinaBook**. Per rimuovere la suite usa App installate in Windows. La rimozione non ripristina i driver Apple.

## Un giro sulla Touch Bar

![Menu italiano con Preferiti, Riproduzione, Sistema, F1–F12 e Tema](menu-it.png)

### Le tue app, nell’ordine che scegli

![Home con griglia delle app, riproduzione e controlli di sistema](home.png)

Tocca la griglia, scegli fino a nove app e premi **Salva**. Le prime quattro compaiono sulla Home. Scorri verso sinistra sulle icone per vedere le altre. La linea sotto le app ti indica dove sei.

### Trova il punto giusto del video

![Barra video con tempo trascorso, durata e pulsante per avanzare di 15 secondi](video.png)

Quando avvii un video in un lettore compatibile, la barra di avanzamento si apre da sola. Trascina il cursore, tocca **+15 s** per saltare in avanti oppure **Home** per tornare ai comandi principali. Alcuni siti comunicano solo il titolo o la durata. Il browser può anche segnalare un brano musicale come video.

### Regola la luminosità dello schermo

![Cursore della luminosità dello schermo al 42 per cento](display.png)

Tocca il sole sulla Home e trascina il cursore. Il display integrato deve supportare il controllo della luminosità da Windows. Dopo la sospensione o la chiusura del coperchio, HaloDeck prova a riconnettersi automaticamente. Se la barra è spenta, toccala una volta per riattivarla.

### Regola la luce della tastiera

![Cursore della retroilluminazione al 65 per cento](light.png)

Tocca la tastiera, trascina il cursore e solleva il dito per impostare la luminosità. Per piccoli aggiustamenti usa **−** e **+**. L’altoparlante sulla Home apre un cursore analogo per il volume.

### Tieni premuto Fn per mostrare F1–F12

Con la Touch Bar già configurata, apri **HaloDeck Fn - Attiva** dal menu Start e conferma la richiesta di amministratore. Tieni premuto il tasto fisico **Fn** per visualizzare F1–F12. Quando lo rilasci, ritrovi la pagina precedente, anche durante un video o la regolazione della luminosità.

Il componente facoltativo si avvia a ogni accesso con privilegi elevati e ascolta due notifiche del driver Apple. HaloDeck continua a funzionare con i normali permessi utente. La funzione è stata provata solo su MacBookPro16,1 con Windows 11. Per disattivarla apri **HaloDeck Fn - Rimuovi** dal menu Start prima di disinstallare HaloDeck.

### Apri i tasti funzione dal menu

![Fila completa da F1 a F12 con tasto Home a sinistra](keys.png)

Tocca la freccia sulla Home e scegli **F1 – F12**. Per tornare indietro trovi sempre **Home** a sinistra. Nello stesso menu puoi consultare i dati di sistema e scegliere tra i temi Oceano, Salvia e Sabbia.

## Prova HaloDeck

Per compilare i sorgenti senza installer, installa il [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) su Windows. [Scarica i sorgenti](https://github.com/Monkeyfarina/HaloDeck/archive/refs/heads/main.zip), estrai lo ZIP e apri PowerShell nella cartella che contiene `src`.

```powershell
dotnet publish src/HaloDeck.csproj -c Release -o bin/preview
dotnet bin/preview/HaloDeck.dll --test
Get-Content bin/preview/status.txt
```

Se leggi **Offline OK**, apri `bin/preview` per vedere le anteprime PNG. Il programma si chiude dopo aver verificato lo scorrimento delle icone, i limiti dei cursori e la disposizione dei tasti funzione.

| Cosa vuoi fare? | Dove andare |
| --- | --- |
| Usare il pannello fisico | [Configurazione e ripristino in inglese](HARDWARE.md) |
| Verificare le licenze dei componenti | [Note sulle dipendenze](../NOTICE.md) |
| Segnalare un problema | [Apri una segnalazione](https://github.com/Monkeyfarina/HaloDeck/issues) indicando modello del Mac, versione di Windows e passaggi per riprodurre il problema. |

Il prototipo è stato provato su **MacBookPro16,1** con pannello da **2008 × 60** pixel e Windows 11. La versione pubblica per il pannello fisico è stata compilata con sorgenti esterni. La compatibilità con altri modelli resta da verificare.

## Privacy e dispositivi

- In **Riunione**, microfono e video usano i comandi della chiamata. Il cursore regola il volume di sistema.
- Nella **Home**, **Microfono** silenzia l’ingresso predefinito. Le app che usano altri ingressi possono continuare a registrare.
- Nella **Home**, **Webcam** chiede conferma a Windows per disabilitare o riabilitare la FaceTime HD compatibile in tutte le app. La barra rossa indica un dispositivo disattivato o silenziato. L’icona bianca indica che il dispositivo è disponibile.
- **Anteprima del browser** è disattivata di default. Con `--browser-preview`, quando trascini il cursore e il titolo corrisponde al contenuto, HaloDeck può mostrare un ritaglio centrale della finestra Chrome o Edge in primo piano. Il ritaglio resta in memoria e può includere altri elementi della pagina. I video protetti possono apparire neri.
- **File locali** come i log e i preferiti possono contenere percorsi personali. Evita di allegarli alle segnalazioni pubbliche.

---

Il codice originale di HaloDeck è disponibile con [licenza MIT](../LICENSE). I componenti hardware esterni hanno [condizioni separate](../NOTICE.md). HaloDeck è un progetto indipendente, senza affiliazione con Apple o Microsoft.
