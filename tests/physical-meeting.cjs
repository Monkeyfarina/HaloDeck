// Opt-in hardware smoke test for a portable build. No real meeting or action.
const {spawn}=require("node:child_process");
const {readFileSync}=require("node:fs");
const path=require("node:path");
const {randomUUID}=require("node:crypto");
const {setTimeout:delay}=require("node:timers/promises");
const root=path.resolve(process.argv[2]);
const host=JSON.parse(readFileSync(path.join(root,"it.farinabook.meetings.json"),"utf8"));
if (process.argv[3]!=="--simulate" || host.path.toLowerCase()!==path.join(root,"FarinaBook.exe").toLowerCase() ||
    host.allowed_origins[0]!=="chrome-extension://niimmciohmaagfbhpbakhfljpnlofphe/") throw Error("Expected a trusted portable build and --simulate");
const status=()=>readFileSync(path.join(root,"Data","status.txt"),"utf8");
const id=randomUUID();
async function until(page) {
  for(let n=0;n<75;n++){
    await delay(250);
    const line=status();
    if(line.includes(" page="+page+" ")){console.log(line.match(/Live .*?page=\d+/)[0]);return;}
  }
  throw Error("No page "+page);
}
async function run(){
  const fromMusic=process.argv[4]==="--from-music";
  if(!status().includes(fromMusic?" page=18 ":" page=0 ")) throw Error("Unexpected starting page");
  const child=spawn(host.path,[host.allowed_origins[0],"--parent-window=0"],{windowsHide:true});
  child.stdout.resume();
  const report={id,session:1,service:"Webex",joined:true,caps:511,on:0,visible:false,focused:false,pip:true};
  const send=()=>{
    const body=Buffer.from(JSON.stringify(report));
    const head=Buffer.alloc(4);
    head.writeUInt32LE(body.length);
    child.stdin.write(Buffer.concat([head,body]));
  };
  const timer=setInterval(send,750);
  try{
    send();
    await until(10);
    report.pip=false;
    await until(0);
  }finally{clearInterval(timer);child.stdin.end();}
  if(fromMusic) await until(18);
}
run().catch(e=>{console.error(e.message);process.exitCode=1;});
