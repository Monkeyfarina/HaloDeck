# FarinaBook 0.10.0 preview · Windows 11 x64

[Italiano](#italiano) · [English](#english)

## Italiano

Premi **Win+A → HaloDeck** per vedere il modello e le opzioni disponibili. La tabella distingue il riconoscimento del modello dalla prova sulla barra fisica.

| MacBook Pro Intel | Barra | Stato in questa anteprima |
| --- | --- | --- |
| MacBookPro16,1 | T2, Esc fisico | Rilevati modello e driver sul Mac di riferimento. La 0.9.0 è stata provata sulla barra reale. Per la 0.10.0 i test sono offline. |
| MacBookPro16,2 · 16,3 · 16,4 | T2, Esc fisico | Profilo 2008 × 60 simulato. Da provare su ciascun modello. |
| MacBookPro15,1 · 15,2 · 15,3 · 15,4 | T2, Esc virtuale | Profilo 2170 × 60 simulato, compresi Fn e riunioni. Da provare su ciascun modello. |
| MacBookPro13,2 · 13,3 · 14,2 · 14,3 | T1, 2016–2017 | HaloDeck Desktop con Esc. Il display integrato T1 resta escluso dalla configurazione USB. |
| MacBookPro13,1 · 14,1 | Senza barra | HaloDeck Desktop. |

**Schermi Windows.** Nella versione desktop, se hai più schermi in modalità Estendi, scegli **Schermo** e attiva **HaloDeck Desktop**. Usa il mouse o il tocco principale. Per cambiare schermo, spegni la barra, seleziona il nuovo schermo e riaccendila. Se lo schermo selezionato viene scollegato, la barra si chiude. La scelta vale per la sessione corrente. Usa il pannello Win+A per mantenere l'integrazione con le riunioni. Il collegamento separato del menu Start apre una finestra autonoma. È consentito un solo gestore della barra per volta.

Questa modalità usa un monitor riconosciuto da Windows. I dispositivi con protocollo proprietario come Flexbar e Stream Deck+ richiedono un'integrazione dedicata. L'ingresso touch su un secondo monitor fisico resta da verificare.

**Touch Bar T2.** Prima della compilazione locale, FarinaBook cerca un solo display USB Apple `05ac:8302` presente, senza errori e associato a VBoxUSB. La voce **Configura** non certifica il funzionamento di USB/IP, tocchi, Fn o illuminazione. Dopo la connessione, il display comunica le proprie dimensioni. Sulla barra larga Esc si attiva al rilascio, solo se il dito è rimasto sul tasto. Il primo tocco di risveglio resta riservato alla riaccensione.

Il percorso hardware richiede una configurazione USB/IP preesistente. L'installer non cambia i driver. Non associare l'iBridge T1 `05ac:8600` al driver del display T2. Vedi [HARDWARE.md](HARDWARE.md). Una reinstallazione richiede di ricompilare il modulo hardware. Mantieni disponibile la versione funzionante fino alla verifica sul tuo Mac.

**Diagnosi locale.** Nella cartella di installazione, il comando PowerShell seguente restituisce un riepilogo senza numeri di serie. Non apre la barra né cambia le impostazioni. Se il modello non è nel catalogo, il campo `model` vale `Unknown`.

```powershell
.\FarinaBook.exe --compatibility | Out-String
```

Per una prova reale annota modello, risoluzione e risultato. Prova il primo e l'ultimo comando, Esc se presente, Fn e ritorno alla pagina precedente, i due estremi del volume e la riapertura del coperchio. Condividi solo il riepilogo e l'esito delle prove.

## English

Open **Win+A → HaloDeck**. The table above lists the exact Intel MacBook Pro identifiers. The 16,x profiles use physical Esc and a 2008 × 60 test canvas. The 15,x profiles use on-screen Esc and a 2170 × 60 test canvas. The 13,2, 13,3, 14,2 and 14,3 T1 models use the desktop bar with Esc. The 13,1 and 14,1 have no built-in Touch Bar. We checked live device detection on MacBookPro16,1, the reference machine for physical testing of 0.9.0. All 0.10.0 rendering tests used simulated frames.

**Windows displays.** In the desktop build, choose **Display** if multiple extended screens are available, then enable **HaloDeck Desktop**. Use the mouse or primary touch. Switch it off before changing screens. Disconnecting the selected display closes the bar. The selection lasts for the current session. Use the integrated Win+A control for meetings. The separate Start shortcut runs a standalone window. Only one renderer can run at a time. External touch input needs verification on a second physical display. Proprietary controllers such as Flexbar and Stream Deck+ require separate adapters.

**T2 hardware.** Local setup checks for exactly one present, healthy Apple USB display `05ac:8302` bound to VBoxUSB. This does not verify USB/IP connectivity, touch input, Fn or backlighting. The connected panel supplies its own dimensions. On wide panels, press and release within Esc to send one keystroke. A wake-only tap sends no key.

The installer leaves drivers unchanged. See [HARDWARE.md](HARDWARE.md) for the existing USB/IP prerequisites. Never bind a T1 iBridge `05ac:8600` to the T2 display driver. Reinstalling requires a local rebuild of the hardware module. Keep your working version available until testing is complete.

**Diagnostics.** Run the PowerShell command above from the installation directory. The report excludes serial numbers, uses `Unknown` for unrecognized models and does not open the panel or change settings. Check the first and last controls, virtual Esc if present, Fn press and release, both ends of the volume range and lid resume. Share only the report and the outcome.

## Riferimenti / References

- [Apple · MacBook Pro identifiers](https://support.apple.com/it-it/108052)
- [Apple · Intel Macs with T2](https://support.apple.com/it-it/103265)
- [Touch Bar display widths](https://github.com/Naozumi520/mbp16-DFRContentHost)
- [T1 and T2 USB interfaces](https://github.com/sunplex07/appletbdrm)
- [USB/IP transport used for T2](https://github.com/LOVEgithub12/touchbar/tree/24a0037d7a8c1cdbfd352f9f02efc8806a393df3)
