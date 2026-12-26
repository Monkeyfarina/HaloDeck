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

> [!NOTE]
> **Anteprima per sviluppatori** con interfaccia italiana, per Windows x64 e .NET 10. Puoi generare le schermate di prova senza cambiare driver. Per usare il pannello fisico serve una compilazione separata.

## Un giro sulla Touch Bar

### Le tue app, nell’ordine che scegli

![Home con griglia delle app, riproduzione e controlli di sistema](home.png)

Tocca la griglia, scegli fino a nove app e premi **Salva**. Le prime quattro compaiono sulla Home. Scorri verso sinistra sulle icone per vedere le altre. La linea sotto le app ti indica dove sei.

### Trova il punto giusto del video

![Barra video con tempo trascorso, durata e pulsante per avanzare di 15 secondi](video.png)

Quando avvii un video in un lettore compatibile, la barra di avanzamento si apre da sola. Trascina il cursore, tocca **+15 s** per saltare in avanti oppure **Home** per tornare ai comandi principali. Alcuni siti comunicano solo il titolo o la durata. Il browser può anche segnalare un brano musicale come video.

### Regola la luce della tastiera

![Cursore della retroilluminazione al 65 per cento](light.png)

Tocca la tastiera, trascina il cursore e solleva il dito per impostare la luminosità. Per piccoli aggiustamenti usa **−** e **+**. L’altoparlante sulla Home apre un cursore analogo per il volume.

### Ritrova i tasti funzione

![Fila completa da F1 a F12 con tasto Home a sinistra](keys.png)

Tocca la freccia sulla Home e scegli **F1 – F12**. Per tornare indietro trovi sempre **Home** a sinistra. Nello stesso menu puoi consultare i dati di sistema e scegliere tra i temi Oceano, Salvia e Sabbia.

## Prova HaloDeck

Installa il [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) su Windows. [Scarica i sorgenti](https://github.com/Monkeyfarina/HaloDeck/archive/refs/heads/main.zip), estrai lo ZIP e apri PowerShell nella cartella che contiene `src`.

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
