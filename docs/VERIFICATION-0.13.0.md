# Farina Hub 0.13.0 · Release checks

**Public beta** · FarinaBook for Windows 11 x64, file version 0.13.0.2. The Windows installer is unsigned.

[English](#english) · [Italiano](#italiano) · [32 features](HUB.md)

## English

### Fixes from the review

| Area | What changed |
| --- | --- |
| Touch input | A swipe or module transition invalidates queued touches even when both screens have the same page number. |
| Desktop shortcut | Farina Hub Desktop starts the integrated simulator or signals the running suite. The previous shortcut could bypass module settings and meeting state. |
| App lifecycle | Quitting from Win+A closes the feature window, including when minimized. Desktop launch requests no longer start a prepared hardware build instead. |
| Privacy | Public artwork uses a sample panel. Generating new previews no longer starts the live hardware refresh. The optional music remote now checks the private IPv4 subnet and cancels pending connections at shutdown. |
| Compatibility | Updated hardware build markers, installer versions, guide links and the optional update checker. Previous internal filenames and the data directory are retained. |
| Interface | Replaced the duplicate English Tools buttons with Features and Tools. Unified the panel, switches, launcher and desktop icon under Farina Hub. |

### Results

- **419 checks on each build** for the physical and desktop versions. The same checks passed with the installed runtime and with a hardware rebuild from the packaged source using local dependencies. Simulations covered Fn, touch transitions, swipe, the 32 switches, unsupported actions, settings, layout and call priority.
- **10 browser tests** passed. The two desktop layouts, 2008 × 60 and 2170 × 60, also passed offline rendering tests. The PDF reader, audio pages and meeting previews were exercised with test data.
- **Installer** passed isolated installation in English and Italian, bundled-source checks, optional Fn payload verification and uninstall. An unrelated test file survived uninstall. The isolated path skips shortcut creation, native host registration and sign-in changes.
- **Reference Mac** verified that the 2008 × 60 panel on MacBookPro16,1 resumed sending frames after the local update, with the favorite count unchanged. This check covered process and display status.

### Still needs hands-on validation

New touch gestures and live meeting controls, other Mac models, live audio routing, thermal sensor availability, switching power plans, optional network controls and the first online hardware setup were not exercised in this release check. Verify them on the intended device. For the device matrix, see [Windows compatibility](WINDOWS-COMPATIBILITY.md).

## Italiano

### Risultato della revisione

Sono stati corretti il passaggio tra schede con tocchi in coda, l'avvio della barra virtuale dal menu Start e la chiusura del pannello Funzioni. Il telecomando musicale facoltativo verifica anche la sottorete IPv4. Le nuove immagini usano dati di esempio. Nome, guida, collegamenti e versioni dell'installer sono allineati.

I **419 controlli per esecuzione** sono passati sulla versione fisica, su quella desktop, con i file del Mac e sulla ricompilazione dai sorgenti inclusi. Sono passati anche **10 test browser** e le simulazioni nelle due larghezze. Installazione e disinstallazione sono state verificate in isolamento in entrambe le lingue, senza creare collegamenti reali o cambiare l'avvio automatico.

Sul MacBookPro16,1 il pannello 2008 × 60 ha ripreso l'invio dei fotogrammi dopo l'aggiornamento. Il numero di preferiti è rimasto invariato. Restano da verificare a mano i gesti nuovi, le riunioni reali, gli altri modelli, l'audio, i sensori, il cambio di piano energetico, i comandi su rete e la prima configurazione hardware online.

## Reproduce

From the repository root, use the [installer build guide](../setup/README.md) and [hardware instructions](HARDWARE.md).

```powershell
node --test tests/meetings.test.cjs
./setup/Test.ps1 -Installer ./bin/release/FarinaBook-Setup.exe
```

With a built copy in a writable test directory, run `FarinaBook.exe --self-test`, `FarinaBook.exe --preview --center --dark`, `FarinaBook.exe --preview --brand`, `HaloDeck.exe --test` and `HaloDeck.exe --test --wide`. Keep local favorites, meeting links, app data and diagnostic logs out of public reports.
