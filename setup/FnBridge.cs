using System;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;
class FnBridge {
 const string name="HaloDeck-Fn-Apple-v1";
 [DllImport("advapi32",CharSet=CharSet.Unicode)] static extern uint StartTraceW(out ulong trace,string n,IntPtr p);
 [DllImport("advapi32",CharSet=CharSet.Unicode)] static extern uint ControlTraceW(ulong trace,string n,IntPtr p,uint action);
 [DllImport("advapi32")] static extern uint EnableTraceEx2(ulong trace,ref Guid provider,uint action,byte level,ulong flags,ulong all,uint timeout,IntPtr args);
 [DllImport("advapi32",CharSet=CharSet.Unicode)] static extern ulong OpenTraceW(IntPtr p);
 [DllImport("advapi32")] static extern uint ProcessTrace(ulong[] h,uint n,IntPtr s,IntPtr e);
 [DllImport("advapi32")] static extern uint CloseTrace(ulong h);
 delegate void Handler(IntPtr record);
 static Handler handler=OnEvent;
 static EventWaitHandle held;
 static EventWaitHandle quit;
 static void OnEvent(IntPtr p){
   int id=(ushort)Marshal.ReadInt16(p,40);
   if(id!=28&&id!=29)return;
   Guid g=(Guid)Marshal.PtrToStructure(p+24,typeof(Guid));
   if(g!=new Guid("dee8b97d-c1e7-3ee5-e238-7072c8d7265d"))return;
   if(id==28)held.Set();else held.Reset();
 }
 static IntPtr Zero(int size){var p=Marshal.AllocHGlobal(size);Marshal.Copy(new byte[size],0,p,size);return p;}
 static void Main(){
 bool owner;using(var unique=new Mutex(true,@"Local\HaloDeckAppleFnV1",out owner)){
 if(!owner)return;
 held=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\HaloDeckAppleFnHeldV1");held.Reset();
 quit=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\HaloDeckAppleFnExitV1");
 var prop=Zero(2048);var log=Zero(512);var title=Marshal.StringToHGlobalUni(name);
 Marshal.WriteInt32(prop,0,2048);Marshal.WriteInt32(prop,40,1);Marshal.WriteInt32(prop,44,0x20000);Marshal.WriteInt32(prop,48,4);
 Marshal.WriteInt32(prop,64,0x10000100);Marshal.WriteInt32(prop,68,1);Marshal.WriteInt32(prop,116,120);
 ulong session;var r=StartTraceW(out session,name,prop);if(r!=0){Environment.ExitCode=(int)r;return;}
 ulong h=ulong.MaxValue;
 try{
 var guid=new Guid("ffc3ffad-1f64-451a-988f-5477944af0fd");
 Marshal.WriteIntPtr(log,8,title);Marshal.WriteInt32(log,28,0x10000100);Marshal.WriteIntPtr(log,424,Marshal.GetFunctionPointerForDelegate(handler));
 h=OpenTraceW(log);if(h==ulong.MaxValue){Environment.ExitCode=2;return;}
 r=EnableTraceEx2(session,ref guid,1,5,0x20,0,2000,IntPtr.Zero);if(r!=0){Environment.ExitCode=(int)r;return;}
 var t=new Thread(()=>ProcessTrace(new[]{h},1,IntPtr.Zero,IntPtr.Zero));t.IsBackground=true;t.Start();
 var flush=Zero(2048);Marshal.WriteInt32(flush,0,2048);Marshal.WriteInt32(flush,116,120);
 var clock=System.Diagnostics.Stopwatch.StartNew();
 while(t.IsAlive&&!quit.WaitOne(48)){
 if(clock.ElapsedMilliseconds>2000)held.Reset();
 clock.Restart();
 if(ControlTraceW(session,name,flush,3)!=0)break;
 }
 }finally{ControlTraceW(session,name,prop,1);if(h!=ulong.MaxValue)CloseTrace(h);held.Reset();}
 }
 }
}
