const {chromium}=require('playwright');(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});try{
const p=await b.newPage({viewport:{width:832,height:384},hasTouch:true,isMobile:true,deviceScaleFactor:1,userAgent:'Mozilla/5.0 (Linux; Android 14; SM-A536B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Mobile Safari/537.36'});
const logs=[];p.on('console',m=>{logs.push(m.text());console.log(m.text());});p.on('pageerror',e=>console.log('PAGE ERROR',e.message));
const ready=p.waitForEvent('console',{predicate:m=>m.text().includes('UNITY_COTTAGE_READY'),timeout:150000});await p.goto('http://127.0.0.1:8765/',{timeout:90000});await ready;await p.waitForTimeout(2000);await p.screenshot({path:'artifacts/exterior.png'});
const c=await p.locator('#unity-canvas').boundingBox();const session=await p.context().newCDPSession(p);
for(const [i,marker,shot] of [[0,'COTTAGE_ROOF_TOGGLED','cutaway'],[1,'COTTAGE_VIEW_TOGGLED','interior'],[2,'COTTAGE_DOOR_TOGGLED','door'],[3,'COTTAGE_RESET','reset']]){
const x=c.x+c.width*(i+.5)/4,y=c.y+c.height*.09;const evt=p.waitForEvent('console',{predicate:m=>m.text().includes(marker),timeout:25000});
await session.send('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x,y}]});await p.waitForTimeout(600);await session.send('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});await evt;await p.waitForTimeout(900);await p.screenshot({path:'artifacts/'+shot+'.png'});}
console.log('PASS: native Canvas touch controls and four state transitions');
}finally{await b.close()}})().catch(e=>{console.error(e);process.exit(1)});
