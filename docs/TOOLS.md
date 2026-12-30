# FarinaBook 0.13.0 · Tools / Strumenti

[Italiano](#italiano) · [English](#english) · [Compatibility / Compatibilità](WINDOWS-COMPATIBILITY.md)

## Italiano

Apri **Win+A → Strumenti** oppure tocca **‹ → Strumenti** nella Home di Farina Hub. In modalità desktop usa la barra integrata da Win+A per condividere i comandi e lo stato delle riunioni. Il collegamento Farina Hub Desktop di Start avvia la barra integrata.

### Un tocco per la riunione

1. In **Win+A → Strumenti → Webex**, incolla un invito HTTPS di tipo `https://<sito>.webex.com/<sito>/j.php?MTID=m…` con 32 cifre esadecimali dopo la m. Salva. Altri tipi di URL non sono accettati.
2. In **Win+A → Touch Bar → Preferiti** seleziona **Webex · Riunione**. L'ordine di selezione determina la posizione delle icone. Salva. Se usi la barra su schermo, prima attiva Farina Hub Desktop.
3. Tocca l'icona per aprire il link nel browser predefinito. Il browser può chiedere di aprire Webex. Conferma l'ingresso tu. FarinaBook non attiva microfono o video.
4. **Prima della call** mostra lo stato del microfono di sistema e la disponibilità della webcam supportata. Il cursore regola il volume di uscita. I comandi della riunione prendono la precedenza quando viene rilevata una chiamata. Tieni premuto Fn per la fila F1–F12.

L’invito viene protetto da Windows per l’utente corrente in `Data/webex.bin`. I preferiti contengono solo l'identificatore del collegamento. Se Webex è installato nella cartella standard, l'icona viene letta dall'app locale. Puoi sostituire o rimuovere l’invito da **Gestisci link**. Togli anche l'icona dai preferiti se non ti serve. La disinstallazione conserva i dati personali. Non pubblicare la cartella Data.

### Lettura, studio e suono

| Strumento | Come si usa |
| --- | --- |
| **Apri PDF** | Seleziona un PDF locale senza password, fino a 256 MB. Trascina il cursore per scorrere i numeri e vedere le miniature. Rilascia per cambiare pagina. Tocca il contatore per lo zoom, la stella per segnare la pagina e **Vai a** per tornarci. Il segnalibro dura finché il lettore è aperto. Chiudi la finestra per cambiare documento. |
| **Focus** | Avvia 25 o 50 minuti, metti in pausa dal contatore o avvia una pausa di 5 minuti. Il timer resta visibile sulla Home al posto della freccia. Tocca il tempo per aprire il menù. Il timer è silenzioso e si azzera chiudendo la barra. |
| **Mixer** | Seleziona una sessione audio attiva con le frecce. Tocca il nome per silenziarla o riattivarla. Il cursore modifica solo la sessione selezionata al rilascio. Il piccolo pulsante altoparlante a destra controlla il muto di sistema. |
| **Gioco** | Tocca il cronometro per azzerarlo. Controlla alimentazione, batteria e volume di Windows o passa al mixer. Il tempo è quello della sessione della pagina. Non misura gli FPS. |

### Pagine automatiche

Con i **Controlli automatici per app** attivi, torna alla Home e porta in primo piano un'app riconosciuta. Puoi disattivare il rilevamento per la sessione da Win+A. Il lettore integrato continua a funzionare. Le riunioni hanno priorità.

- **Word, Excel e PowerPoint desktop** offrono scorciatoie per navigare, modificare celle o presentare. I tasti sono indirizzati alla finestra attiva e vengono annullati se cambiano la finestra o l'app rilevata. Con Office web usa i normali controlli del browser.
- **PDF nel browser** offre navigazione, zoom e ricerca quando il titolo della scheda indica un PDF. Il lettore integrato offre il cursore e le miniature. Nessun permesso aggiuntivo per l'estensione.
- **Gioco** riconosce alcuni eseguibili, inclusi Fortnite e League of Legends. La pagina usa controlli di sistema. Non accede alla memoria dei giochi, non installa overlay e non invia comandi di gioco. Per i giochi riconosciuti il gesto Indietro/Avanti è escluso. Nessuna certificazione anti-cheat.

## English

Use **Win+A → Tools** or **‹ → Tools** on the Farina Hub Home page. For the on-screen version, enable Farina Hub Desktop inside Win+A to share the meeting state. The Farina Hub Desktop shortcut in Start opens the integrated bar.

**Webex shortcut.** Open **Tools → Webex**, paste an HTTPS invitation matching `https://<site>.webex.com/<site>/j.php?MTID=m…` with 32 hexadecimal characters after the m, and save. Choose **Webex · Meeting** in **Win+A → Touch Bar → Favorites**. Selection order determines icon order. Tapping the icon opens the invitation in the default browser. Confirm entry yourself. **Before the call** shows system mic status, supported camera availability and output volume. No automatic joining or capture. Recognized meetings take priority.

Windows protects the link for the current user in `Data/webex.bin`. The favorite stores an opaque ID. A local Webex installation supplies its own icon when available. Choose **Manage link** to replace or remove the link. Remove the favorite separately. Uninstall preserves personal data. Keep the Data folder private.

| Tool | Controls |
| --- | --- |
| **Open PDF** | Select an unencrypted local PDF up to 256 MB. Drag to preview pages, release to navigate, tap the counter for zoom, star a page and return to it. The bookmark lasts until you close the reader. Close the window before selecting another file. |
| **Focus** | Choose 25 or 50 minutes, pause or resume with the counter and start a 5-minute break. The timer is silent. Tap the Home countdown to open the menu. Closing the bar resets the timer. |
| **Mixer** | Choose an active audio session with the arrows. Tap its name to mute or unmute it. Release the slider to change that session. The speaker button on the right toggles system mute. |
| **Gaming** | Tap the stopwatch to reset it. View battery and power, adjust Windows volume or open the mixer. This is a session timer, not an FPS counter. |

**Automatic app controls** are available from Home. Switch them off for the session from Win+A. The built-in reader still works. Word, Excel and PowerPoint desktop use foreground-only shortcuts. Browser PDF controls require a recognizable PDF tab title. The integrated reader has its own slider and thumbnails. Controls may vary by app language and keyboard settings.

The gaming page recognizes selected executable names including Fortnite and League of Legends. It uses Windows audio and power information. No game memory access, overlays or gameplay commands. Back/Forward swipes are excluded for recognized games. No anti-cheat certification.

[Meeting Mode](MEETINGS.md) · [Hardware setup](HARDWARE.md) · [Report a result](https://github.com/Monkeyfarina/Farinabook-hub/issues/new?template=compatibility.md)
