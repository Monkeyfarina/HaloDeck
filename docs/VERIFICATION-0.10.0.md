# FarinaBook 0.10.0 · Windows 11 x64

[Compatibility matrix / Tabella dei modelli](WINDOWS-COMPATIBILITY.md) · [Report a result / Segnala un risultato](https://github.com/Monkeyfarina/Farinabook-hub/issues/new?template=compatibility.md)

## Scope / Ambito

The 0.10.0 beta was checked on Windows 11 x64. Read-only detection identified MacBookPro16,1, the Apple T2 display, VBoxUSB and the lighting interface. The live Touch Bar kept running 0.9.0. All 0.10.0 rendering used simulated data. Physical touch alignment, Fn, lid resume and a second touchscreen remain unverified for this build.

La diagnosi in sola lettura ha identificato il MacBookPro16,1, il display Apple T2, VBoxUSB e l’interfaccia di illuminazione. Sulla barra fisica è rimasta in esecuzione la 0.9.0. Le prove grafiche della 0.10.0 hanno usato dati simulati. Restano da verificare su hardware i tocchi, Fn, la riapertura del coperchio e un secondo schermo touch.

## Before release / Prima della pubblicazione

| Check / Prova | Result / Esito |
| --- | --- |
| Desktop and hardware builds / Compilazioni desktop e hardware | 119 checks passed in each build, plus Fn and favorite strip tests / 119 controlli superati per ciascuna variante, oltre a Fn e scorrimento |
| Layouts / Formati | 14 image pairs matched across the common 2008 × 60 area, including meeting, video and Fn / 14 coppie di immagini identiche nell’area comune |
| Integrated desktop / Barra integrata | Both widths opened and stopped in one isolated process / Apertura e chiusura di entrambi i formati nello stesso processo di prova |
| Meeting Mode | 10 browser tests and 5 simulated desktop states passed / Superati 10 test browser e 5 stati simulati del client desktop |
| Installer / Installazione | English and Italian installation, upgrade in place, offline checks and uninstall in an isolated folder. An unrelated file was preserved / Installazione nelle due lingue, aggiornamento e rimozione in una cartella isolata con conservazione di un file estraneo |
| Packaged sources / Sorgenti | Verified against the working tree. Hardware build compiled from the packaged sources with seven separately cached, hash-checked upstream files / Verificati e ricompilati con sette file esterni separati, controllati tramite hash |

The isolated installer skips system integration. Browser host registration, login startup, driver configuration and the online first build were outside this run. The installer contains the desktop build and source code. The optional physical transport is compiled locally.

L’installer isolato evita le integrazioni di sistema. In questa prova non sono stati verificati registrazione nei browser, avvio all’accesso, configurazione dei driver o primo download online. L’installer contiene la versione desktop e i sorgenti. Il modulo fisico opzionale viene compilato sul PC.

## Fixed during review / Correzioni

- Drop queued input when the displayed page changes, the display is reconfigured or pointer capture is lost. Cancel stale input across sleep and USB reconnect.
- Cancel virtual Esc when focus changes, the finger leaves the key or the release arrives after five seconds.
- Require a known T2 model and one healthy, correctly bound display before local hardware setup. Check again at the end of the build.
- Annullamento dei tocchi pendenti al cambio di pagina, alla riconfigurazione dello schermo, alla perdita del puntatore, dopo lo standby e alla riconnessione USB.
- Annullamento di Esc al cambio di finestra, se il dito esce dal tasto o se il rilascio arriva dopo cinque secondi.
- Verifica del modello T2 e di un singolo display con driver corretto prima e dopo la compilazione locale.

## Reproduce / Ripeti le verifiche

See [build instructions](../setup/README.md). Run from the repository root in PowerShell 7 on Windows 11 x64 with the .NET 10 SDK and Node.js installed.

```powershell
node --test tests/meetings.test.cjs
dotnet run --project tests/MeetingFixture.csproj -c Release
./setup/Test.ps1 -Installer ./bin/release/FarinaBook-Setup.exe
```

The installer test runs the desktop checks, including the two simulated panel widths. For a separately compiled hardware build run `FarinaBook.exe --self-test`, `HaloDeck.exe --test` and `HaloDeck.exe --test --wide` in its output folder. None of these commands takes ownership of the physical Touch Bar.
