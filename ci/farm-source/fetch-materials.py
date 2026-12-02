"""Acquire CC0 PBR files, validate archive contents, record checksums. No Asset Store credentials."""
import json, pathlib, urllib.request, zipfile, hashlib, sys, shutil
root=pathlib.Path(__file__).resolve().parents[2]
spec=json.loads((root/'ci/farm-source/material-library.json').read_text())
out=pathlib.Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
cache=pathlib.Path(sys.argv[2]);cache.mkdir(parents=True,exist_ok=True)
records=[]
for mat in spec['materials']:
    aid=mat['id']; filename=aid+'_'+spec['resolution']+'.zip'
    archive=cache/filename
    url='https://ambientcg.com/get?file='+filename
    if not archive.exists():
        req=urllib.request.Request(url,headers={'User-Agent':'Orlane material import/1.0'})
        with urllib.request.urlopen(req,timeout=60) as r, archive.with_suffix('.tmp').open('wb') as f:
            shutil.copyfileobj(r,f)
        archive.with_suffix('.tmp').replace(archive)
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None, 'Corrupt archive '+aid
        maps={}
        for role in ('Color','Roughness','NormalGL'):
            names=[n for n in z.namelist() if pathlib.PurePosixPath(n).name.lower().endswith('_'+role.lower()+'.jpg')]
            if len(names)!=1: raise ValueError(f'{aid}: {role} matches {names}')
            data=z.read(names[0])
            assert data[:2]==b'\xff\xd8' and len(data)>1000, 'Invalid JPEG'
            target=out/(aid+'_'+role+'.jpg');target.write_bytes(data)
            maps[role]={'file':target.name,'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest()}
    records.append({'id':aid,'license':spec['license'],'source':'https://ambientcg.com/view?id='+aid,'archive_sha256':hashlib.sha256(archive.read_bytes()).hexdigest(),'roles':mat['roles'],'maps':maps})
report={'provider':spec['provider'],'materials':records,'map_count':sum(len(r['maps']) for r in records)}
(out/'material-provenance.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report,indent=2))
