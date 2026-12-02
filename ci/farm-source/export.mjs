import * as THREE from 'three';
import {normalizeFacade} from './uniform-facade.mjs';
import {cleanWallShell} from './wall-shell-cleanup.mjs';
import {orientRoofGeometry,isRoofUnderside} from './roof-orientation.mjs';
import {readFileSync,writeFileSync} from 'node:fs';
import {buildOriginalGeometry} from './original-generator.mjs';
import {buildEditableHouse} from './editable-shell.mjs';
import {buildInterior} from './interior.mjs';
const read=n=>JSON.parse(readFileSync(new URL(n,import.meta.url),'utf8'));
const src=read('source-record.json'),pd=read('interior-plan.json'),h=src.blocks.find(b=>b.type==='house'),b=src.blocks.find(b=>b.type==='barn');
const base=buildOriginalGeometry(THREE,h),edit=buildEditableHouse(THREE,h,base),barn=buildOriginalGeometry(THREE,b);
const originalBarnPieces=Object.values(barn.groups).flat().length;
const originalHouseGeometries=new Set(Object.values(base.groups).flat());
const interior=buildInterior(THREE,h,base,edit,pd.plan,pd.foundation);
const facade=normalizeFacade(THREE,edit);
// Remove original randomized chimney and its cap; the interior plan drives its replacement.
const hearth=interior.metrics.items.find(i=>i.kind==='hearth');
if(!hearth)throw Error('Missing source hearth');
const stacks=edit.groups.stone.filter(g=>{g.computeBoundingBox();const b=g.boundingBox,s=b.getSize(new THREE.Vector3());return b.max.y>base.floorY+base.wallHeight+.25&&s.y>.65&&s.x>.55&&s.x<1.2&&s.z>.55&&s.z<1.2;});
const stackCenters=stacks.map(g=>g.boundingBox.getCenter(new THREE.Vector3())),oldStacks=new Set(stacks);
for(const g of edit.groups.stone){g.computeBoundingBox();const q=g.boundingBox,s=q.getSize(new THREE.Vector3()),c=q.getCenter(new THREE.Vector3());if(s.y<.18&&s.x>.8&&s.z>.8&&stackCenters.some(p=>Math.hypot(p.x-c.x,p.z-c.z)<.03&&c.y>p.y))oldStacks.add(g);}
edit.groups.stone=edit.groups.stone.filter(g=>!oldStacks.has(g));
// One access system per door: remove legacy source steps before native stair assembly.
// Keep the full porch deck, wall patches, doors, foundation and original openings.
const hb=edit.sourceBounds,frontDeck=6*.3048,tol=.004;
const legacySteps={north:0,south:0},legacyCorners=[];
for(const g of edit.groups.wall){
 g.computeBoundingBox();const q=g.boundingBox,s=q.getSize(new THREE.Vector3()),c=q.getCenter(new THREE.Vector3());
 if(Math.abs(s.x-.13)<tol&&Math.abs(s.z-.13)<tol&&Math.abs(s.y-base.wallHeight)<tol&&
   [hb.min.x,hb.max.x].some(x=>Math.abs(c.x-x)<.03)&&[hb.min.z,hb.max.z].some(z=>Math.abs(c.z-z)<.03)){legacyCorners.push(g);continue;}
 if(q.max.z<=hb.min.z-frontDeck+tol&&q.max.y<base.floorY-.04&&Math.abs(s.x-4*.3048)<tol&&Math.abs(s.z-11/12*.3048)<tol){
  legacySteps.north++;g.userData.removeAccessStep=true;
 }
}
for(const g of edit.groups.stone){
 g.computeBoundingBox();const q=g.boundingBox,s=q.getSize(new THREE.Vector3());
 if(q.min.z>=hb.max.z-tol&&q.max.y<base.floorY-.04&&Math.abs(s.x-(3*.3048+.5))<tol&&Math.abs(s.z-11/12*.3048)<tol){
  legacySteps.south++;g.userData.removeAccessStep=true;
 }
}
if(legacyCorners.length!==4||legacySteps.north!==4||legacySteps.south!==2)throw Error('Unexpected legacy entrance/trim geometry '+JSON.stringify({legacySteps,corners:legacyCorners.length}));
const cornerSet=new Set(legacyCorners);
edit.groups.wall=edit.groups.wall.filter(g=>!cornerSet.has(g)&&!g.userData.removeAccessStep);
edit.groups.stone=edit.groups.stone.filter(g=>!g.userData.removeAccessStep);
const accessCleanup={legacyFrontStepsRemoved:legacySteps.north,legacyRearStepsRemoved:legacySteps.south,cornerBoardsRemoved:legacyCorners.length};
console.log('ACCESS_GEOMETRY_CLEANUP_OK '+JSON.stringify(accessCleanup));
const retainedHousePieces=Object.values(edit.groups).flat().filter(g=>originalHouseGeometries.has(g)).length;
const windowApertures=edit.openings.filter(o=>o.kind==='window').length;
const origin=new THREE.Vector3(base.center[0]-h.w/2,Math.min(...h.heightSamples.map(p=>p.y)),base.center[1]-h.d/2);
const roofOrientation={topTriangles:0,undersideTriangles:0,topCorrections:0,undersideCorrections:0};
const groups=new Map(), doors=[], round=n=>Math.round(n*100000)/100000;
function add(g,kind,key,mat=null,transform=null,shift=origin){
 if(!g.attributes.position)throw Error('Missing positions '+key);
 const geo=g.clone();if(transform)geo.applyMatrix4(transform);geo.translate(-shift.x,-shift.y,-shift.z);
 if(!geo.attributes.normal)geo.computeVertexNormals();
 const p=geo.attributes.position,n=geo.attributes.normal,uv=geo.attributes.uv,c=geo.attributes.color;
 let o=groups.get(key);
 if(!o){o={name:key,kind,positions:[],normals:[],colors:[],uv:[],indices:[],pieces:0};groups.set(key,o);}
 const off=o.positions.length/3;
 for(let i=0;i<p.count;i++){
  o.positions.push(round(p.getX(i)),round(p.getY(i)),round(p.getZ(i)));
  o.normals.push(round(n.getX(i)),round(n.getY(i)),round(n.getZ(i)));
  const color=c?[c.getX(i),c.getY(i),c.getZ(i)]:mat?[mat.r,mat.g,mat.b]:[1,1,1];
  o.colors.push(...color.map(round));o.uv.push(uv?round(uv.getX(i)):0,uv?round(uv.getY(i)):0);
 }
 const ix=geo.index;for(let i=0;i<(ix?ix.count:p.count);i+=3){let a=ix?ix.getX(i):i,bb=ix?ix.getX(i+1):i+1,cc=ix?ix.getX(i+2):i+2;o.indices.push(off+a,off+cc,off+bb);}
 o.pieces++;
}
// The original seven stone ridge caps belong to the roof, not the ground/foundation mesh.
// Classify by actual original dimensions and elevation, preserving geometry and all other stone.
const roofFinish={houseRidgeCaps:0,barnRidgeCaps:0,houseRoofUndersides:0};
function groupGeometry(model,scope,cuttable){
 for(const [kind,gs] of Object.entries(model.groups))for(const g of gs){
  g.computeBoundingBox();const size=g.boundingBox.getSize(new THREE.Vector3());
  const ridge=kind==='stone'&&Math.abs(size.y-.16)<.002&&Math.abs(Math.min(size.x,size.z)-.28)<.002&&g.boundingBox.min.y>model.floorY+model.wallHeight;
  const underside=kind==='wall'&&isRoofUnderside(g,model);
  if(ridge)roofFinish[scope==='house'?'houseRidgeCaps':'barnRidgeCaps']++;
  if(underside&&scope==='house')roofFinish.houseRoofUndersides++;
  const cut=cuttable&&(ridge||kind==='roof'||underside||(kind==='wall'&&g.boundingBox.min.y>model.floorY+2.05));
  const material=ridge?'roofridge':scope==='house'&&kind==='wall'&&facade.patches.has(g)?'limewash':kind;
  let geometry=g;
  if(kind==='roof'||(kind==='wall'&&isRoofUnderside(g,model))){
   const top=kind==='roof',fixed=orientRoofGeometry(g,top?1:-1);geometry=fixed.geometry;
   roofOrientation[top?'topTriangles':'undersideTriangles']+=fixed.triangles;
   roofOrientation[top?'topCorrections':'undersideCorrections']+=fixed.corrected;
  }
  add(geometry,material,scope+'_'+(cut?'roof_':'body_')+material);
 }
}
function kindFor(mesh){
 const name=mesh.name.toLowerCase();
 if(/mattress|blanket|pillow|sack/.test(name))return 'cloth';
 if(/hearth|firebox|lintel|partition-/.test(name)&&!/skirting/.test(name))return 'plaster';
 if(/band|hoop|hasp|latch|handle/.test(name))return 'iron';
 return 'wood';
}
function exportDoor(g,id){
 g.updateMatrixWorld(true);
 const inverse=g.matrixWorld.clone().invert(),p=g.getWorldPosition(new THREE.Vector3()).sub(origin);
 doors.push({name:id,pivot:[p.x,p.y,p.z].map(round),closed:g.userData.closedAngle*180/Math.PI,open:g.userData.openAngle*180/Math.PI});
 g.traverse(m=>{if(m.isMesh)add(m.geometry,kindFor(m),id+'_'+kindFor(m),m.material.color,inverse.clone().multiply(m.matrixWorld),new THREE.Vector3());});
}
groupGeometry(edit,'house',true);
interior.root.updateMatrixWorld(true);
const doorSet=new Set(interior.doorNodes);
interior.root.traverse(m=>{if(!m.isMesh)return;if(m.parent?.name===hearth.id&&m.name==='lintel')return;let p=m.parent;while(p){if(doorSet.has(p))return;p=p.parent;}
 const kind=/hearth slab|firebox back|hearth cheek|^lintel$/.test(m.name)?'stone':m.name==='firebox floor'?'soot':kindFor(m),floor=m.name==='floorboard'||m.name==='removable plank'||m.name==='pocket base';
 add(m.geometry,kind,'interior_'+(floor?'floor_':'body_')+kind,m.material.color,m.matrixWorld);
});
for(const g of edit.doorNodes)exportDoor(g,g.name);
for(const g of interior.doorNodes)exportDoor(g,g.name);
// Preserve the original barn roof, trim, glazing, plinth and facade details, but replace its solid mass with a hollow shell.
const solid=barn.groups.wall[0];solid.computeBoundingBox();const min=solid.boundingBox.min,max=solid.boundingBox.max;
const color=new THREE.Color().fromBufferAttribute(solid.attributes.color,0);
const originalDoor=barn.groups.dark[0];originalDoor.computeBoundingBox();const db=originalDoor.boundingBox;
const axis=(db.max.x-db.min.x)<(db.max.z-db.min.z)?'x':'z',u=axis==='x'?'z':'x',sgn=(db.min[axis]+db.max[axis])<(min[axis]+max[axis])?-1:1;
const doorWidth=db.max[u]-db.min[u],doorHeight=db.max.y-barn.floorY,doorCenter=(db.min[u]+db.max[u])/2;
const exclude=new Set([solid,originalDoor]);
for(const g of barn.groups.wall){if(g===solid)continue;g.computeBoundingBox();const d=g.boundingBox,s=d.getSize(new THREE.Vector3()),c=d.getCenter(new THREE.Vector3());
 if(Math.abs(c[u]-doorCenter)<doorWidth*.6&&Math.abs(c[axis]-(db.min[axis]+db.max[axis])/2)<.25&&c.y<barn.floorY+doorHeight+.15&&(s.y>doorHeight*.55||s[u]>doorWidth*.7))exclude.add(g);
}
for(const k in barn.groups)barn.groups[k]=barn.groups[k].filter(g=>!exclude.has(g));
groupGeometry(barn,'barn',false);
function box(kind,key,w,h,d,x,y,z,col=color){const g=new THREE.BoxGeometry(w,h,d);g.translate(x,y,z);add(g,kind,key,col);}
const wallT=.15,wh=max.y-min.y;
for(const ax of ['x','z'])for(const sign of [-1,1]){
 const along=ax==='x'?'z':'x',low=min[along]+(ax==='x'?wallT:0),high=max[along]-(ax==='x'?wallT:0),normal=sign<0?min[ax]+wallT/2:max[ax]-wallT/2;
 const panel=(a,c,y0,y1)=>{if(c-a<.01||y1-y0<.01)return;const s=c-a,center=(a+c)/2,y=(y0+y1)/2;
 if(ax==='x')box('wood','barn_body_wood',wallT,y1-y0,s,normal,y,center);else box('wood','barn_body_wood',s,y1-y0,wallT,center,y,normal);};
 if(ax===axis&&sign===sgn){panel(low,db.min[u],min.y,max.y);panel(db.max[u],high,min.y,max.y);panel(db.min[u],db.max[u],barn.floorY+doorHeight,max.y);}
 else panel(low,high,min.y,max.y);
}
const bx=(min.x+max.x)/2,bz=(min.z+max.z)/2;
box('wood','barn_floor_wood',b.w-.25,.045,b.d-.25,bx,barn.floorY+.0225,bz,new THREE.Color(0x806343));
for(const x of [min.x+.4,bx,max.x-.4])for(const z of [min.z+.4,max.z-.4])box('wood','barn_body_wood',.21,wh,.21,x,barn.floorY+wh/2,z,new THREE.Color(0x503821));
for(const x of [min.x+.4,bx,max.x-.4])box('wood','barn_body_wood',.24,.28,b.d-.4,x,max.y-.18,bz,new THREE.Color(0x503821));
for(let i=0;i<4;i++)box('wood','barn_body_wood',.12,1.1,2.2,min.x+1.1+i*1.15,barn.floorY+.55,max.z-1.25,new THREE.Color(0x6c4b2b));
for(let i=0;i<6;i++)box('straw','barn_body_straw',.9,.45,.55,max.x-1.1-i%2*.95,barn.floorY+.225+Math.floor(i/2)*.45,max.z-.65,new THREE.Color(0xb89948));
// Barn door leaves, genuine hinges and openable meshes.
for(const side of [-1,1]){
 const pivot=new THREE.Vector3();pivot[axis]=sgn<0?min[axis]+wallT/2:max[axis]-wallT/2;pivot[u]=side<0?db.min[u]:db.max[u];pivot.y=barn.floorY;
 const hinge=new THREE.Group();hinge.name='barn-door-'+(side<0?'left':'right');hinge.position.copy(pivot);
 const angle=axis==='z'?0:-Math.PI/2;hinge.rotation.y=angle;
 const inward=axis==='z'?1:1,sign=side<0?1:-1;hinge.userData={closedAngle:angle,openAngle:angle+side*sgn*Math.PI/2};
 const width=doorWidth/2-.025,mat=new THREE.MeshStandardMaterial({color:0x695039});
 for(let i=0;i<8;i++){const m=new THREE.Mesh(new THREE.BoxGeometry(width/8-.003,doorHeight-.04,.07),mat);m.position.set(sign*(i+.5)*width/8,doorHeight/2,0);hinge.add(m);}
 for(const y of [.4,doorHeight-.4]){const m=new THREE.Mesh(new THREE.BoxGeometry(width,.13,.035),mat);m.position.set(sign*width/2,y,.045);hinge.add(m);}
 exportDoor(hinge,hinge.name);
}
// Clear intended approach points from the source furnishings/plan, rather than furniture-occupied room centres.
const roomTargets={common:[10,7.5],parents:[6,13.5],children:[15.5,13.5],hall:[10,15],kitchen:[10,24]};
const rooms=pd.plan.rooms.map(([id,x,z,xx,zz])=>{const p=roomTargets[id]||[(x+xx)/2,(z+zz)/2];return {name:id,point:[p[0]*h.w/20,base.floorY-origin.y+.05,p[1]*h.d/28].map(round)};});
const hearthGeometry={x:round((hearth.bounds[0]+hearth.bounds[2])/2-origin.x),z:round((hearth.bounds[1]+hearth.bounds[3])/2-origin.z),width:round(hearth.bounds[2]-hearth.bounds[0]),depth:round(hearth.bounds[3]-hearth.bounds[1]),floor:round(base.floorY-origin.y+.035),height:round(hearth.height),oldStackCount:stacks.length,removedPieces:oldStacks.size};
const shell=cleanWallShell(groups.get('house_body_limewash'));
if(shell.metrics.internalFacePairsRemoved!==36||shell.metrics.trianglesAfter!==288||shell.metrics.exposedQuadsPreserved!==144)throw Error('Unexpected Twaine wall shell cleanup '+JSON.stringify(shell.metrics));
groups.set(shell.part.name,shell.part);
console.log('WALL_SHELL_CLEANUP_OK '+JSON.stringify(shell.metrics));
if(roofFinish.houseRidgeCaps!==7)throw Error('Ridge cap regression '+JSON.stringify(roofFinish));
console.log('ROOF_FINISH_OK '+JSON.stringify(roofFinish));
const result={roofFinish,accessCleanup,wallShell:shell.metrics,roofOrientation,hearth:hearthGeometry,facade:{removedWindowDecorations:facade.removedWindowDecorations,assemblies:facade.assemblies,sideCounts:facade.sideCounts,limewashPatches:facade.patches.size},sourceCommit:src.sourceCommit,sourceBlob:src.sourceBlob,houseWidth:h.w,houseDepth:h.d,barnWidth:b.w,barnDepth:b.d,houseFloor:base.floorY-origin.y+.035,rooms,doors,parts:[...groups.values()],originalHousePieces:Object.values(base.groups).flat().length,originalBarnPieces,retainedHousePieces,windowApertures,furnishingRecords:pd.plan.items.length};
const vertices=result.parts.reduce((a,p)=>a+p.positions.length/3,0);
if(result.doors.length!==6||result.rooms.length!==5||vertices<8000)throw Error('Detail export incomplete '+vertices+' / '+result.doors.length);
writeFileSync(process.argv[2],JSON.stringify(result));console.log('FARM_SOURCE_EXPORT_OK vertices='+vertices+' meshes='+result.parts.length+' doors='+result.doors.length);
