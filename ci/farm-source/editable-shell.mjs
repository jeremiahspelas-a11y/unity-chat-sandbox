import {buildOriginalGeometry} from './original-generator.mjs';
// Edit the source generator's solid facade, not its building proportions or roof/porch geometry.
// All units are meters. Preserve the existing seed and sampled terrain datum.
export function buildEditableHouse(THREE, record, base=buildOriginalGeometry(THREE,record)){
 if(record.type!=='house')throw Error('Editable shell currently supports houses only');
 const G=Object.fromEntries(Object.entries(base.groups).map(([k,v])=>[k,[...v]]));
 const bbox=g=>{g.computeBoundingBox();return {min:g.boundingBox.min,max:g.boundingBox.max,c:g.boundingBox.getCenter(new THREE.Vector3()),s:g.boundingBox.getSize(new THREE.Vector3())}};
 const solid=G.wall[0],bounds=bbox(solid),tol=.0002,t=.14;
 if(Math.abs(bounds.s.x-record.w)>tol||Math.abs(bounds.s.z-record.d)>tol||Math.abs(bounds.s.y-base.wallHeight)>tol)throw Error('Source shell does not match record');
 const {min,max}=bounds,originalColor=solid.attributes.color,position=solid.attributes.position;
 let hi,lo;for(let i=0;i<position.count;i++){const c=new THREE.Color().fromBufferAttribute(originalColor,i);if(position.getY(i)>max.y-tol)hi=c;else if(position.getY(i)<min.y+tol)lo=c;}if(!hi||!lo)throw Error('Missing source shading');
 const aperture=(g,kind)=>{const b=bbox(g),axis=b.s.x<b.s.z?'x':'z',u=axis==='x'?'z':'x',sign=b.c[axis]<(min[axis]+max[axis])/2?-1:1;return {kind,axis,u,sign,u0:b.min[u],u1:b.max[u],y0:kind==='door'?base.floorY:b.min.y,y1:b.max.y,normal:sign<0?min[axis]:max[axis],original:g}};
 const doors=G.dark.map(g=>aperture(g,'door')),windows=[...G.glassL,...G.glassD].map(g=>aperture(g,'window')),openings=[...doors,...windows];
 if(doors.length!==2)throw Error('Expected two original house doors');
 const removed=new Set([solid,...G.dark]),added=[];
 const painted=(w,h,d,x,y,z,top=hi,bottom=lo)=>{const g=new THREE.BoxGeometry(w,h,d).toNonIndexed();g.translate(x,y,z);const p=g.attributes.position,c=[];for(let i=0;i<p.count;i++){const col=p.getY(i)<base.floorY+.6?bottom:top;c.push(col.r,col.g,col.b);}g.setAttribute('color',new THREE.Float32BufferAttribute(c,3));return g;};
 const add=g=>{G.wall.push(g);added.push(g)};
 for(const axis of ['z','x'])for(const sign of [-1,1]){
  const u=axis==='x'?'z':'x',n=sign<0?min[axis]+t/2:max[axis]-t/2,low=min[u]+(axis==='x'?t:0),high=max[u]-(axis==='x'?t:0);
  const list=openings.filter(o=>o.axis===axis&&o.sign===sign);
  const clip=(v,a,b)=>Math.min(b,Math.max(a,v)),sorted=a=>[...new Set(a)].sort((a,b)=>a-b),xs=sorted([low,high,...list.flatMap(o=>[clip(o.u0,low,high),clip(o.u1,low,high)])]),ys=sorted([min.y,max.y,...list.flatMap(o=>[clip(o.y0,min.y,max.y),clip(o.y1,min.y,max.y)])]);
  for(let i=1;i<xs.length;i++)for(let j=1;j<ys.length;j++){const w=xs[i]-xs[i-1],h=ys[j]-ys[j-1],uc=(xs[i]+xs[i-1])/2,y=(ys[j]+ys[j-1])/2;if(w<tol||h<tol||list.some(o=>uc>o.u0&&uc<o.u1&&y>o.y0&&y<o.y1))continue;add(axis==='z'?painted(w,h,t,uc,y,n):painted(t,h,w,n,y,uc));}
 }
 const patches=[...added],doorNodes=[];
 for(const o of doors){
  const b=bbox(o.original),width=o.u1-o.u0,height=o.y1-o.y0;
  const overlay=G.wall.find(g=>{if(g===solid||added.includes(g))return false;const q=bbox(g);return Math.abs(q.c[o.u]-b.c[o.u])<.004&&Math.abs(q.c[o.axis]-b.c[o.axis])<.004&&Math.abs(q.s[o.u]-(width+.18))<.004&&Math.abs(q.s.y-(height+.12))<.004});
  if(!overlay)throw Error('Original decorative door overlay not found');
  removed.add(overlay);const tint=new THREE.Color().fromBufferAttribute(overlay.attributes.color,0);
  // Jambs sit outside clear aperture. Preserve facade color from the removed original door.
  const outside=o.normal+o.sign*.025,frame=.085,depth=.13;
  for(const u of [o.u0-frame/2,o.u1+frame/2])add(o.axis==='z'?painted(frame,height+.04,depth,u,o.y0+height/2,outside,tint,tint):painted(depth,height+.04,frame,outside,o.y0+height/2,u,tint,tint));
  const uc=(o.u0+o.u1)/2;add(o.axis==='z'?painted(width+2*frame,.09,depth,uc,o.y1+.045,outside,tint,tint):painted(depth,.09,width+2*frame,outside,o.y1+.045,uc,tint,tint));
  const hinge=new THREE.Group(),normal=o.normal-o.sign*t/2,baseRot=o.axis==='z'?0:-Math.PI/2,openSign=o.axis==='z'?o.sign:-o.sign;
  hinge.name='source-door-'+(o.axis==='z'?(o.sign<0?'north':'south'):(o.sign<0?'west':'east'));
  hinge.position.set(o.axis==='z'?o.u0+.01:normal,o.y0+.01,o.axis==='z'?normal:o.u0+.01);hinge.rotation.y=baseRot;
  const leafWidth=width-.02,leafHeight=height-.025,boards=Math.max(3,Math.round(leafWidth/.17));
  const mat=new THREE.MeshStandardMaterial({color:tint,roughness:.9,depthTest:true,depthWrite:true});
  for(let i=0;i<boards;i++){const w=leafWidth/boards,g=new THREE.BoxGeometry(w-.002,leafHeight,.045),m=new THREE.Mesh(g,mat);m.position.set((i+.5)*w,leafHeight/2,0);m.castShadow=m.receiveShadow=true;hinge.add(m);}
  const iron=new THREE.MeshStandardMaterial({color:0x292522,roughness:.65,metalness:.35});
  for(const y of [.36,leafHeight-.32]){const m=new THREE.Mesh(new THREE.BoxGeometry(leafWidth*.7,.048,.016),iron);m.position.set(leafWidth*.35,y,.03);hinge.add(m);}
  const handle=new THREE.Mesh(new THREE.SphereGeometry(.027,10,8),iron);handle.position.set(leafWidth-.10,Math.min(1.04,leafHeight*.55),.052);hinge.add(handle);
  hinge.userData={closedAngle:baseRot,openAngle:baseRot+openSign*Math.PI/2,open:false};
  doorNodes.push(hinge);
 }
 for(const k of Object.keys(G))G[k]=G[k].filter(g=>!removed.has(g));
 return {...base,groups:G,doorNodes,openings,wallPatches:patches,removed,added,wallThickness:t,sourceBounds:bounds};
}
export function setDoorOpen(hinge,open){hinge.userData.open=!!open;hinge.rotation.y=open?hinge.userData.openAngle:hinge.userData.closedAngle;hinge.updateMatrixWorld(true);}
