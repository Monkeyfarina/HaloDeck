"use strict";
const it = chrome.i18n.getUILanguage().startsWith("it");
document.documentElement.lang = it ? "it" : "en";
chrome.runtime.sendNativeMessage("it.farinabook.meetings", {probe:true}, reply => {
  const ok = !chrome.runtime.lastError && reply?.connected === true;
  document.getElementById("status").textContent = ok
    ? (it ? "● Collegato a FarinaBook" : "● Connected to FarinaBook")
    : (it ? "Collegamento non disponibile" : "Connection unavailable");
  document.getElementById("hint").textContent = ok
    ? (it ? "Apri una riunione e premi Win+A per i comandi." : "Open a meeting and press Win+A for controls.")
    : (it ? "Avvia FarinaBook e apri Win+A → Riunione → Apri cartella. Poi riprova." :
        "Start FarinaBook and use Win+A → Meeting → Open folder. Then try again.");
});
