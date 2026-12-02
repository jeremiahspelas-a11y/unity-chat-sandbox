// Independent browser acceptance: direct startup and working touch controls, not only Unity compilation.
const {chromium}=require('playwright');
const fs=require('fs');
const path=require('path');
(async()=>{
 const [url,out]=process.argv.slice(2);
 fs.mkdirSync(out,{recursive:true});
 const result={url,mode:'headless Chromium software-rendered, phone viewport',passed:false,checks:{},screenshots:[],samples:[],errors:[]};
 let browser;
 try{
  browser=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
  const page=await browser.newPage({viewport:{width:832,height:384},deviceScaleFactor:1,hasTouch:true,isMobile:true,userAgent:'Mozilla/5.0 (Linux; Android 14; SM-A536B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Mobile Safari/537.36'});
  page.on('pageerror',e=>result.errors.push(e.message));
  page.on('console',m=>{if(m.type()==='error')result.errors.push(m.text().slice(0,500));});
  const start=Date.now();
  const response=await page.goto(url,{waitUntil:'load',timeout:90000});
  result.checks.http200=response&&response.status()===200;
  await page.waitForFunction(()=>window.__orlaneFarmState?.ready===true,{},{timeout:150000});
  result.startupSeconds=(Date.now()-start)/1000;
  const state=()=>page.evaluate(()=>window.__orlaneFarmState);
  let initial=await state();
  result.initialState=initial;
  result.checks.directFarmStartup=initial.scene==='FarmLab'&&initial.doors===6&&initial.roomCount===5;
  result.checks.roofInitiallyVisible=initial.roofVisible===true;
  result.checks.agentOnMesh=initial.agentOnMesh===true;
  async function shot(name){await page.screenshot({path:path.join(out,name)});result.screenshots.push(name);}
  await page.waitForTimeout(1500);await shot('01-exterior.png');
  const r=await page.locator('#unity-canvas').boundingBox();
  if(!r)throw Error('Unity canvas absent');
  const scale=Math.max(1,r.width/850),w=r.width/scale,b=(w-24)/5;
  async function button(i){await page.touchscreen.tap(r.x+(4+i*(b+4)+b/2)*scale,r.y+52*scale);}
  await button(2);await page.waitForFunction(()=>window.__orlaneFarmState?.roofVisible===false,{},{timeout:10000});
  result.checks.roofCutaway=true;await shot('02-cutaway.png');
  await button(1);await page.waitForFunction(()=>window.__orlaneFarmState?.eyeView===true,{},{timeout:10000});
  result.checks.eyeView=true;await shot('03-eye-view.png');
  await button(0);await page.waitForFunction(()=>window.__orlaneFarmState?.wideView===true&&window.__orlaneFarmState?.eyeView===false,{},{timeout:10000});
  result.checks.farmWide=true;await shot('04-farm-wide.png');
  for(let i=0;i<5;i++){await page.waitForTimeout(1100);result.samples.push((await state()).fps);}
  result.emulatedFpsMedian=result.samples.slice().sort((a,b)=>a-b)[2];
  for(let i=0;i<4;i++){
    await page.touchscreen.tap(r.x+(w-58)*scale,r.y+138*scale);
    await page.waitForFunction(n=>window.__orlaneFarmState?.facadeIndex===n,i,{timeout:12000});
    await shot('elevation-'+['north','east','south','west'][i]+'.png');
  }
  result.checks.allElevationsCaptured=result.screenshots.filter(n=>n.startsWith('elevation-')).length===4;
  const assetPage=await browser.newPage({viewport:{width:832,height:384},deviceScaleFactor:1,hasTouch:true,isMobile:true});
  assetPage.on('pageerror',e=>result.errors.push(e.message));
  let ready=assetPage.waitForEvent('console',{predicate:m=>m.text().includes('NATIVE_WALL_PREVIEW_READY'),timeout:150000});
  await assetPage.goto(new URL('?asset=wall',url).href,{waitUntil:'load',timeout:90000});
  await ready;
  result.checks.nativeUnityWallReady=true;
  await assetPage.waitForTimeout(1500);
  await assetPage.screenshot({path:path.join(out,'native-wall-front.png')});result.screenshots.push('native-wall-front.png');
  const ar=await assetPage.locator('#unity-canvas').boundingBox();
  const as=Math.max(1,ar.width/850),aw=ar.width/as,ab=(aw-24)/4;
  const back=assetPage.waitForEvent('console',{predicate:m=>m.text().includes('NATIVE_WALL_BACK'),timeout:15000});
  await assetPage.touchscreen.tap(ar.x+(8+ab+ab/2)*as,ar.y+54*as);await back;
  await assetPage.waitForTimeout(1000);
  await assetPage.screenshot({path:path.join(out,'native-wall-back.png')});result.screenshots.push('native-wall-back.png');
  result.checks.nativeWallBackControl=true;
  const frame=assetPage.waitForEvent('console',{predicate:m=>m.text().includes('NATIVE_WALL_FRAME_TOGGLE'),timeout:15000});
  await assetPage.touchscreen.tap(ar.x+(12+2*ab+ab/2)*as,ar.y+54*as);await frame;
  await assetPage.waitForTimeout(1000);
  await assetPage.screenshot({path:path.join(out,'native-wall-frame.png')});result.screenshots.push('native-wall-frame.png');
  result.checks.nativeWallFrameControl=true;
  await assetPage.close();
  result.passed=Object.values(result.checks).every(Boolean)&&result.errors.length===0;
 }catch(e){result.errors.push(String(e));}
 finally{if(browser)await browser.close();fs.writeFileSync(path.join(out,'browser-metrics.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));}
 process.exit(result.passed?0:1);
})().catch(e=>{console.error(e);process.exit(1);});
