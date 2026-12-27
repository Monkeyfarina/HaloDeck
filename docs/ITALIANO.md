<p align="center">
  <img src="cover.png" width="100%" alt="HaloDeck — Touch Bar per Windows">
</p>

<h3 align="center">La Touch Bar del tuo MacBook Pro, anche su Windows.</h3>

<p align="center">
  <a href="../README.md">English</a> &nbsp; · &nbsp;
  <a href="#prova-halodeck">Prova HaloDeck</a> &nbsp; · &nbsp;
  <a href="HARDWARE.md">Configurazione hardware</a> &nbsp; · &nbsp;
  <a href="../LICENSE">Licenza MIT</a>
</p>

Con HaloDeck puoi aprire le tue app, spostarti in un video e regolare la luce dei tasti dalla Touch Bar del MacBook Pro Intel con Windows e Boot Camp. Quando scorri tra i preferiti, i comandi della musica e del volume restano al loro posto.

## [Scarica HaloDeck per Windows x64 ↓](https://github.com/Monkeyfarina/HaloDeck/releases/download/v0.1.3/HaloDeck-Setup.exe)

**Beta 0.1.3** · [Note di versione e SHA-256](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.1.3)

1. Apri **HaloDeck-Setup.exe** e scegli **Italiano** o **English**, poi premi **Installa**. Per cambiare lingua riesegui il programma di installazione. I preferiti rimangono salvati. Windows potrebbe avvisarti che questa beta non ha una firma digitale.
2. Apri **HaloDeck Desktop** per usare la barra sullo schermo. Trascina le icone con il mouse. Al posto della luminosità della tastiera trovi **Fn**.
3. Se hai già [configurato la Touch Bar con USB/IP](HARDWARE.md), chiudi Desktop e gli altri gestori della barra. Apri **HaloDeck Touch Bar** dal menu Start. Al primo avvio servono Internet e circa 2 GB di spazio per compilare il supporto hardware sul PC.

Il programma non cambia i driver Apple. Per uscire dalla modalità fisica usa il menu dell’icona nell’area di notifica. Per disinstallare chiudi HaloDeck e apri **Impostazioni → App → App installate**. I preferiti rimangono in `%LOCALAPPDATA%\HaloDeck\Data`.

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

- **Microfono** silenzia l’ingresso predefinito. Le app che usano altri ingressi possono continuare a registrare.
- **Webcam** chiede conferma a Windows per disabilitare o riabilitare la FaceTime HD compatibile in tutte le app. La barra rossa indica un dispositivo disattivato o silenziato. L’icona bianca indica che il dispositivo è disponibile.
- **Anteprima del browser** è disattivata di default. Con `--browser-preview`, quando trascini il cursore e il titolo corrisponde al contenuto, HaloDeck può mostrare un ritaglio centrale della finestra Chrome o Edge in primo piano. Il ritaglio resta in memoria e può includere altri elementi della pagina. I video protetti possono apparire neri.
- **File locali** come i log e i preferiti possono contenere percorsi personali. Evita di allegarli alle segnalazioni pubbliche.

---

Il codice originale di HaloDeck è disponibile con [licenza MIT](../LICENSE). I componenti hardware esterni hanno [condizioni separate](../NOTICE.md). HaloDeck è un progetto indipendente, senza affiliazione con Apple o Microsoft.
