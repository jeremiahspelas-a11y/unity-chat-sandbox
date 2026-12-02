// Twaine original-shell interior adapter. Source coordinates remain unchanged.
export function interiorMetrics(record,plan,foundation){
 const sx=record.w/plan.house[0],sz=record.d/plan.house[1];
 const t=.14,x0=record.c[0]-150-record.w/2,z0=record.c[1]-112.5-record.d/2;
 const rect=(a,b,c,d)=>[x0+a*sx,z0+b*sz,x0+c*sx,z0+d*sz];
 const cache=rect(...foundation.cache.bounds);
 const walls=plan.walls.slice(6).map((w,i)=>{const adjusted=[...w];if(i>=4)adjusted[3]=16.75;const a=rect(...adjusted);return {id:'partition-'+i,bounds:a}});
 const doors=plan.doorways.filter(d=>d[0]==='parents'||d[0]==='children').map(d=>({id:d[0],x:x0+d[1]*sx,z0:z0+16.75*sz,z1:z0+19.75*sz,sign:d[0]==='parents'?1:-1}));
 const items=plan.items.map(([id,room,kind,x,z,w,d,h,anchor,approach])=>({id,room,kind,bounds:rect(x,z,x+w,z+d),height:h*.3048,anchor,approach:rect(...approach,...approach).slice(0,2)}));
 return {sx,sz,x0,z0,t,cache,walls,doors,items,rect};
}
export function buildInterior(THREE,record,base,edit,plan,foundation){
 const M=interiorMetrics(record,plan,foundation),{x0,z0,cache}=M,FL=base.floorY;
 const root=new THREE.Group(), floor=new THREE.Group(), partitions=new THREE.Group(), furniture=new THREE.Group();
 root.name='source-house-interior';root.add(floor,partitions,furniture);
 const mat=(color,roughness=.85)=>new THREE.MeshStandardMaterial({color,roughness,depthTest:true,depthWrite:true});
 const wood=mat(0x725037),edge=mat(0x493427),linen=mat(0xaea18b),blanket=mat(0x6e7860),plaster=mat(0xc6bba1),stone=mat(0x77746a),iron=mat(0x343333,.63),dark=mat(0x292622);
 const mesh=(parent,name,w,h,d,x,y,z,material)=>{if(!(w>0&&h>0&&d>0))throw Error('Invalid box '+name);const m=new THREE.Mesh(new THREE.BoxGeometry(w,h,d),material);m.name=name;m.position.set(x,y,z);m.castShadow=m.receiveShadow=true;parent.add(m);return m};
 const block=(parent,name,b,y,h,material)=>mesh(parent,name,b[2]-b[0],h,b[3]-b[1],(b[0]+b[2])/2,y+h/2,(b[1]+b[3])/2,material);
 const carve=(b,hole)=>{const [a,bz,c,d]=b,[u,v,w,q]=hole;const ix0=Math.max(a,u),ix1=Math.min(c,w),iz0=Math.max(bz,v),iz1=Math.min(d,q);if(ix1<=ix0||iz1<=iz0)return [b];return [[a,bz,ix0,d],[ix1,bz,c,d],[ix0,bz,ix1,iz0],[ix0,iz1,ix1,d]].filter(r=>r[2]-r[0]>1e-5&&r[3]-r[1]>1e-5)};
 // Replace only the original solid plinth, retaining its outside bounds and lower solid mass.
 const found=edit.groups.stone.filter(g=>{g.computeBoundingBox();const b=g.boundingBox,s=b.getSize(new THREE.Vector3());return Math.abs(s.x-(record.w+.2))<.001&&Math.abs(s.z-(record.d+.2))<.001&&Math.abs(b.max.y-FL)<.001});
 if(found.length!==1)throw Error('Original foundation not uniquely located');
 const original=found[0],b=original.boundingBox,old=[b.min.x,b.min.z,b.max.x,b.max.z],bottom=FL-.23;
 const color=new THREE.Color().fromBufferAttribute(original.attributes.color,0);
 const patch=(r,y0,y1)=>{if(y1<=y0)throw Error('Cache below original foundation');const g=new THREE.BoxGeometry(r[2]-r[0],y1-y0,r[3]-r[1]).toNonIndexed();g.translate((r[0]+r[2])/2,(y0+y1)/2,(r[1]+r[3])/2);const a=[];for(let i=0;i<g.attributes.position.count;i++)a.push(color.r,color.g,color.b);g.setAttribute('color',new THREE.Float32BufferAttribute(a,3));return g};
 edit.groups.stone=edit.groups.stone.filter(g=>g!==original);
 edit.groups.stone.push(patch(old,b.min.y,bottom),...carve(old,cache).map(r=>patch(r,bottom,FL)));
 const [a,c,d,e]=cache;const floorTop=FL+.035;
 // Individual floorboards; the cache is a real opening, not an opaque overlay.
 const inside=[x0+M.t,z0+M.t,x0+record.w-M.t,z0+record.d-M.t],n=Math.ceil((inside[2]-inside[0])/.19);
 const shades=[0x8a694a,0x907052,0x87664a,0x947658,0x806044].map(c=>mat(c));
 for(let i=0;i<n;i++){const x=inside[0]+(inside[2]-inside[0])*i/n,xx=inside[0]+(inside[2]-inside[0])*(i+1)/n;for(const r of carve([x,inside[1],xx,inside[3]],cache)){const q=[r[0]+.001,r[1]+.001,r[2]-.001,r[3]-.001];if(q[2]>q[0]&&q[3]>q[1])block(floor,'floorboard',q,FL-.003,.038,shades[i%shades.length]);}}
 const pocket=new THREE.Group();pocket.name='cache-pocket';floor.add(pocket);
 block(pocket,'pocket base',[a,c,d,e],bottom,.018,edge);
 const bag=new THREE.Mesh(new THREE.SphereGeometry(1,12,8),mat(0x9e8a68));bag.name='coin sack';bag.scale.set((d-a)*.36,.065,(e-c)*.32);bag.position.set((a+d)/2,bottom+.083,(c+e)/2);pocket.add(bag);
 const flap=new THREE.Group();flap.name='loose bedroom plank';flap.position.set(a,floorTop-.019,(c+e)/2);floor.add(flap);
 mesh(flap,'removable plank',d-a-.002,.038,e-c-.002,(d-a)/2,0,0,wood);
 const setCacheOpen=open=>{flap.rotation.z=open?Math.PI*.52:0;flap.userData.open=!!open;};
 // Reuse room plan, but make all partitions full thickness, with actual doorway gaps.
 for(const w of M.walls){const b=w.bounds,wide=b[2]-b[0]>=b[3]-b[1],h=2.35;block(partitions,w.id,b,floorTop,h,plaster);
 const rail=wide?[b[0],b[1]-.015,b[2],b[3]+.015]:[b[0]-.015,b[1],b[2]+.015,b[3]];block(partitions,w.id+'-skirting',rail,floorTop,.105,edge);}
 const doorNodes=[];
 for(const d of M.doors){const len=d.z1-d.z0,th=.085,wallWidth=.25*M.sx,half=wallWidth/2,frame=.045,h=1.99;
 // Header and jambs leave a real walk-through opening.
 block(partitions,d.id+' lintel',[d.x-half,d.z0,d.x+half,d.z1],floorTop+h,2.35-h,plaster);
 for(const z of [d.z0,d.z1-frame])mesh(partitions,d.id+' jamb',wallWidth+.045,h,frame,d.x,floorTop+h/2,z+frame/2,edge);
 const g=new THREE.Group();g.name='interior-door-'+d.id;g.position.set(d.x,floorTop,d.z1-frame-.008);
 const width=len-frame*2-.016;
 for(let i=0;i<4;i++)mesh(g,'door board',.039,h-.035,width/4-.002,0,(h-.035)/2,-(i+.5)*width/4,wood);
 for(const y of [.38,1.57])mesh(g,'door brace',.018,.065,width*.89,.025,y,-width/2,edge);
 mesh(g,'latch',.045,.043,.105,.043,1.01,-width+.09,iron);g.userData={closedAngle:0,openAngle:d.sign*Math.PI/2,open:false};
 partitions.add(g);doorNodes.push(g);}
 const setDoorOpen=(g,open)=>{g.userData.open=!!open;g.rotation.y=open?g.userData.openAngle:0};
 // Modular furnished assemblies use the measured room-plan envelopes, never alter exterior scale.
 for(const item of M.items){const [x,z,xx,zz]=item.bounds,w=xx-x,d=zz-z,h=item.height,cx=(x+xx)/2,cz=(z+zz)/2,g=new THREE.Group();g.name=item.id;g.userData.room=item.room;g.position.set(cx,floorTop,cz);furniture.add(g);
 const box=(name,w,h,d,x,y,z,m=wood)=>mesh(g,name,w,h,d,x,y,z,m);
 const legs=(top,th=.065)=>{for(const X of [-1,1])for(const Z of [-1,1])box('leg',th,top,th,X*(w/2-th*.85),top/2,Z*(d/2-th*.85),edge)};
 const tabletop=(height)=>{const top=.055;legs(height-top);box('planked top',w,top,d,0,height-top/2,0);};
 if(item.kind==='table'||item.kind==='counter'||item.kind==='stool'||item.kind==='bench'){const seat=item.id==='settle'?.45:h;tabletop(seat);if(item.id==='settle')box('back',w,h-seat,.065,0,(seat+h)/2,-d/2+.04);}
 else if(item.kind==='bed'||item.kind==='bunk'){const bunk=item.kind==='bunk',levels=bunk?[.36,1.29]:[.34];for(const lv of levels){box('bed rails',w,.11,d,0,lv,0,edge);box('mattress',w-.085,.14,d-.10,0,lv+.125,0,linen);box('blanket',w-.10,.025,d*.63,0,lv+.205,d*.12,blanket);box('pillow',w*.55,.09,d*.18,0,lv+.23,-d*.32,linen);}
 for(const X of [-1,1])for(const Z of [-1,1])box('bedpost',.075,bunk?h:.61,.075,X*(w/2-.04),(bunk?h:.61)/2,Z*(d/2-.04),edge);
 if(bunk){for(const X of [-1,1])box('ladder upright',.045,1.31,.045,X*.145,.655,d/2-.03,edge);for(let y=.25;y<1.3;y+=.25)box('ladder rung',.33,.035,.04,0,y,d/2-.03,edge);}}
 else if(item.kind==='chest'){box('chest body',w,h*.82,d,0,h*.41,0);box('lid',w,h*.18,d,0,h*.91,0,edge);for(const X of [-1,1])box('iron band',.043,h,d+.005,X*w*.30,h/2,0,iron);box('hasp',.075,.11,.02,0,h*.72,d/2+.012,iron);}
 else if(item.kind==='barrel'){const m=new THREE.Mesh(new THREE.CylinderGeometry(w*.43,w*.39,h,16),wood);m.position.y=h/2;m.castShadow=m.receiveShadow=true;g.add(m);for(const y of [h*.18,h*.77]){const hoop=new THREE.Mesh(new THREE.CylinderGeometry(w*.445,w*.445,.035,16),iron);hoop.position.y=y;g.add(hoop);}}
 else if(item.kind==='hearth'){box('hearth slab',w,.13,d,0,.065,0,stone);box('firebox back',.15,h,d,-w/2+.075,h/2,0,stone);for(const Z of [-1,1])box('hearth cheek',w,h*.52,.17,0,h*.26,Z*(d/2-.085),stone);box('lintel',w,h*.32,d,0,h*.68,0,stone);box('firebox floor',w-.18,.025,d-.34,.065,.145,0,dark);}
 }
 root.userData={floorTop,roomCount:plan.rooms.length,sourceDimensions:[record.w,record.d],sleepCapacity:plan.sleepCapacity};
 return {root,floor,partitions,furniture,doorNodes,setDoorOpen,setCacheOpen,flap,metrics:M};
}
