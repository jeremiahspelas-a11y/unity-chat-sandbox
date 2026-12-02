// Source roof skins are planar, non-indexed triangle strips. Preserve all positions,
// vertex colors and UVs, but repair winding before the Unity index-convention conversion.
export function orientRoofGeometry(g,desiredY){
 if(g.index)throw Error('Unexpected indexed roof skin');
 const out=g.clone(),p=out.attributes.position;
 let corrected=0,triangles=0;
 for(let i=0;i<p.count;i+=3){
  const ax=p.getX(i+1)-p.getX(i),az=p.getZ(i+1)-p.getZ(i),bx=p.getX(i+2)-p.getX(i),bz=p.getZ(i+2)-p.getZ(i);
  const ny=az*bx-ax*bz;
  if(Math.abs(ny)<1e-8)continue;
  triangles++;
  if(ny*desiredY<0){
   for(const a of Object.values(out.attributes))for(let k=0;k<a.itemSize;k++){
    const j=(i+1)*a.itemSize+k,l=(i+2)*a.itemSize+k,tmp=a.array[j];a.array[j]=a.array[l];a.array[l]=tmp;
   }
   corrected++;
  }
 }
 out.computeVertexNormals();
 return {geometry:out,corrected,triangles};
}
// Source underside surfaces are explicit 3/6-vertex panels. Do not reclassify
// volumetric trim, fascia, wall patches or vertical gable infill.
export function isRoofUnderside(g,model){
 const p=g.attributes.position,n=g.attributes.normal;if(!p||!n||g.index||![3,6].includes(p.count))return false;
 g.computeBoundingBox();if(g.boundingBox.min.y<model.floorY+1.8)return false;
 for(let i=0;i<n.count;i++)if(Math.abs(n.getY(i))<.15)return false;
 return true;
}
