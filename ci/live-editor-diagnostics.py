"""Public CI diagnostic summary. Never copy raw log lines or credentials."""
import json, pathlib, re, sys
out=pathlib.Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
categories={
 'compiler_error':r'error CS\d+|compilation failed|scripts have compiler errors',
 'safe_mode':r'STATUS_SAFE_MODE|safe mode',
 'license_error':r'no valid unity editor license|license activation failed|licensing error|license is not valid',
 'package_error':r'failed to resolve packages|package resolution failed|error resolving packages|unable to add package',
 'project_lock':r'another unity instance|project is already open|already being used',
 'graphics_error':r'failed to initialize graphics|failed to create graphics device|no display|cannot open display',
 'pipeline_start':r'pipeline.{0,80}(started|listening|connected|server ready)',
 'discovery_error':r'no connected editor|no editor found|no running editor|not connected|cannot connect|connection refused|unreachable',
 'timeout':r'timed out|timeout|deadline exceeded',
 'compiling':r'compiling scripts|script compilation',
 'importing':r'importing assets|asset import|refreshing native plugins',
 'auth_required':r'not authenticated|sign in required|login required|signed out',
 'unknown_argument':r'unknown option|unknown argument|unrecognized option',
}
data={}
for p in sys.argv[2:]:
 f=pathlib.Path(p)
 if not f.is_file():continue
 t=f.read_text(errors='replace')
 data[f.name]={'bytes':f.stat().st_size,'matches':{k:len(re.findall(v,t,re.I)) for k,v in categories.items()},'compiler_codes':sorted(set(re.findall(r'\berror (CS\d{4})\b',t)))}
(out/'diagnostics.json').write_text(json.dumps(data,indent=2))
