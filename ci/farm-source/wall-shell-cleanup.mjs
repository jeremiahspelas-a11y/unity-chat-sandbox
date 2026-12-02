// Remove only paired coincident opposing faces of the original segmented wall solid.
// Source positions rounded to 1e-5 m; indexed triangles are per box face.
export function cleanWallShell(p){
 if(p.name!=='house_body_limewash')throw Error('Unexpected wall mesh '+p.name);
 const count=p.positions.length/3;
 if(count!==p.pieces*36||p.indices.length!==count||p.normals.length!==count*3)throw Error('Unexpected source patch topology');
 const faces=new Map(),groups=[];
 for(let i=0;i<count;i+=6){
  const pts=new Set();
  for(let j=i;j<i+6;j++)pts.add(p.positions.slice(j*3,j*3+3).map(x=>Math.round(x*1e5)).join(','));
  if(pts.size!==4)throw Error('Wall face is not a quad');
  const key=[...pts].sort().join(';'),arr=faces.get(key)||[];arr.push(i);faces.set(key,arr);
  groups.push(i);
 }
 const removed=new Set();
 for(const g of faces.values()){
  if(g.length===1)continue;
  if(g.length!==2)throw Error('Unexpected wall face multiplicity '+g.length);
  const [a,b]=g.map(i=>p.normals.slice(i*3,i*3+3));
  if(a.reduce((s,x,j)=>s+x*b[j],0)>-.999)throw Error('Coincident wall faces not opposing');
  g.forEach(i=>removed.add(i));
 }
 const out={...p,positions:[],normals:[],colors:[],uv:[],indices:[]};
 for(const i of groups){
  if(removed.has(i))continue;
  const first=out.positions.length/3;
  for(const [k,dim] of [['positions',3],['normals',3],['colors',3],['uv',2]])out[k].push(...p[k].slice(i*dim,(i+6)*dim));
  for(const idx of p.indices.slice(i,i+6)){
   if(idx<i||idx>=i+6)throw Error('Wall face index crosses a quad');
   out.indices.push(first+idx-i);
  }
 }
 return {part:out,metrics:{wallPatches:p.pieces,verticesBefore:count,verticesAfter:out.positions.length/3,trianglesBefore:p.indices.length/3,trianglesAfter:out.indices.length/3,internalFacePairsRemoved:removed.size/2,exposedQuadsPreserved:groups.length-removed.size}};
}
