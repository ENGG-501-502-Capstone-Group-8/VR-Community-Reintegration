const fs=require('fs'),vm=require('vm'),assert=require('node:assert/strict');
const html=fs.readFileSync(require('path').join(__dirname,'../Files/Assets/Scripts/Metrics/Editor/Dashboard.html'),'utf8');
const script=html.split('<script>')[1].split('</script>')[0];
const item=()=>({dataset:{},style:{},children:[],replaceChildren(...kids){this.children=kids},append(...kids){this.children.push(...kids)}})
const nodes=Object.fromEntries([...html.matchAll(/ id="(.*?)"/g)].map(m=>[m[1],item()]));
const buttons=Array.from(html.matchAll(/<button /g),item);
const s={route:['Entered WestPath','Approached west path closure'],marketRows:['T01 Apple · Complete','<b>Response</b>'],wallet:'$6.00',spending:'$14.00',revisits:2,overLimit:true,state:'Running',run:1,elapsed:28,total:36,turns:0,paused:8,level:'Intermediate',events:['<b>Road</b>'],attempts:[{traffic:'Moving',pressed:true,wait:1.2,duration:3.5,score:'0.5',outcome:'OppositeCurb'}]};
let poll,offline=false,cmd;
const ctx={document:{getElementById:i=>nodes[i],createElement:item,querySelectorAll:()=>buttons},location:{hash:'#demo'},confirm:()=>true,AbortSignal,setTimeout:f=>poll=f,fetch:async(url,o)=>{
assert.equal(o.headers['X-Preview'],'demo');
if(o.method==='POST')cmd=url;
return {ok:!offline,json:async()=>structuredClone(s)}}};
vm.runInNewContext(script,ctx);
setImmediate(async()=>{
assert.equal(nodes.route.children.length,2);
assert.match(nodes.latestPath.textContent,/closure/);
s.level='Advanced';await poll();
assert.match(nodes.pathMode.textContent,/closed/);
s.route=[];s.level='Intermediate';await poll();
assert.equal(nodes.route.children.length,0);
assert.match(nodes.latestPath.textContent,/Waiting/);
assert.match(nodes.limit.textContent,/Above/);
assert.match(nodes.wallet.textContent,/Remaining .6.00 .* Stall revisits 2/);
assert.equal(nodes.market.children[1].textContent,'<b>Response</b>');
s.marketRows=['T01 Apple · Incomplete'];s.overLimit=false;s.revisits=0;s.spending='$0.00';s.wallet='$20.00';
await poll();
assert.equal(nodes.market.children.length,1);
assert.match(nodes.limit.textContent,/Within/);
assert.equal(nodes.elapsed.textContent,'00:28');
assert.equal(nodes.log.children[0].textContent,'<b>Road</b>');
assert.match(nodes.attempts.children[0].children[3].textContent,/0.5/);
for(const [i,op,next] of [[0,'pause','Paused'],[0,'resume','Running'],[1,'turn','Turning'],[1,'finishTurn','Running'],[3,'end','Complete'],[2,'Basic','Running']]){
 if(i===2)nodes.level.value='Basic';
 assert.equal(buttons[i].disabled,false);
 await buttons[i].onclick();
 assert.equal(cmd,'/cmd/1/'+s.state+'/'+op);
 s.state=next;
 await poll();
}
s.run++;s.attempts=[];s.events=[];s.level='Basic';await poll();
assert.match(nodes.heading.textContent,/Session 2 .* Basic/);
assert.match(nodes.attempts.children[0].textContent,/Completed attempts/);
offline=true;await poll();assert(buttons.every(b=>b.disabled));
offline=false;await poll();assert(!buttons[0].disabled);
console.log('Dashboard logic passed: route history, reroute preset, market balance, spending flag, review rows, times, scores, event text, six commands, restart, disconnect and recovery');
});
