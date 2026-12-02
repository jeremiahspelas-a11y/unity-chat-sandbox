import * as THREE from 'three';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {buildOriginalGeometry} from './original-generator.mjs';
import {orientRoofGeometry,isRoofUnderside} from './roof-orientation.mjs';
const source=JSON.parse(readFileSync(new URL('source-record.json',import.meta.url),'utf8'));
let totals={topTriangles:0,topCorrections:0,undersideTriangles:0,undersideCorrections:0};
for(const b of source.blocks){
 const model=buildOriginalGeometry(THREE,b);
 for(const [kind,list] of [['top',model.groups.roof],['underside',model.groups.wall.filter(g=>isRoofUnderside(g,model))]]){
  for(const g of list){
   const sign=kind==='top'?1:-1, before=g.attributes.position.array.slice(),r=orientRoofGeometry(g,sign),p=r.geometry.attributes.position,n=r.geometry.attributes.normal;
   assert.equal(p.count,g.attributes.position.count);
   assert.deepEqual(g.attributes.position.array,before,'source must not mutate');
   const sorted=a=>{const v=[];for(let i=0;i<a.count;i++)v.push([a.getX(i),a.getY(i),a.getZ(i)].join(','));return v.sort();};
   assert.deepEqual(sorted(p),sorted(g.attributes.position),'vertex positions preserved');
   for(let i=0;i<n.count;i++)assert.ok(n.getY(i)*sign>=-1e-6,'wrong normal direction '+b.type+' '+kind);
   totals[kind+'Triangles']+=r.triangles;totals[kind+'Corrections']+=r.corrected;
  }
 }
}
assert.ok(totals.topTriangles>0&&totals.undersideTriangles>0);
assert.ok(totals.topCorrections>0,'known source roof winding defect not reproduced');
console.log(JSON.stringify(totals,null,2));
console.log('ROOF_ORIENTATION_PREFLIGHT_OK');
