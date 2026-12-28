"use strict";
const assert = require("node:assert/strict");
const test = require("node:test");
const {readFileSync} = require("node:fs");
const vm = require("node:vm");
const manifest = require("../browser/manifest.json");
const labels = require("../browser/labels.json");
const detector = require("../browser/detector.js")(labels);
const read = file => readFileSync(require.resolve("../browser/"+file), "utf8");
const scan = (...buttons) => detector(buttons.map(name => typeof name==="string"?{name,element:name}:name));

test("Manifest, host and scoped permissions", () => {
  const hash = require("node:crypto").createHash("sha256").update(Buffer.from(manifest.key,"base64")).digest("hex");
  const id = hash.slice(0,32).replace(/./g,n=>String.fromCharCode(97+parseInt(n,16)));
  assert.equal(id,"niimmciohmaagfbhpbakhfljpnlofphe");
  assert.deepEqual(manifest.permissions,["nativeMessaging"]);
  assert(!manifest.host_permissions);
  assert(manifest.content_scripts[0].matches.every(s=>/^https:\/\/(\*\.)?(webex\.com|meet\.google\.com|teams\.(live\.com|microsoft\.com|cloud\.microsoft)|zoom\.(us|com))\/\*$/.test(s)));
  for (const f of ["worker.js","detector.js","content.js","status.js"]) new vm.Script(read(f));
});
for(const [service,mic,cam,leave,share,hand,state] of [
  ["Meet","Turn off microphone (Ctrl + D)","Turn on camera (Ctrl + E)","Leave call","Present now","Raise hand",1],
  ["Webex","Disattiva audio","Interrompi video","Abbandona riunione","Condividi contenuto","Abbassa mano",11],
  ["Teams","Unmute (Ctrl+Shift+M)","Turn camera off","Leave","Share","Raise",2],
  ["Zoom","Riattiva l’audio (Alt+A)","Avvia video","Esci dalla riunione","Interrompi condivisione","Alza la mano",4]
]) test(service,()=>{
  const data=scan(mic,cam,leave,share,hand,"Chat","People (5)","Reactions","Show captions");
  assert.equal(data.caps,511);
  assert.equal(data.on,state);
  assert(data.joined);
});
test("Webex desktop Italian compact action labels",()=> {
  const state=scan("Attiva audio","Avvia video","Lascia riunione");
  assert(state.joined);
  assert.equal(state.caps,19);
  assert.equal(state.on,0);
});
test("no call on landing page, ambiguous or unavailable actions fail closed",()=>{
  assert.equal(scan("Share","Join"),null);
  assert.equal(scan("Mute","End meeting for all"),null);
  assert.equal(scan("Mute","Start video","Join now","Share","Chat").caps,3);
  assert.equal(scan("Mute","Unmute","Leave",{name:"Share",disabled:true}).caps,16);
  assert.equal(scan("Mute","Turn off camera","Leave","Leave").caps,3);
});
test("content script: stale presses, focus, PiP, Win+A, new session",async()=>{
  let send, report, clicks=0, focus=true;
  const port={onMessage:{addListener:fn=>send=fn},onDisconnect:{addListener(){}},postMessage:msg=>report=msg,disconnect(){}};
  const button = name=>({name,closest(){return false},checkVisibility(){return true},
    isConnected:true,getAttribute(k){return k==="aria-label"?this.name:null},click(){clicks++}});
  const buttons=[button("Mute"),button("Leave meeting")];
  const hooks={};
  const context={chrome:{runtime:{id:"local",sendMessage:async()=>labels,connect:()=>port}},document:{
    hasFocus:()=>focus,hidden:false,querySelectorAll:()=>buttons
  },location:{hostname:"meet.google.com",href:"https://meet.google.com/one"},window:{},
  addEventListener(name,fn){hooks[name]=fn},setInterval(){},setTimeout(){}};
  await vm.runInNewContext(read("detector.js")+"\n"+read("content.js"),context);
  assert.deepEqual(Object.keys(report).sort(),["caps","focused","joined","on","pip","session","visible"]);
  const cmd={session:report.session,key:1,on:1,sent:Date.now()};
  send({...cmd,sent:Date.now()-4000}); assert.equal(clicks,0,"an old command must not execute after resume");
  send({...cmd,sent:Date.now()+4000}); assert.equal(clicks,0,"clock changed");
  send({...cmd,sent:undefined}); assert.equal(clicks,0,"missing time");
  send(cmd); assert.equal(clicks,1);
  focus=false; send(cmd); assert.equal(clicks,1);
  send({...cmd,panel:true}); assert.equal(clicks,2);
  context.document.hidden=true;send({...cmd,panel:true});assert.equal(clicks,2);
  context.document.pictureInPictureElement={};send(cmd);assert.equal(clicks,3);
  buttons[0].name="Unmute";send(cmd);assert.equal(clicks,3);
  buttons[0].name="Mute";context.location.href+="/two";send(cmd);assert.equal(clicks,3);
  assert.notEqual(report.session,cmd.session);
  const old=report;
  hooks.pagehide();
  send({...cmd,session:old.session});
  assert.equal(report,old);
  assert.equal(clicks,3);
});
test("worker routes only the requested frame and sends no URL or extraneous data",()=>{
  let onConnect, incoming;
  const reports=[], received=[];
  const native={postMessage:msg=>reports.push(msg),onMessage:{addListener:fn=>incoming=fn},onDisconnect:{addListener(){}},disconnect(){}};
  const ctx={URL,crypto,fetch:async()=>({json:()=>labels}),setInterval:()=>1,clearInterval(){},
    chrome:{runtime:{id:"local",getURL:()=>"",onMessage:{addListener(){}},onConnect:{addListener:fn=>onConnect=fn},connectNative:()=>native}}};
  vm.runInNewContext(read("worker.js"),ctx);
  for(const domain of ["a.webex.com","teams.cloud.microsoft","meet.google.com","app.zoom.us","zoom.us.example.org"]) {
    const port={sender:{id:"local",url:"https://"+domain+"/private",tab:{}},name:"meeting",
      onMessage:{addListener:fn=>fn({joined:true,caps:3,on:1,title:"private",session:1})},postMessage:()=>received.push(domain),onDisconnect:{addListener(){}}};
    onConnect(port);
  }
  assert.deepEqual(reports.map(m=>m.service),["Webex","Teams","Meet","Zoom"]);
  assert(!JSON.stringify(reports).includes("private"));
  incoming({id:reports[1].id,key:2});
  assert.deepEqual(received,["teams.cloud.microsoft"]);
});
test("host disconnect, reconnect, late commands and stale tabs",()=>{
  let now=1000, onConnect, poll, stopped=false;
  const hosts=[], frames=[];
  const runtime={id:"local", getURL:()=>"",onMessage:{addListener(){}},onConnect:{addListener:fn=>onConnect=fn},
    connectNative(){
      const host={sent:[], postMessage(msg){ if(this.failed)throw Error("closed"); this.sent.push(msg); },
        onMessage:{addListener(fn){host.command=fn}},onDisconnect:{addListener(fn){host.lost=fn}},disconnect(){host.closed=true}};
      hosts.push(host);
      return host;
    }};
  const ctx={URL,crypto,Date:{now:()=>now},fetch:async()=>({json:()=>labels}),
    setInterval(fn){poll=fn;return 1},clearInterval(){stopped=true},chrome:{runtime}};
  vm.runInNewContext(read("worker.js"),ctx);
  for(let i=0;i<2;i++){
    const frame={sender:{id:"local",url:"https://meet.google.com/",tab:{}},name:"meeting",received:[],
      onMessage:{addListener(fn){frame.ping=()=>fn({session:1,caps:3,on:1})}},
      onDisconnect:{addListener(fn){frame.close=fn}},
      postMessage(msg){if(this.failed)throw Error("gone");this.received.push(msg);}};
    frames.push(frame);
    onConnect(frame);
    frame.ping();
  }
  const id=hosts[0].sent[1].id;
  hosts[0].failed=true;
  frames[0].ping();
  frames[1].ping();
  assert.equal(hosts.length,1);
  now+=3100;
  frames[1].ping();
  assert.equal(hosts.length,2);
  assert.equal(hosts[1].sent[0].id,id);
  hosts[0].command({id,key:16});
  hosts[0].lost();
  assert.equal(frames[1].received.length,0);
  hosts[1].command({id,key:1});
  assert.equal(frames[1].received[0].key,1);
  frames[0].failed=true;
  poll();
  assert.equal(frames[1].received[1].poll,true);
  assert.equal(hosts[1].sent.at(-1).closed,true);
  frames[1].close();
  assert(stopped && hosts[1].closed);
});
