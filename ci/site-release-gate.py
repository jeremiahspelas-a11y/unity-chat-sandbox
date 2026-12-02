"""Fail before publishing any candidate that regresses its validated site contract."""
import json, pathlib, sys
root=pathlib.Path(sys.argv[1])
metrics=json.loads((root/'farm-metrics.json').read_text())
browser=json.loads((root/'browser/browser-metrics.json').read_text())
size=sum(p.stat().st_size for p in (root/'webgl').rglob('*') if p.is_file())
checks={
 'source_triangle_budget': metrics['triangles']<=metrics['triangleBudget'],
 'build_byte_budget': size<=metrics['buildByteBudget'],
 'room_reachability': metrics['rooms']>0 and metrics['reachableRooms']/metrics['rooms']>=metrics['minimumReachableRoomFraction'],
 'browser_acceptance': not metrics['requireBrowser'] or browser['passed'] is True,
}
out={'site_id':metrics['siteId'],'passed':all(checks.values()),'checks':checks,'webgl_bytes':size,'reachable_rooms':metrics['reachableRooms'],'rooms':metrics['rooms']}
(root/'site-release-gate.json').write_text(json.dumps(out,indent=2))
print(json.dumps(out,indent=2))
sys.exit(0 if out['passed'] else 1)
