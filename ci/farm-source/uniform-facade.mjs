// Normalize all four elevations, preserving the source aperture positions and house dimensions.
export function normalizeFacade(THREE,edit){
 const bounds=edit.sourceBounds,patches=new Set(edit.wallPatches),doorFrames=new Set(edit.added.filter(g=>!patches.has(g)));
 const windows=edit.openings.filter(o=>o.kind==='window');
 const removed=new Set(),assemblies=[];
 const frameTint=new THREE.Color(0xe4ded0),shutterTint=new THREE.Color(0x3c5143),glassTint=new THREE.Color(0x918e77);
 function box(w,h,d,x,y,z,tint){
  const g=new THREE.BoxGeometry(w,h,d).toNonIndexed();g.translate(x,y,z);
  const c=[];for(let i=0;i<g.attributes.position.count;i++)c.push(tint.r,tint.g,tint.b);
  g.setAttribute('color',new THREE.Float32BufferAttribute(c,3));return g;
 }
 // Find and remove only decorative window pieces from the imported source. Leave porch, corner trim and roof alone.
 for(const g of edit.groups.wall){
  if(patches.has(g)||doorFrames.has(g))continue;
  g.computeBoundingBox();const q=g.boundingBox,c=q.getCenter(new THREE.Vector3()),s=q.getSize(new THREE.Vector3());
  for(const o of windows){
   const w=o.u1-o.u0,h=o.y1-o.y0,mid=(o.u0+o.u1)/2,y=(o.y0+o.y1)/2;
   if(Math.abs(c[o.axis]-o.normal)<.13 && s[o.axis]<.22 && s[o.u]<w+1.1 && s.y<h+.27 && s.y>.015 &&
      Math.abs(c[o.u]-mid)<w/2+.55 && Math.abs(c.y-y)<h/2+.1){
      removed.add(g);break;
   }
  }
 }
 edit.groups.wall=edit.groups.wall.filter(g=>!removed.has(g));
 // A single reusable profile with actual inner and outer casing, glazing centered in the wall, two shutters.
 const frames=[],shutters=[],panes=[];
 for(const o of windows){
  const w=o.u1-o.u0,h=o.y1-o.y0,uc=(o.u0+o.u1)/2,y=(o.y0+o.y1)/2;
  const toBox=(u,y,n,uw,hh,dep,tint)=>o.axis==='x'?box(dep,hh,uw,n,y,u,tint):box(uw,hh,dep,u,y,n,tint);
  for(const inner of [false,true]){
   const n=o.normal-o.sign*(inner?edit.wallThickness+.018:-.018);
   for(const u of [o.u0-.036,o.u1+.036])frames.push(toBox(u,y,n,.072,h+.144,.06,frameTint));
   for(const yy of [o.y0-.036,o.y1+.036])frames.push(toBox(uc,yy,n,w+.144,.072,.06,frameTint));
   frames.push(toBox(uc,o.y0-.045,n,w+.18,.045,.105,frameTint));
  }
  const n=o.normal-o.sign*edit.wallThickness/2;
  panes.push(toBox(uc,y,n,w-.018,h-.018,.024,glassTint));
  frames.push(toBox(uc,y,n,.035,h,.042,frameTint),toBox(uc,y,n,w,.035,.042,frameTint));
  for(const side of [-1,1]){
   const sw=w/2-.01,center=uc+side*(w/2+.09+sw/2),out=o.normal+o.sign*.07;
   for(let board=0;board<3;board++)shutters.push(toBox(center-sw/2+(board+.5)*sw/3,y,out,sw/3-.003,h,.045,shutterTint));
   for(const yy of [y-h*.31,y+h*.31])shutters.push(toBox(center,yy,out+o.sign*.028,sw,.06,.025,shutterTint));
  }
  assemblies.push({side:o.axis==='x'?(o.sign<0?'west':'east'):(o.sign<0?'north':'south'),width:w,height:h,innerCasings:1,outerCasings:1,shutters:2});
 }
 // Clear the old overlay glazing, then use the same assembly profile on every actual aperture.
 edit.groups.glassL=[];edit.groups.glassD=panes;
 edit.groups.windowtrim=frames;edit.groups.shutters=shutters;
 const sideCounts={north:0,east:0,south:0,west:0};for(const a of assemblies)sideCounts[a.side]++;
 if(assemblies.length!==windows.length||assemblies.length!==4||frames.length!==48||shutters.length!==40)throw Error('Incomplete standard window assemblies');
 return {patches,removedWindowDecorations:removed.size,assemblies,sideCounts};
}
