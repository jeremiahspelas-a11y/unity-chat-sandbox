// Exact source generator and helper routines from Orlane project-control site/index.html.
// Source blob 0c768b884d85b1e0a3ac896d992ad93620ae811a; Three r170. Adapter supplies the nine original terrain samples.
export function buildOriginalGeometry(THREE,record){
const W=300,H=225;const hAt=(x,z)=>{const p=record.heightSamples.find(p=>Math.abs(p.x-x)<1e-6&&Math.abs(p.z-z)<1e-6);if(!p)throw Error('Unverified terrain sample '+x+','+z);return p.y;};
const FT=0.3048,M={door:[3*FT,6.67*FT],win:[2.5*FT,3.5*FT],sill:2.75*FT,storey:9*FT,plinth:1.5*FT,post:8*FT,step:7/12*FT,oh:1.5*FT,chim:2.5*FT};
const STYLE={white:0xf4f1e8,peel:0xb5afa2,rot:0x6a5a48,wood:0x9a7a57,grey:0x8c8b86,board:0x7a6852,open:0x8f7253,stone:0xffffff};
const SHUT=[0x2f4a3a,0x3a4a63,0x6b2e24,0x4a3a2a],ROOF={white:0x6e5040,peel:0x5a554e,rot:0x4e463e,wood:0x6b5a48,grey:0x4c5058,board:0x50483f,open:0x5e4a3a,stone:0x5a6070};
const G={wall:[],roof:[],stone:[],dark:[],glassL:[],glassD:[]},CHIM=[];
const rngOf=s=>()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const tint=(g,c)=>{const n=g.attributes.position.count,a=new Float32Array(n*3);for(let i=0;i<n;i++){a[i*3]=c.r;a[i*3+1]=c.g;a[i*3+2]=c.b}g.setAttribute('color',new THREE.BufferAttribute(a,3));return g};
const box=(w,h,d,x,y,z)=>{const g=new THREE.BoxGeometry(w,h,d).toNonIndexed();g.translate(x,y,z);return g};
const sbox=(w,h,d,x,y,z)=>{const g=box(w,h,d,x,y,z),uv=g.attributes.uv;for(let i=0;i<uv.count;i++){const f=Math.floor(i/6);uv.setXY(i,uv.getX(i)*(f<2?d:w)/4,uv.getY(i)*(f===2||f===3?d/4:h/M.storey))}return g};
const poly=(pts,uvs)=>{const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.Float32BufferAttribute(pts.flat(),3));g.setAttribute('uv',new THREE.Float32BufferAttribute(uvs.flat(),2));g.computeVertexNormals();return g};
const quad=(a,b,c,d,U,V)=>poly([a,b,c,a,c,d],[[0,0],[U,0],[U,V],[0,0],[U,V],[0,V]]);
const offY=(g,dy,flip)=>{const q=g.clone(),p=q.attributes.position;for(let i=0;i<p.count;i++)p.setY(i,p.getY(i)+dy);
 if(flip)for(const at of Object.values(q.attributes)){const n=at.itemSize,A=at.array;for(let t=0;t+2<at.count;t+=3)for(let k=0;k<n;k++){const x=A[(t+1)*n+k];A[(t+1)*n+k]=A[(t+2)*n+k];A[(t+2)*n+k]=x}}
 q.computeVertexNormals();return q};   // parallel copy (roof undersides)
const _bq=new THREE.Quaternion(),_bz=new THREE.Vector3(0,0,1),_bd=new THREE.Vector3();
const beam=(a,b,w,h)=>{_bd.set(b[0]-a[0],b[1]-a[1],b[2]-a[2]);const L=_bd.length();_bd.normalize();const g=new THREE.BoxGeometry(w,h,L).toNonIndexed();
 _bq.setFromUnitVectors(_bz,_bd);g.applyQuaternion(_bq);g.translate((a[0]+b[0])/2,(a[1]+b[1])/2,(a[2]+b[2])/2);return g};
const WHITE=new THREE.Color(1,1,1);
// b: {c:[x,z] m, w (E-W), d (N-S), roof hip|gable, st, style, type house|barn|shed|hut, porch, front N|S|E|W, wear 0..1, collapsed, seed, col}
const shade=(g,c,yCut,k)=>{const p=g.attributes.position,n=p.count,a=new Float32Array(n*3);for(let i=0;i<n;i++){const f=p.getY(i)<yCut?k:1;a[i*3]=c.r*f;a[i*3+1]=c.g*f;a[i*3+2]=c.b*f}g.setAttribute('color',new THREE.BufferAttribute(a,3));return g};
function block(b){
 const r=rngOf(b.seed*7919+13),long=b.w>=b.d,L=Math.max(b.w,b.d),D=Math.min(b.w,b.d),P={wall:[],roof:[],stone:[],dark:[],glass:[]},[cx,cz]=b.c,wr=b.wear||0,typ=b.type||'house';
 const lr=rngOf(b.seed*31+7),lit=typ==='house'&&!b.collapsed&&wr<.65&&lr()<.62,glow=new THREE.Color(1,.72+.12*lr(),.42+.12*lr()).multiplyScalar(.7+.45*lr());   // someone still lives here: lamplight at night, a fire in the hearth
 let hmin=1e9,hmax=-1e9;for(const fx of[-.5,0,.5])for(const fz of[-.5,0,.5]){const h=hAt(cx+fx*b.w,cz+fz*b.d);hmin=Math.min(hmin,h);hmax=Math.max(hmax,h)}
 const FL=hmax+(typ==='barn'?.15:M.plinth),wh=b.collapsed?1.3:(typ==='shed'||typ==='hut'?7.5*FT:typ==='barn'?12*FT:M.storey*b.st),top=FL+wh,sty=b.style;
 const grime=new THREE.Color(0x4a4036),wc=new THREE.Color(STYLE[sty]).offsetHSL(0,0,(r()-.5)*.05).lerp(grime,wr*.35);
 const rc=new THREE.Color(b.col||ROOF[sty]).offsetHSL(0,0,(r()-.5)*.05).lerp(new THREE.Color(0x3e3a30),wr*.3),wallG=sty==='stone'?P.stone:P.wall,shut=new THREE.Color(SHUT[(r()*4)|0]).lerp(grime,wr*.4);
 const SIDE=long?{N:['z',-1],S:['z',1],E:['x',1],W:['x',-1]}:{N:['x',1],S:['x',-1],E:['z',1],W:['z',-1]},front=SIDE[b.front||'S'],back=[front[0],-front[1]];
 // walls (rising damp: bottom darker with wear) + stone plinth
 if(sty==='open'){wallG.push(shade(sbox(L,wh,D/2,0,FL+wh/2,-front[1]*D/4),wc,FL+.6,1-wr*.4));for(const fx of[-.5,0,.5])P.dark.push(box(.25,wh-.25,.25,fx*(L-.3),FL+(wh-.25)/2,front[1]*(D/2-.15)));P.dark.push(box(L,.25,.28,0,FL+wh-.125,front[1]*(D/2-.15)))}
 else wallG.push(shade(sbox(L,wh,D,0,FL+wh/2,0),wc,FL+.6,1-wr*.45));
 const trim=new THREE.Color(sty==='white'?0xe9e4d8:0x4a3a2c).lerp(grime,wr*.35);
 if(sty!=='stone'&&sty!=='open'&&!b.collapsed)for(const cx of[-1,1])for(const cz of[-1,1])P.wall.push(tint(box(.13,wh,.13,cx*(L/2+.01),FL+wh/2,cz*(D/2+.01)),trim));   // corner boards
 P.stone.push(box(L+.2,FL-hmin+.5,D+.2,0,(FL+hmin-.5)/2,0));
 if(b.collapsed){ // module #17: collapsed barn - wall stumps, roof slab fallen in, beams sticking out
  P.roof.push(tint(quad([-L/2,top+.4,-D/2],[L/2,top-.3,-D/2],[L/2,hmin+.15,D/2-.4],[-L/2,FL+1.6,D/2-.2],L/1.6,D/1.3),rc));
  for(let i=0;i<5;i++){const g=box(.2,.2,D*(.6+r()*.5),(r()-.5)*L*.8,FL+1+r(),(r()-.5)*D*.3);g.rotateX((r()-.5)*.9);g.rotateZ((r()-.5)*.5);P.wall.push(tint(g,new THREE.Color(0x5a4a3a)))}}
 else{
 // roof in strips so worn roofs sag along the ridge and the worst have holes; 9/12 gable or 8/12 hip, 18-inch eaves
 const p=b.roof==='hip'?8/12:9/12,oh=M.oh,Le=L+2*oh,De=D+2*oh,eave=top-oh*p,ridge=top+D/2*p,rl=b.roof==='hip'?Math.max(0,(Le-De)/2):Le/2;
 const sag=wr>.5?(wr-.5)*.6:0,f=x=>sag*Math.cos(Math.PI*x/Le),sl=Math.hypot(De/2,ridge-eave),V=sl/1.3,n=Math.max(2,Math.ceil(Le/1.5));
 for(const s of[-1,1])for(let i=0;i<n;i++){const t0=i/n,t1=(i+1)/n;if(wr>.85&&r()<.16)continue;
  const ex0=-Le/2+t0*Le,ex1=-Le/2+t1*Le,rx0=-rl+t0*2*rl,rx1=-rl+t1*2*rl,c=rc.clone().offsetHSL((r()-.5)*.02,0,(r()-.5)*.04-wr*.08*r());
  P.roof.push(tint(poly([[ex0,eave-f(ex0)*.4,s*De/2],[ex1,eave-f(ex1)*.4,s*De/2],[rx1,ridge-f(rx1),0],[ex0,eave-f(ex0)*.4,s*De/2],[rx1,ridge-f(rx1),0],[rx0,ridge-f(rx0),0]],
   [[t0*Le/1.6,0],[t1*Le/1.6,0],[t1*Le/1.6,V],[t0*Le/1.6,0],[t1*Le/1.6,V],[t0*Le/1.6,V]]),c));
  P.wall.push(tint(offY(poly([[ex0,eave-f(ex0)*.4,s*De/2],[ex1,eave-f(ex1)*.4,s*De/2],[rx1,ridge-f(rx1),0],[ex0,eave-f(ex0)*.4,s*De/2],[rx1,ridge-f(rx1),0],[rx0,ridge-f(rx0),0]],[[0,0],[1,0],[1,1],[0,0],[1,1],[0,1]]),-.13),wc.clone().lerp(new THREE.Color(0x4a3a2c),.65)));
  if(s===1&&rl>0){const mx=(rx0+rx1)/2;P.stone.push(box(rx1-rx0+.02,.16,.28,mx,ridge-f(mx)+.04,0))}}
 if(b.roof==='hip')for(const s of[-1,1]){const hp=poly([[s*Le/2,eave,-De/2],[s*Le/2,eave,De/2],[s*rl,ridge-f(rl),0]],[[0,0],[De/1.6,0],[De/3.2,V]]);P.roof.push(tint(hp,rc));P.wall.push(tint(offY(hp,-.13),wc.clone().lerp(new THREE.Color(0x4a3a2c),.65)))}
 else for(const s of[-1,1])wallG.push(shade(poly([[s*L/2,top,-D/2],[s*L/2,top,D/2],[s*L/2,ridge-f(L/2),0]],[[0,0],[D/4,0],[D/8,(ridge-top)/M.storey]]),wc,-1e9,1));
 for(const s of[-1,1])P.wall.push(tint(box(Le,.2,.05,0,eave-.07,s*(De/2+.02)),trim));   // fascia boards
 if(b.roof==='hip')for(const s of[-1,1])P.wall.push(tint(box(.05,.2,De,s*(Le/2+.02),eave-.07,0),trim));
 else for(const sx of[-1,1])for(const s of[-1,1]){const dy=ridge-eave,dzz=De/2,bl=Math.hypot(dy,dzz),g=box(.06,.22,bl,0,0,0);g.rotateX(s*Math.atan2(dy,dzz));g.translate(sx*(Le/2+.03),(eave+ridge)/2-.07,s*De/4);P.wall.push(tint(g,trim))}   // barge boards
 if(typ==='house'&&sty!=='open'&&r()<.75){const ex=(r()<.5?-1:1)*(L/2-.6),tp=ridge+3*FT-(wr>.7?.8:0),h=tp-top+1,czc=(r()-.5)*D*.3;P.stone.push(box(M.chim,h,M.chim,ex,tp-h/2,czc));if(lit)CHIM.push([(long?ex:czc)+cx-W/2,tp+.15,(long?czc:-ex)+cz-H/2,lr()]);if(wr<.7)P.stone.push(box(M.chim+.22,.12,M.chim+.22,ex,tp+.06,czc))}}   // chimney + cap stone
 // openings: doors (front + back for houses, per the module), windows with sills and shutters; wear loosens and drops shutters
 const on=(axis,s)=>{const len=axis==='z'?L:D,half=(axis==='z'?D:L)/2+.03,place=(u,y,w,h,dep)=>axis==='z'?[u,y,s*half,w,h,dep]:[s*half,y,u,dep,h,w];
  const isF=axis===front[0]&&s===front[1],isB=axis===back[0]&&s===back[1],big=typ==='barn';
  let doorU=null;
  if((isF||(isB&&typ==='house'))&&sty!=='open'&&!b.collapsed){doorU=isF?(r()-.5)*len*.25:(r()-.5)*len*.5;
   const dw=big?10*FT:M.door[0],dh=big?10*FT:M.door[1],[x,y,z,w,h,d]=place(doorU,FL+dh/2,dw,dh,.1);P.dark.push(box(w,h,d,x,y,z));
   const [fx,fy,fz,fw,fh,fd]=place(doorU,FL+dh/2+.04,dw+.18,dh+.12,.06);P.wall.push(tint(box(fw,fh,fd,fx,fy,fz),big?wc.clone().multiplyScalar(.7):shut));
   if(!(b.porch&&isF&&typ==='house')){const hz=(axis==='z'?D:L)/2,rise0=FL-hmin,n=Math.max(1,Math.round(rise0/M.step)),rise=rise0/n,td=11/12*FT,tw=dw+.5,sb=(v,tp)=>{const hh=Math.max(.12,tp-hmin+.15);return axis==='z'?box(tw,hh,td,doorU,tp-hh/2,s*(hz+v)):box(td,hh,tw,s*(hz+v),tp-hh/2,doorU)};
    if(n<2)P.stone.push(sb(td/2,FL-.02));else for(let i=0;i<n-1;i++)P.stone.push(sb((i+.5)*td,FL-(i+1)*rise))}
   if(big&&isF&&axis==='x'&&D/2*(b.roof==='hip'?8/12:9/12)>1.8){const [lx,ly,lz,lw,lh,ld]=place(0,FL+wh+1.05,4*FT,4*FT,.1);P.dark.push(box(lw,lh,ld,lx,ly,lz))}   // hay-loft door
   if(big)for(const o of[-1,1]){const g=box(.12,Math.hypot(dw/2,dh)*.95,.05,0,0,0);g.rotateZ(o*Math.atan2(dw/2,dh));const [bx,by,bz]=place(doorU+o*dw/4,FL+dh/2,0,0,.13);if(axis==='x')g.rotateY(Math.PI/2);g.translate(bx,by,bz);P.wall.push(tint(g,wc.clone().multiplyScalar(.85)))}}
  if(b.collapsed||(sty==='open'&&isF))return;
  const small=typ!=='house',ww=small?2*FT:M.win[0],whh=small?2*FT:M.win[1],sill=big?7*FT:M.sill,n=small?(len>6?1:0):Math.max(1,Math.floor((len-4*FT)/(9*FT)));
  for(let s2=0;s2<(small?1:b.st);s2++)for(let k=0;k<n;k++){const u=-len/2+(k+.5)*len/n;if(doorU!==null&&s2===0&&Math.abs(u-doorU)<(big?2.2:1.1))continue;
   const y=FL+s2*M.storey+sill+whh/2,[x,yy,z,w,h,d]=place(u,y,ww,whh,.1);
   if(sty==='board'||(wr>.9&&r()<.5)){P.wall.push(tint(box(w+.12,h+.1,d+.04,x,yy,z),new THREE.Color(0x8a7458)));continue}
   P.glass.push(tint(box(w,h,d,x,yy,z),lit?glow:WHITE));{const fc=trim;for(const [du,dv,fw,fh] of[[0,whh/2+.035,ww+.14,.07],[0,-whh/2-.035,ww+.14,.07],[-(ww/2+.035),0,.07,whh],[ww/2+.035,0,.07,whh],[0,0,.035,whh],[0,0,ww,.035]]){const [qx,qy,qz,qw,qh,qd]=place(u+du,y+dv,fw,fh,.09);P.wall.push(tint(box(qw,qh,qd,qx,qy,qz),fc))}}   // frame + glazing bars
   const [sx,sy,sz,sw,sh,sd]=place(u,y-whh/2-.03,ww+.12,.06,.16);P.wall.push(tint(box(sw,sh,sd,sx,sy,sz),wc.clone().multiplyScalar(.85)));
   if(!small&&(sty==='white'||sty==='peel'||sty==='wood'||sty==='rot'))for(const o of[-1,1]){if(r()<wr*.35)continue;
    const g=new THREE.BoxGeometry(.38,whh,.06).toNonIndexed(),tilt=r()<wr*.4?(.25+r()*.4)*o:0;g.translate(0,-whh/2,0);g.rotateZ(tilt);g.translate(0,whh/2,0);
    const [hx,hy,hz]=place(u+o*(ww/2+.2),y,0,0,0);if(axis==='x')g.rotateY(Math.PI/2);g.translate(hx,hy,hz);P.wall.push(tint(g,shut))}}};
 on('z',1);on('z',-1);on('x',1);on('x',-1);
 // porch toward the street: deck to the ground, 4x4 posts every 8 ft (worn porches lose posts and sag), steps with 7-inch risers
 if(b.porch&&typ==='house'&&!b.collapsed){const [ax,s]=front,len=(ax==='z'?L:D)*.9,pd=6*FT,half=(ax==='z'?D:L)/2,map=(u,v,y,w,h,d)=>ax==='z'?[w,h,d,u,y,s*(half+v)]:[d,h,w,s*(half+v),y,u],deck=new THREE.Color(0x8a6e50).lerp(grime,wr*.4);
  const dh=FL-hmin+.2;P.wall.push(tint(sbox(...map(0,pd/2,FL-dh/2,len,dh,pd)),deck));
  const y0=FL+M.storey-.12,y1=y0-(pd+.25)*.25-wr*wr*.2,yp=y0+(y1-y0)*(pd-.08)/(pd+.25),c=(u,v,y)=>ax==='z'?[u,y,s*(half+v)]:[s*(half+v),y,u];
  P.wall.push(tint(box(...map(0,pd-.08,yp-.08,len,.16,.16)),wc));   // header beam under the porch roof
  const np=Math.max(2,Math.round(len/(8*FT))+1);for(let i=0;i<np;i++){if(wr>.6&&i>0&&i<np-1&&r()<wr*.5)continue;const ph=yp-.16-FL;P.wall.push(tint(box(...map(-len/2+.1+i*(len-.2)/(np-1),pd-.08,FL+ph/2,.11,ph,.11)),wc))}
  {const L2=len/2+.15,vo=pd+.25,th=.09,yr=(v)=>y0+(y1-y0)*v/vo,tim=wc.clone().lerp(new THREE.Color(0x5a4634),.6);
   P.roof.push(tint(quad(c(-L2,0,y0),c(L2,0,y0),c(L2,vo,y1),c(-L2,vo,y1),len/1.6,pd/1.3),rc));                                  // shingled top
   P.wall.push(tint(quad(c(-L2,vo,y1-th),c(L2,vo,y1-th),c(L2,0,y0-th),c(-L2,0,y0-th),1,1),tim));                                  // boarded underside
   for(const [u0,u1] of[[-L2,L2]])P.wall.push(tint(quad(c(u0,vo,y1-th),c(u1,vo,y1-th),c(u1,vo,y1),c(u0,vo,y1),1,1),tim));        // front edge board
   for(const su of[-1,1])P.wall.push(tint(poly([c(su*L2,0,y0-th),c(su*L2,vo,y1-th),c(su*L2,vo,y1),c(su*L2,0,y0-th),c(su*L2,vo,y1),c(su*L2,0,y0)],[[0,0],[1,0],[1,1],[0,0],[1,1],[0,1]]),tim));   // side edges
   P.wall.push(tint(beam(c(-len/2,.03,y0-th-.12),c(len/2,.03,y0-th-.12),.06,.2),tim));                                            // ledger board on the wall
   const nr=Math.max(2,Math.round(len/(2*FT)));for(let i=0;i<=nr;i++){const u=-len/2+i*len/nr;P.wall.push(tint(beam(c(u,.06,yr(.06)-th-.07),c(u,vo-.12,yr(vo-.12)-th-.07),.05,.14),tim))}}   // rafters, 2 ft centres
  if(wr<.8){const ns=Math.max(1,Math.ceil((FL-hmin)/M.step));for(let i=0;i<ns;i++){const tp=FL-(i+1)*M.step,hh=Math.max(.1,tp-hmin+.2),sb=map(0,pd+(i+.5)*11/12*FT,0,4*FT,0,11/12*FT);P.wall.push(tint(sbox(sb[0],hh,sb[2],sb[3],tp-hh/2,sb[5]),deck))}}}
 for(const k in P)for(const g of P[k]){if(!g.attributes.color)tint(g,WHITE);if(!long)g.rotateY(Math.PI/2);g.translate(cx-W/2,0,cz-H/2);G[k==='glass'?(lit?'glassL':'glassD'):k].push(g)}}

block(record);
return {groups:G,chimneys:CHIM,floorY:Math.max(...record.heightSamples.map(s=>s.y))+(record.type==='barn'?.15:M.plinth),center:[record.c[0]-W/2,record.c[1]-H/2],wallHeight:record.type==='barn'?12*FT:M.storey*record.st};
}
