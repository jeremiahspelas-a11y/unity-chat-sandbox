// Only distinguish surfaces with evidence from the original source/semantic mesh.
export function sourceSurface(kind,geometry,whiteHouse,wallPatches){
 return kind==='wall'&&whiteHouse&&wallPatches.has(geometry)?'limewash':kind;
}
export function interiorSurface(name,materialKind){
 const n=name.toLowerCase();
 if(/hearth slab|firebox back|hearth cheek|^lintel$/.test(n))return 'stone';
 if(n==='firebox floor')return 'soot';
 return materialKind;
}
