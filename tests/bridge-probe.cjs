// Read-only check against an installed and running native host. Pass its manifest.
const { spawn } = require("node:child_process");
const { readFileSync } = require("node:fs");
const host = JSON.parse(readFileSync(process.argv[2],"utf8"));
if (host.name !== "it.farinabook.meetings" || host.allowed_origins.length !== 1 ||
    host.allowed_origins[0] !== "chrome-extension://niimmciohmaagfbhpbakhfljpnlofphe/" ||
    !require("node:path").isAbsolute(host.path) || require("node:path").basename(host.path)!=="FarinaBook.exe")
  throw Error("Unexpected native host");
const child=spawn(host.path,[host.allowed_origins[0],"--parent-window=0"],{windowsHide:true});
const body=Buffer.from(JSON.stringify({probe:true}));
const header=Buffer.alloc(4);
header.writeUInt32LE(body.length);
let reply=Buffer.alloc(0);
const timeout=setTimeout(()=>{child.stdin.end();throw Error("No response")},8000);
child.stdout.on("data",chunk=>{
  reply=Buffer.concat([reply,chunk]);
  if(reply.length < 4 || reply.length-4<reply.readUInt32LE()) return;
  if(JSON.parse(reply.slice(4).toString()).connected !== true) throw Error("Probe failed");
  child.stdin.end();
  clearTimeout(timeout);
  console.log("FarinaBook native host connected");
});
child.on("exit",code=>{if(code!==0 || !reply.length) throw Error("Host exited "+code)});
child.stdin.write(Buffer.concat([header,body]));
