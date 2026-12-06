const fs = require('fs');
const zlib = require('zlib');
const trace = JSON.parse(zlib.gunzipSync(fs.readFileSync('C:/Users/USUARIO/Downloads/Trace-20261206T085409.json.gz')));
const events = trace.traceEvents;
const threads = new Map();
for (const e of events) if (e.name === 'thread_name') threads.set(`${e.pid}:${e.tid}`, e.args.name);
const stats = new Map();
for (const e of events) {
  if (!e.dur || e.ph !== 'X') continue;
  const key = `${e.pid}:${e.tid}`;
  if (!stats.has(key)) stats.set(key, {thread: threads.get(key), count: 0, sumMs: 0, names: new Map()});
  const s = stats.get(key); s.count++; s.sumMs += e.dur/1000;
  const n = s.names.get(e.name) || {count:0, ms:0, maxMs:0};
  n.count++; n.ms += e.dur/1000; n.maxMs = Math.max(n.maxMs,e.dur/1000); s.names.set(e.name,n);
}
const output = {
  eventCount: events.length,
  metadata: trace.metadata,
  tracing: events.filter(e => /TracingStarted|FrameCommittedInBrowser|ProcessReadyInBrowser/.test(e.name)).map(e=>({name:e.name, args:e.args})).slice(0,15),
  threads: [...stats].sort((a,b)=>b[1].sumMs-a[1].sumMs).slice(0,14).map(([id,s])=>({id,thread:s.thread,count:s.count,inclusiveMs:s.sumMs,top:[...s.names].sort((a,b)=>b[1].ms-a[1].ms).slice(0,14)})),
  interestingNames: [...new Set(events.map(e=>e.name))].filter(n=>/Frame|WebGL|GPU|Swap|Present|Animation|VSync|Sample|Profile|Wait|GC/.test(n)),
};
if (process.argv[2] === 'result') {
 const start=trace.metadata.modifications.initialBreadcrumb.window.min;
 const inWindow=e=>e.ts>=start+1e6&&e.ts<start+21e6;
 const game=events.filter(e=>e.pid===1888);
 const commits=game.filter(e=>e.name==='Commit'&&e.ph==='X'&&inWindow(e));
 const loops=game.filter(e=>e.name==='FunctionCall'&&e.args.data?.functionName==='Browser_mainLoop_runner'&&inWindow(e));
 const summary=a=>{const ds=a.map(e=>e.dur/1000).sort((a,b)=>a-b);return {count:a.length,medianMs:ds[Math.floor(ds.length*.5)],p95Ms:ds[Math.floor(ds.length*.95)],wallTotalMs:a.reduce((s,e)=>s+e.dur/1000,0),threadCpuTotalMs:a.reduce((s,e)=>s+(e.tdur||0)/1000,0)}};
 const chunks=events.filter(e=>e.pid===1888&&e.name==='ProfileChunk');
 const nodes=new Map(),counts=new Map();
 for(const e of chunks){const p=e.args.data.cpuProfile||{};for(const n of p.nodes||[])nodes.set(n.id,n);for(const id of p.samples||[])counts.set(id,(counts.get(id)||0)+1)}
 const screenshots=events.filter(e=>e.name==='Screenshot');
 const snaps=[];
 for(const sec of [1,10,21.7]){const e=screenshots.reduce((best,e)=>Math.abs(e.ts-start-sec*1e6)<Math.abs(best.ts-start-sec*1e6)?e:best,screenshots[0]);if(e){const snap=e.args.snapshot||e.args.data?.snapshot;if(snap){const path=`output/crt-review/trace-at-${sec}s.jpg`;fs.writeFileSync(path,Buffer.from(snap,'base64'));snaps.push({sec,path,time:(e.ts-start)/1e6})}}}
 const result={intervalSeconds:[1,21],updatesPerSecond:commits.length/20,commit:summary(commits),mainLoop:summary(loops),screenshotCount:screenshots.length,snaps,topCpuSampleLeaves:[...counts].sort((a,b)=>b[1]-a[1]).slice(0,16).map(([id,count])=>({count,functionName:nodes.get(id)?.callFrame?.functionName}))};
 fs.writeFileSync('output/crt-review/trace-findings.json',JSON.stringify(result,null,2));console.log(JSON.stringify(result,null,2));
}else if (process.argv[2] === 'inspect') {
 const win=trace.metadata.modifications.initialBreadcrumb.window;
 const mid=events.filter(e=>e.ts>win.min+5e6&&e.ts<win.min+6e6);
 const grouped=new Map();
 for(const e of events.filter(e=>e.ph==='X'&&['Commit','RunTask','FunctionCall','GPUTask'].includes(e.name))){
  const key=`${e.pid}:${e.tid}:${e.name}`;
  const s=grouped.get(key)||{count:0,wallMs:0,cpuMs:0};s.count++;s.wallMs+=e.dur/1000;s.cpuMs+=(e.tdur||0)/1000;grouped.set(key,s);
 }
 console.log(JSON.stringify({timing:[...grouped].filter(([k,s])=>s.wallMs>100),midExamples:mid.filter(e=>['Commit','FunctionCall','GPUTask'].includes(e.name)&&e.dur>1000).slice(0,10),profiles:events.filter(e=>['Profile','ProfileChunk'].includes(e.name)).slice(0,3).map(e=>({...e,args:{data:{...e.args.data,cpuProfile:e.args.data.cpuProfile?{...e.args.data.cpuProfile,nodes:e.args.data.cpuProfile.nodes?.slice(0,8),samples:e.args.data.cpuProfile.samples?.slice(0,12)}:undefined,timeDeltas:e.args.data.timeDeltas?.slice(0,12)}}})),metaEvents:events.filter(e=>e.name==='process_name').map(e=>({pid:e.pid,args:e.args})),counterNames:[...new Set(events.filter(e=>e.ph==='C').map(e=>e.name))]},null,2));
}else if (process.argv[2] === 'detail') {
  const start=trace.metadata.modifications.initialBreadcrumb.window.min;
  const finish=trace.metadata.modifications.initialBreadcrumb.window.max;
  const pct=(a,p)=>{const s=[...a].sort((x,y)=>x-y);return s[Math.min(s.length-1,Math.floor(s.length*p))]};
  const durationSummary=a=>({count:a.length,totalMs:a.reduce((s,e)=>s+(e.dur||0)/1000,0),medianMs:pct(a.map(e=>(e.dur||0)/1000),.5),p95Ms:pct(a.map(e=>(e.dur||0)/1000),.95),maxMs:Math.max(...a.map(e=>(e.dur||0)/1000))});
  const game=events.filter(e=>e.pid===1888&&e.tid===28360);
  const commits=game.filter(e=>e.name==='Commit'&&e.ph==='X');
  const calls=game.filter(e=>e.name==='FunctionCall'&&e.ph==='X');
  const perSecond=Array.from({length:23},(_,s)=>({second:s,...durationSummary(commits.filter(e=>e.ts>=start+s*1e6&&e.ts<start+(s+1)*1e6)),functionsMs:calls.filter(e=>e.ts>=start+s*1e6&&e.ts<start+(s+1)*1e6).reduce((sum,e)=>sum+e.dur/1000,0)}));
  const nodes=new Map(),sampleCounts=new Map();
  for(const e of game.filter(e=>e.name==='ProfileChunk')){
    const p=e.args.data.cpuProfile||{};
    for(const n of p.nodes||[])nodes.set(n.id,n);
    for(const id of p.samples||[])sampleCounts.set(id,(sampleCounts.get(id)||0)+1);
  }
  const samples=[...sampleCounts].sort((a,b)=>b[1]-a[1]).slice(0,35).map(([id,count])=>({count,frame:nodes.get(id)?.callFrame}));
  console.log(JSON.stringify({windowSeconds:(finish-start)/1e6,commits:durationSummary(commits),functions:durationSummary(calls),perSecond,samples,eventSamples:['Commit','FireAnimationFrame','GPUTask','DroppedFrame','DrawFrame','AnimationFrame::Presentation','SendBeginMainFrameToCommit','SwapEndToPresentationCompositorFrame'].map(name=>({name,count:events.filter(e=>e.name===name).length,examples:events.filter(e=>e.name===name).slice(0,2)})),frameTreeEvents:events.filter(e=>/SetLayerTreeId|Graphics|GPUInfo|gpu_info|gpuInfo/.test(e.name)).slice(0,8)},null,2));
}else console.log(JSON.stringify(output,null,2));
