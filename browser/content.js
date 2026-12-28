"use strict";
(async () => {
  const labels = await chrome.runtime.sendMessage({labels:true});
  if (!labels) return;
  const detect = createDetector(labels);
  let port, snapshot, scheduled, lastSeen = 0, session = 0, previousUrl, suspended = false;
  function scan(doc) {
    const buttons = [];
    function collect(root) {
      for (const b of root.querySelectorAll('button,[role="button"],[role="switch"],input[type="button"]')) {
        if (b.closest('[aria-hidden="true"],[inert],[role="listitem"],[role="log"]') ||
            !b.checkVisibility({opacityProperty:true, visibilityProperty:true})) continue;
        const name = b.getAttribute("aria-label") || b.title || b.getAttribute("data-tooltip") ||
          (b.localName === "input" ? b.value : b.innerText);
        if (name && name.length < 110)
          buttons.push({name, disabled:b.disabled || b.getAttribute("aria-disabled")==="true", element:b});
      }
      // Webex uses custom elements with open shadow roots.
      if (location.hostname.endsWith("webex.com")) {
        for (const node of root.querySelectorAll("*")) if (node.shadowRoot) collect(node.shadowRoot);
      }
    }
    collect(doc);
    return detect(buttons);
  }
  function read() {
    const floating = window.documentPictureInPicture?.window;
    const doc = floating && !floating.closed ? floating.document : null;
    const pip = !!document.pictureInPictureElement || doc?.visibilityState === "visible";
    const visible = !document.hidden;
    const focused = visible && document.hasFocus();
    const data = (pip && doc && scan(doc)) || scan(document);
    if (!data) return null;
    return {...data, visible, focused, pip};
  }
  function stop() {
    snapshot = null;
    if (port) { const old = port; port = null; old.disconnect(); }
  }
  function update(command) {
    if (suspended || !chrome.runtime?.id) { stop(); return; }
    let next;
    try { next = read(); } catch { stop(); return; }
    if (!next) {
      // Allow auto-hiding toolbars a brief grace period. No stale controls.
      if (!snapshot || Date.now()-lastSeen > 1700) { stop(); return; }
      next = {...snapshot, caps:0, on:0, targets:new Map(), visible:!document.hidden,
        focused:document.hasFocus(), pip:false};
    } else lastSeen = Date.now();
    if (!snapshot || previousUrl !== location.href || next.joined !== snapshot.joined) session++;
    previousUrl = location.href;
    const {joined, caps, on, visible, focused, pip} = next;
    if (!port) {
      const p = port = chrome.runtime.connect({name:"meeting"});
      p.onDisconnect.addListener(() => { if (p === port) port = null; });
      p.onMessage.addListener(msg => { if (port === p) update(msg); });
    }
    const key = command?.key;
    const target = next.targets.get(key);
    // Do not execute a buffered toggle or Leave after a frozen tab resumes.
    const age = Date.now() - command?.sent;
    const valid = target && Number.isSafeInteger(command.sent) && age>=0 && age<=1500 &&
      command.session === session && (!document.hidden || pip) && (caps & key) &&
      (pip || (visible && (focused || command.panel))) && (key & on) === (key & command.on) &&
      target === snapshot?.targets.get(key) && target.isConnected;
    snapshot = next;
    try { port.postMessage({session, joined, caps, on, visible, focused, pip}); }
    catch { stop(); return; }
    if (valid) { target.click(); queue(); }
  }
  function queue() {
    if (!scheduled) scheduled = setTimeout(() => { scheduled = 0; update(); }, 140);
  }
  for (const event of ["focus","blur","visibilitychange","enterpictureinpicture","leavepictureinpicture"])
    addEventListener(event, queue, true);
  addEventListener("pagehide", () => {
    suspended = true;
    if (scheduled) clearTimeout(scheduled);
    scheduled = 0;
    stop();
  });
  addEventListener("pageshow", () => { suspended = false; queue(); });
  window.documentPictureInPicture?.addEventListener("enter", queue);
  setInterval(() => {
    if (suspended || !chrome.runtime?.id) return;
    if (!port && ((document.hasFocus() && !document.hidden) || document.pictureInPictureElement || window.documentPictureInPicture?.window)) update();
  }, 1250);
  update();
})().catch(() => {});
