![Farina Hub, la Touch Bar del Mac su Windows](hub-it.png)

<div align="center">

[**Scarica per Windows x64**](https://github.com/Monkeyfarina/Farinabook-hub/releases/download/v0.13.0/FarinaBook-Setup.exe) · [**English**](../README.md) · [Note e SHA-256](https://github.com/Monkeyfarina/Farinabook-hub/releases/tag/v0.13.0) · [Compatibilità](WINDOWS-COMPATIBILITY.md)

</div>

# Farina Hub

Farina Hub è il pannello della suite **FarinaBook** per MacBook Pro Intel con Windows 11. Premi **Win+A** per aprirlo accanto alle impostazioni rapide. Sulla Touch Bar puoi passare fra finestre, regolare il volume di una singola app e controllare una riunione.

> [!IMPORTANT]
> **La 0.13.0 è una beta sperimentale senza firma digitale.** Scegli la lingua nell'installer e prova **Win+A → Touch Bar → Farina Hub Desktop**. I driver restano invariati. La barra fisica richiede una [preparazione separata](HARDWARE.md) e una nuova compilazione locale dopo l'aggiornamento. Le prove fisiche riguardano il MacBookPro16,1.

## Componi la tua barra

In **Win+A → Funzioni** trovi **32 strumenti**, 19 attivi alla prima installazione. Cerca una funzione e apri la scheda per configurarla. In **FarinaStudio** trascina le schede in gruppi di cinque. Sulla Touch Bar scorri per cambiare pagina e tieni premuta una scheda per aprire le opzioni. I preferiti della Home restano separati.

![Pannello Funzioni in italiano](features-it.png)

[Elenco delle 32 funzioni](HUB.md#32) · [Privacy e opzioni](HUB.md#italiano) · [Controlli della beta](VERIFICATION-0.13.0.md)

## Due volumi sulla stessa pagina

![Volume di sistema e volume di Brave](mixer-it.png)

Tocca il volume nella Home. Il cursore azzurro regola il sistema e quello verde l'app selezionata. Le frecce cambiano app. Tocca il nome per silenziarla.

## Lavoro e gioco

![Comandi per ChatGPT e Codex](ai-it.png)

**AI Pro** offre scorciatoie per l'app desktop compatibile con ChatGPT e Codex. Modifica un modello, scegli Copia e incollalo tu. I comandi per browser, Office e PDF seguono la finestra attiva. Le riunioni riconosciute hanno la precedenza.

![Sessione di gioco con timer, batteria, CPU e volume](game-it.png)

**Gaming Mode** mostra tempo di gioco, batteria, CPU e mixer. **FarinaPower** cambia piano energetico Windows soltanto dopo conferma. Gaming ripristina il piano originale. I profili non impongono limiti hardware in watt.

## La musica sulla barra

![Esempio del lettore con AirPods](music.png)

Tocca la nota per visualizzare copertina e comandi. Il volume apre il pannello AirPods quando le cuffie sono selezionate. Le riunioni riconosciute hanno la precedenza. Le immagini usano dati di esempio.

[Guida a Musica e AirPods](MUSIC.md#italiano) · Rumore e rilevamento conversazione richiedono il servizio NTPods compatibile. Il driver attuale richiede protezioni di avvio ridotte. FarinaBook non lo installa. Integrazione verificata con dati simulati.

## Organizza i preferiti

Tieni ferma un'icona per **0,52 secondi**. Quando si evidenzia, trascinala nella nuova posizione e rilasciala. Resta vicino al bordo del gruppo per scorrere alle altre icone. Uno swipe rapido scorre senza riordinare. Puoi usare anche la pagina completa con nove posti.

## Strumenti

![PDF, mixer, focus, gioco e preparazione alla chiamata](tools-it.png)

[Apri la guida a PDF, Office, gioco e scorciatoie Webex](TOOLS.md#italiano).

## Riunioni su Touch Bar e Win+A

![Anteprima della Touch Bar con una chiamata Webex simulata](meeting-it.png)

Porta in primo piano la schermata di ingresso o la chiamata. La Touch Bar mostra i comandi riconosciuti per microfono, video, condivisione e mano. Per uscire tieni premuto **Esci** per 1,8 secondi e rilascia sullo stesso tasto. Premi **Win+A** per gli altri comandi.

Abbiamo verificato il rilevamento con **Webex desktop** e **Google Meet su Brave**. Per le riunioni sul web carica l’[estensione inclusa nell’installer](MEETINGS.md#italiano). Teams, Zoom, Chrome ed Edge restano da provare in riunioni reali.

## Touch Bar e Fn

Su un Mac già [predisposto con USB/IP](HARDWARE.md), apri **Win+A → Touch Bar → Configura**. Conferma la compilazione sul PC. Servono Internet e circa 2 GB liberi. L’installer non modifica i driver Apple. Dopo un aggiornamento ripeti la configurazione hardware.

Il tasto fisico Fn richiede **Farina Hub Fn - Attiva** nel menu Start e la conferma di amministratore. Il componente è facoltativo e separato. Per disattivarlo scegli **Farina Hub Fn - Rimuovi**. La suite funziona anche senza Fn. Fotocamera, retroilluminazione e gesti dipendono dall’hardware e dai driver disponibili.

## Recuperare i preferiti

Se la lista è illeggibile, FarinaBook prova a caricare la copia precedente e mostra un avviso. Verifica le app prima di salvare. I file `preferiti.json.bak` e `preferiti.json.damaged` possono contenere percorsi personali. Conserva una copia separata prima di intervenire manualmente.

## Aggiornamento e rimozione

Se usi HaloDeck 0.1.3, chiudilo e disattiva eventuali avvii automatici personalizzati. I preferiti restano in `%LOCALAPPDATA%\HaloDeck\Data`. Non pubblicare questa cartella perché può contenere percorsi personali.

Per uscire apri **Win+A → ingranaggio → Esci da FarinaBook**. Per rimuovere la suite usa App installate in Windows. La rimozione non ripristina i driver Apple.

## Un giro sulla Touch Bar

![Menu italiano con Preferiti, Funzioni, Musica, Video, Sistema, F1–F12 e Tema](menu-it.png)

### Le tue app, nell’ordine che scegli

![Home con griglia delle app, riproduzione e controlli di sistema](home.png)

Tocca la griglia, scegli fino a nove app e premi **Salva**. Le prime quattro compaiono sulla Home. Scorri verso sinistra sulle icone per vedere le altre. La linea sotto le app ti indica dove sei.

### Trova il punto giusto del video

![Barra video con tempo trascorso, durata e pulsante per avanzare di 15 secondi](video.png)

Quando avvii un video in un lettore compatibile, la barra di avanzamento si apre da sola. Trascina il cursore, tocca **+15 s** per saltare in avanti oppure **Home** per tornare ai comandi principali. Alcuni siti comunicano solo il titolo o la durata. Il browser può anche segnalare un brano musicale come video.

### Regola la luminosità dello schermo

![Cursore della luminosità dello schermo al 42 per cento](display.png)

Tocca il sole sulla Home e trascina il cursore. Il display integrato deve supportare il controllo della luminosità da Windows. Dopo la sospensione o la chiusura del coperchio, Farina Hub prova a riconnettersi automaticamente. Se la barra è spenta, toccala una volta per riattivarla.

### Regola la luce della tastiera

![Cursore della retroilluminazione al 65 per cento](light.png)

Tocca la tastiera, trascina il cursore e solleva il dito per impostare la luminosità. Per piccoli aggiustamenti usa **−** e **+**. L’altoparlante sulla Home apre un cursore analogo per il volume.

### Tieni premuto Fn per mostrare F1–F12

Con la Touch Bar già configurata, apri **Farina Hub Fn - Attiva** dal menu Start e conferma la richiesta di amministratore. Tieni premuto il tasto fisico **Fn** per visualizzare F1–F12. Quando lo rilasci, ritrovi la pagina precedente, anche durante un video o la regolazione della luminosità.

Il componente facoltativo si avvia a ogni accesso con privilegi elevati e ascolta due notifiche del driver Apple. Farina Hub continua a funzionare con i normali permessi utente. La funzione è stata provata solo su MacBookPro16,1 con Windows 11. Per disattivarla apri **Farina Hub Fn - Rimuovi** dal menu Start prima di disinstallare la suite.

### Apri i tasti funzione dal menu

![Fila completa da F1 a F12 con tasto Home a sinistra](keys.png)

Tocca la freccia sulla Home e scegli **F1 – F12**. Per tornare indietro trovi sempre **Home** a sinistra. Nello stesso menu puoi consultare i dati di sistema e scegliere tra i temi Oceano, Salvia e Sabbia.

## Prova Farina Hub

Per compilare i sorgenti senza installer, installa il [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) su Windows. [Scarica i sorgenti](https://github.com/Monkeyfarina/Farinabook-hub/archive/refs/heads/main.zip), estrai lo ZIP e apri PowerShell nella cartella che contiene `src`.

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
| Segnalare un problema | [Apri una segnalazione](https://github.com/Monkeyfarina/Farinabook-hub/issues) indicando modello del Mac, versione di Windows e passaggi per riprodurre il problema. |

Il prototipo è stato provato su **MacBookPro16,1** con pannello da **2008 × 60** pixel e Windows 11. La versione pubblica per il pannello fisico è stata compilata con sorgenti esterni. La compatibilità con altri modelli resta da verificare.

## Privacy e dispositivi

- In **Riunione**, microfono e video usano i comandi della chiamata. Il cursore regola il volume di sistema.
- Nella **Home**, **Microfono** silenzia l’ingresso predefinito. Le app che usano altri ingressi possono continuare a registrare.
- Nella **Home**, **Webcam** chiede conferma a Windows per disabilitare o riabilitare la FaceTime HD compatibile in tutte le app. La barra rossa indica un dispositivo disattivato o silenziato. L’icona bianca indica che il dispositivo è disponibile.
- **Anteprima del browser** è disattivata di default. Con `--browser-preview`, quando trascini il cursore e il titolo corrisponde al contenuto, Farina Hub può mostrare un ritaglio centrale della finestra Chrome o Edge in primo piano. Il ritaglio resta in memoria e può includere altri elementi della pagina. I video protetti possono apparire neri.
- **File locali** come i log e i preferiti possono contenere percorsi personali. Evita di allegarli alle segnalazioni pubbliche.

---

Il codice originale di Farina Hub è disponibile con [licenza MIT](../LICENSE). I componenti hardware esterni hanno [condizioni separate](../NOTICE.md). Farina Hub è un progetto indipendente, senza affiliazione con Apple o Microsoft.
