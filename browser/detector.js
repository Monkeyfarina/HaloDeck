"use strict";
// "Mute" is an action, so the current microphone state is ON.
function createDetector(labels) {
  const keys = {mic:1, cam:2, share:4, hand:8, leave:16, chat:32, react:64, people:128, captions:256, join:512};
  const normalize = s => (s || "").toLowerCase().replace(/’/g, "'").replace(/\s+/g," ").trim()
    .replace(/\s*\((?:(?:ctrl|alt|shift|control)[^)]*|\d+)\)$/i, "").trim();
  const names = new Map();
  for (const [label, entries] of Object.entries(labels)) {
    const key = keys[label.replace(/On$|Off$/, "")];
    for (const name of entries) names.set(normalize(name), [key, label.endsWith("On")]);
  }
  return function detect(buttons) {
    const targets = new Map();
    let seen = 0, on = 0, caps = 0;
    for (const button of buttons) {
      const match = names.get(normalize(button.name));
      if (!match) continue;
      const [key, active] = match;
      if (seen & key) targets.delete(key);
      else if (!button.disabled) targets.set(key, button.element);
      seen |= key;
      if (active) on |= key;
    }
    const joined = !!(seen & 16);
    if (!(seen & 3) || (!joined && !(seen & 512))) return null;
    for (const key of targets.keys()) caps |= key;
    caps &= joined ? 511 : 3;
    return {joined, caps, on:on & caps, targets};
  };
}
if (typeof module !== "undefined") module.exports = createDetector;
