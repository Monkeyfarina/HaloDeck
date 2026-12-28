"use strict";
const labels = fetch(chrome.runtime.getURL("labels.json")).then(res => res.json());
chrome.runtime.onMessage.addListener((message, sender, respond) => {
  if (sender.id !== chrome.runtime.id || !message?.labels) return;
  labels.then(respond);
  return true;
});
const clients = new Map();
let native, timer, retry = 0, backoff = 3000;
function unavailable(port) {
  if (native !== port) return;
  native = null;
  retry = Date.now()+backoff;
  backoff = Math.min(30000,backoff*2);
}
function report(data) {
  const p = native;
  if (!p) return;
  try { p.postMessage(data); }
  catch { unavailable(p); p.disconnect(); }
}
function detach(id) {
  if (!clients.delete(id)) return;
  report({id,closed:true});
  if (!clients.size) {
    clearInterval(timer);
    timer = null;
    const p = native;
    native = null;
    p?.disconnect();
    retry = 0;
    backoff = 3000;
  }
}
function deliver(id,msg) {
  const client=clients.get(id);
  if (!client) return;
  try { client.postMessage(msg); }
  catch { detach(id); }
}
function connect() {
  if (native || Date.now() < retry) return;
  let p;
  try { p = native = chrome.runtime.connectNative("it.farinabook.meetings"); }
  catch { unavailable(native); return; }
  p.onMessage.addListener(msg => {
    if (native!==p) return;
    backoff = 3000;
    deliver(msg.id,msg);
  });
  p.onDisconnect.addListener(() => {
    void chrome.runtime.lastError;
    unavailable(p);
  });
}
chrome.runtime.onConnect.addListener(port => {
  if (port.name !== "meeting" || port.sender?.id !== chrome.runtime.id || !port.sender.tab || !port.sender.url) return;
  const {hostname, protocol} = new URL(port.sender.url);
  if (protocol !== "https:") return;
  const service = hostname === "meet.google.com" ? "Meet" :
    /(^|\.)webex\.com$/.test(hostname) ? "Webex" :
    /(^|\.)zoom\.(us|com)$/.test(hostname) ? "Zoom" :
    /^teams\.(microsoft\.com|live\.com|cloud\.microsoft)$/.test(hostname) ? "Teams" : null;
  if (!service) return;
  const id = crypto.randomUUID();
  clients.set(id, port);
  if (!timer) timer = setInterval(() => {
    for (const key of clients.keys()) deliver(key,{poll:true});
  }, 900);
  port.onMessage.addListener(({session,joined,caps,on,visible,focused,pip}) => {
    if (!clients.has(id)) return;
    connect();
    report({id,service,session,joined,caps,on,visible,focused,pip});
  });
  port.onDisconnect.addListener(() => detach(id));
});
