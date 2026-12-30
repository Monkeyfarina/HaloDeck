# FarinaBook 0.11.0 · Experimental Windows beta

## Tested

- Windows 11 x64, Intel MacBookPro16,1. The physical 2008 × 60 panel connected and reported five favorites. A local simulated Webex picture-in-picture meeting switched the physical renderer from Home to Meeting Mode and back to Home. No invitation was opened and no mic, camera or call controls were activated.
- Both renderer builds passed 154 checks plus Fn state and favorite scrolling checks. Tests included invalid invitation formats, Windows user protection and corrupted data, keyboard target restrictions, focus timing, slider geometry, game exclusions, session changes, USB setup and stale input.
- The PDF test created a three-page synthetic file. A separate local window fixture verified page changes, preview before release, zoom, bookmark return and cleanup when closing the reader.
- Ten browser tests passed. A separate desktop fixture recognized five simulated meeting states. The extension and its site permissions are unchanged.
- Windows installer checks passed in English and Italian, including upgrade and removal in an isolated folder. The hardware build was recompiled offline using the packaged project sources and seven verified external files. The installer contains the desktop build and original sources.
- The desktop and hardware previews include all seven Tools layouts. The active desktop audio session is identified again before applying a slider change.

## Limits

Physical touches, lid resume, Fn hardware events, the Webex sign-in and join flow, live mixing, real Office sessions, games and anti-cheat compatibility still need manual verification with this release. No other Mac models or external touchscreens were physically tested. The isolated setup test skips browser registration, sign-in startup and USB configuration. The installer is unsigned.

## Italiano

Su MacBookPro16,1 abbiamo verificato la connessione del display fisico 2008 × 60, cinque preferiti caricati e la sequenza Home → riunione simulata → Home. Non è stato aperto alcun invito. Le prove in italiano e inglese hanno incluso 154 controlli automatici per variante, il lettore PDF con un documento sintetico, dieci test del browser, cinque stati del client desktop e installazione e rimozione in una cartella isolata.

Restano da provare manualmente i tocchi, Fn e la sospensione su questa versione, l'ingresso in una chiamata, il mixer con audio reale, Office, i giochi e altri modelli di Mac. Nessuna certificazione anti-cheat. L'installer non è firmato.

## Reproduce / Ripeti i controlli

Follow the [build guide](../setup/README.md) with PowerShell 7, .NET 10 and Node.js. The native PDF check uses Windows.Data.Pdf.

```powershell
node --test tests/meetings.test.cjs
dotnet run --project tests/MeetingFixture.csproj -c Release
./setup/Test.ps1 -Installer ./bin/release/FarinaBook-Setup.exe
```

[Tools / Strumenti](TOOLS.md) · [Compatibility / Compatibilità](WINDOWS-COMPATIBILITY.md) · [Report a result / Segnala un risultato](https://github.com/Monkeyfarina/Farinabook-hub/issues/new?template=compatibility.md)
