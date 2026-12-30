# Meeting Mode · 0.13.0 beta

[FarinaBook Setup · Windows 11 x64](https://github.com/Monkeyfarina/Farinabook-hub/releases/download/v0.13.0/FarinaBook-Setup.exe) · [SHA-256](https://github.com/Monkeyfarina/Farinabook-hub/releases/download/v0.13.0/FarinaBook-Setup.exe.sha256)

![Simulated call on the Touch Bar](meeting.png)

## Italiano

Abbiamo verificato il rilevamento di Webex desktop sulla Touch Bar e in Win+A e ricevuto conferma per Google Meet su Brave. Le prove non coprono ogni comando. Teams, Zoom, Chrome ed Edge richiedono ancora verifiche in chiamata.

Apri la schermata di ingresso o la riunione in primo piano. La Touch Bar passa ai comandi della chiamata quando riconosce i pulsanti. Premi **Win+A** per aprire il pannello completo. Se la chiamata è ridotta a icona, la barra torna alla Home. Una finestra mobile riconosciuta può mantenere i comandi visibili. **Fn** mostra temporaneamente F1–F12.

- **Webex, Teams e Zoom su Windows** usano i pulsanti accessibili dell’app. Non servono plugin desktop.
- **Meet**, anche installato come app web, e le versioni web di tutti e quattro i servizi richiedono l’estensione in ciascun profilo che usi.
- In **Win+A → Riunione → Apri cartella** trovi l’estensione. Nella pagina Estensioni di Brave, Chrome o Edge abilita la modalità sviluppatore, seleziona **Carica estensione non pacchettizzata** e scegli la cartella aperta. Ricarica le schede delle riunioni. Apri l’icona di FarinaBook per verificare il collegamento. Carica solo copie di cui conosci la provenienza. Dopo un aggiornamento, ricarica l’estensione dalla pagina Estensioni e aggiorna le schede già aperte.
- Mic e Video indicano lo stato riconosciuto della riunione. Il cursore regola il **volume di sistema**. Tieni premuto **Esci** per 1,8 secondi, quindi rilascia sullo stesso tasto. Le eventuali richieste di conferma e la scelta dello schermo da condividere restano nell’app.
- Se mancano comandi, porta la chiamata in primo piano e mostra la barra degli strumenti. I controlli nascosti, ambigui o non disponibili possono rimanere disattivati. Con interfacce diverse da italiano e inglese il rilevamento può fallire. Il timer misura il tempo dall’inizio del rilevamento.
- Se **Condividi** non apre la scelta dello schermo, premi il pulsante direttamente nella pagina della riunione. Il browser può richiedere un [gesto sulla pagina](https://developer.mozilla.org/en-US/docs/Web/API/MediaDevices/getDisplayMedia#security).
- Per scollegare il browser, rimuovi FarinaBook Meeting Mode da Estensioni. Per ripristinare il collegamento dopo uno spostamento della suite, riapri la cartella dal pannello e carica la nuova copia.

## English

Webex desktop detection was verified on the physical Touch Bar and in Win+A. A user also confirmed Google Meet in Brave. Individual actions vary by client. Teams, Zoom, Chrome and Edge still need live testing.

Bring a lobby or meeting to the foreground. Recognition opens the physical Touch Bar controls. Press **Win+A** for more actions. Minimizing returns to Home unless a recognized picture-in-picture window remains visible. Hold **Fn** for F1–F12.

Windows desktop support uses accessible controls in Webex, Teams and Zoom. Google Meet installed as a web app uses the browser extension, as do the web versions of all four services.

1. Choose **Win+A → Meeting → Open folder**.
2. In Brave, Chrome or Edge, open Extensions, turn on Developer mode, select **Load unpacked** and choose the folder. Only load trusted code. Repeat for each profile you use.
3. After an upgrade, reload FarinaBook Meeting Mode from Extensions. Reload meeting tabs. Open the FarinaBook extension to check connectivity. Remove it from Extensions to disconnect a browser.

Mic and video refer to the meeting. The slider changes system output volume. Hold **Leave** for 1.8 seconds and release on the same button. The app handles confirmations, screen selection and permission requests. The timer starts when FarinaBook detects the joined state. Show the toolbar if controls disappear. English and Italian labels are supported. Hidden, ambiguous or unavailable actions can be disabled. If **Share** does not open the screen picker, click Share in the meeting itself. The browser may require [a direct interaction with the page](https://developer.mozilla.org/en-US/docs/Web/API/MediaDevices/getDisplayMedia#security).

## Integration and testing

The extension only runs on the HTTPS service hosts listed in [manifest.json](../browser/manifest.json), including matching frames. It inspects controls locally. It sends a service name, random frame identifier, session counter, control flags and visibility to a per-user Windows pipe through native messaging. The protocol does not send meeting links, page titles, chat, video or audio. A browser can launch a temporary FarinaBook process while a call is active or the connection is being checked.

A command expires after 1.5 seconds. The extension reconnects after a [native messaging disconnect](https://developer.chrome.com/docs/extensions/develop/concepts/service-workers/lifecycle) while a meeting is open. If the suite was closed, allow up to 30 seconds for the next retry after restarting it.

The installer registers the native host under the current user for the three browsers. The uninstaller removes matching host registrations. Browser extension removal is manual. No camera, microphone, tab history or screen capture permission is requested by this extension.

Run `node --test tests/meetings.test.cjs` to check simulated English and Italian controls, service routing and focus behavior. Run `FarinaBook.exe --self-test` in a published build for offline checks, including a separate local test pipe. The native host probe in `tests/bridge-probe.cjs` accepts the path to the installed `it.farinabook.meetings.json` manifest. Use only a trusted local build.

Before production use, check each client in a private test call. Verify the lobby, mute and camera state in both directions, screen picker cancellation, hand raise, PiP, minimize, Win+A, Fn and a short versus long press on Leave. Simulated tests do not establish compatibility with every client version.
