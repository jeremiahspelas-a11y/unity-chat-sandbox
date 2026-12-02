const {chromium}=require('playwright'),fs=require('fs');
(async()=>{
const out='root-build/webgl/cottage/evidence';fs.mkdirSync(out,{recursive:true});
const result={engine:'6000.3.29f1',sourceRun:46808152734,boot:false,controls:{},errors:[]};
let b;
try{
 b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
 const p=await b.newPage({viewport:{width:832,height:384},deviceScaleFactor:1,hasTouch:true,isMobile:true,userAgent:'Mozilla/5.0 (Linux; Android 14; SM-A536B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Mobile Safari/537.36'});
 const logs=[];p.on('console',m=>logs.push(m.text()));p.on('pageerror',e=>result.errors.push(e.message));
 const ready=p.waitForEvent('console',{predicate:m=>m.text().includes('UNITY_COTTAGE_READY'),timeout:150000});
 const res=await p.goto('http://127.0.0.1:8765/cottage/',{waitUntil:'load',timeout:90000});if(!res||res.status()!==200)throw Error('Cottage HTTP failed');await ready;
 result.boot=true;await p.waitForTimeout(1500);await p.screenshot({path:out+'/exterior.png'});
 const dims=await p.locator('#unity-canvas').evaluate(c=>({css:{x:c.getBoundingClientRect().x,y:c.getBoundingClientRect().y,w:c.getBoundingClientRect().width,h:c.getBoundingClientRect().height},width:c.width,height:c.height}));result.canvas=dims;
 const {css,width,height}=dims,s=Math.max(1,width/850),w=width/s,k=(w-24)/4;
 for(const [i,marker,name] of [[0,'COTTAGE_ROOF_TOGGLED','cutaway'],[1,'COTTAGE_VIEW_TOGGLED','interior'],[2,'COTTAGE_DOOR_TOGGLED','door']]){
   const x=css.x+(4+i*(k+4)+k/2)*s*css.w/width,y=css.y+52*s*css.h/height;
   let start=logs.length;await p.touchscreen.tap(x,y);
   for(let n=0;n<10&&!logs.slice(start).some(l=>l.includes(marker));n++)await p.waitForTimeout(500);
   let touch=logs.slice(start).some(l=>l.includes(marker)),mouse=false;
   if(!touch){start=logs.length;await p.mouse.move(x,y);await p.mouse.down();await p.waitForTimeout(400);await p.mouse.up();for(let n=0;n<10&&!logs.slice(start).some(l=>l.includes(marker));n++)await p.waitForTimeout(500);mouse=logs.slice(start).some(l=>l.includes(marker));}
   result.controls[name]={touch,mouse};if(touch||mouse){await p.waitForTimeout(700);await p.screenshot({path:out+'/'+name+'.png'});}
 }
}catch(e){result.errors.push(String(e));}finally{if(b)await b.close();fs.writeFileSync(out+'/verification.json',JSON.stringify(result,null,2));console.log(JSON.stringify(result));}
if(!result.boot)process.exit(1);
// A boot-verified experimental preview is published even if a control is still unverified.
})().catch(e=>{console.error(e);process.exit(1)});
