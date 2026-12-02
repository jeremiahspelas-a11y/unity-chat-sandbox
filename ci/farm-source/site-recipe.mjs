// Pure data compiler; usable in the fast preflight without Unity, Three.js or network.
const finite=(x)=>Number.isFinite(x);
const positive=(x)=>finite(x)&&x>0;
const vec=(a,n)=>Array.isArray(a)&&a.length===n&&a.every(finite);
function need(ok,message){if(!ok)throw Error(message);}
export function compileSite(recipe,record,plan,floor){
 need(recipe.schema===1&&typeof recipe.siteId==='string'&&recipe.siteId.length>0,'Invalid site identity');
 need(recipe.units==='m','Site recipe must use meters');
 need(positive(record.w)&&positive(record.d)&&positive(plan.house[0])&&positive(plan.house[1])&&finite(floor),'Invalid source dimensions');
 const sx=record.w/plan.house[0],sz=record.d/plan.house[1],scaleY=plan.metersPerUnit;
 need(positive(scaleY),'Invalid source height scale');
 const names=new Set();
 function id(v){need(typeof v==='string'&&v.trim()&&!names.has(v),'Missing or duplicate site id: '+v);names.add(v);}
 const tracks=(recipe.tracks||[]).map(t=>{id(t.id);need(positive(t.width)&&Array.isArray(t.knots)&&t.knots.length>=2&&t.knots.every(p=>vec(p,3)),'Invalid track '+t.id);for(let i=1;i<t.knots.length;i++)need(Math.hypot(t.knots[i][0]-t.knots[i-1][0],t.knots[i][2]-t.knots[i-1][2])>.01,'Duplicate track knot '+t.id);return {...t,points:t.knots.map(p=>({x:p[0],y:p[1],z:p[2]})),knots:undefined};});
 const fences=(recipe.fences||[]).map(f=>{id(f.id);need(vec(f.start,3)&&vec(f.end,3)&&Number.isInteger(f.segments)&&f.segments>0&&f.segments<=200,'Invalid fence '+f.id);need(Math.hypot(f.end[0]-f.start[0],f.end[2]-f.start[2])>.1,'Zero fence '+f.id);return f;});
 const gardens=(recipe.gardens||[]).map(g=>{id(g.id);need(finite(g.centerX)&&finite(g.firstZ)&&Number.isInteger(g.rows)&&g.rows>0&&g.rows<=50&&positive(g.rowSpacing)&&positive(g.bedWidth)&&positive(g.bedDepth)&&Number.isInteger(g.plantsPerRow)&&g.plantsPerRow>0&&g.plantsPerRow<=100,'Invalid garden '+g.id);return g;});
 const furniture=new Map(plan.items.map(i=>[i[0],i]));
 const props=(recipe.props||[]).map(p=>{id(p.id);need(p.asset==='lantern'&&positive(p.height),'Invalid prop '+p.id);const i=furniture.get(p.anchor);need(i,'Unknown furniture anchor '+p.anchor);const [name,room,kind,x,z,w,d,h]=i;need(['table','counter'].includes(kind),'Prop anchor has no supported surface: '+name);return {id:p.id,asset:p.asset,anchor:name,room,height:p.height,position:[(x+w/2)*sx,floor+h*scaleY,(z+d/2)*sz]};});
 const rooms=plan.rooms.map(([name,x,z,xx,zz])=>{const p=recipe.roomTargets?.[name]||[(x+xx)/2,(z+zz)/2];need(vec(p,2)&&p[0]>x&&p[0]<xx&&p[1]>z&&p[1]<zz,'Room approach outside '+name);return {name,point:[p[0]*sx,floor+.015,p[1]*sz]};});
 const b=recipe.budgets;need(b&&positive(b.maxSourceTriangles)&&positive(b.maxBuildBytes)&&finite(b.minimumReachableRoomFraction)&&b.minimumReachableRoomFraction>=0&&b.minimumReachableRoomFraction<=1&&typeof b.requireBrowser==='boolean','Invalid site budgets');
 return {siteId:recipe.siteId,tracks,fences,gardens,props,rooms,budgets:b};
}
