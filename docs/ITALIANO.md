# HaloDeck in italiano

Quadro comandi per la Touch Bar dei MacBook Pro Intel con Windows e Boot Camp. Versione per sviluppatori.

## Prova senza driver

Su Windows x64 con .NET 10 SDK apri PowerShell nella cartella del progetto.

```powershell
dotnet publish src/HaloDeck.csproj -c Release -o bin/preview
dotnet bin/preview/HaloDeck.dll --test
Get-Content bin/preview/status.txt
```

Le anteprime PNG e il risultato dei test si trovano in `bin/preview`. La prova termina dopo aver generato le immagini. Per il pannello fisico leggi [preparazione e ripristino](HARDWARE.md).

## Comandi

Tocca la griglia, scegli le app preferite in ordine e premi **Salva**. Le prime quattro app appaiono sulla Home. Scorri sulle icone per accedere alle altre cinque. La freccia apre il menu con temi, sistema e tasti funzione.

La vista video si apre automaticamente quando il lettore comunica la riproduzione a Windows. Trascina il cursore per cambiare posizione. Alcuni siti consentono solo la lettura del tempo.

La tastiera e lo speaker aprono i rispettivi cursori. Il microfono controlla il dispositivo di registrazione predefinito. Il pulsante della webcam richiede conferma e disabilita o riabilita la FaceTime HD compatibile per tutte le applicazioni.

## Riservatezza

La miniatura del browser è facoltativa. Solo con `--browser-preview` HaloDeck può mostrare in memoria un ritaglio centrale della finestra Chrome o Edge durante lo scorrimento. Può includere altri elementi visibili. Evita di pubblicare i file dei preferiti e i log.

La [licenza MIT](../LICENSE) riguarda i sorgenti originali. I componenti hardware esterni hanno [condizioni separate](../NOTICE.md).
