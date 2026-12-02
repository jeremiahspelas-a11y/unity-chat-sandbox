# Reusable Orlane site recipe pipeline

This is a candidate based on revision 013, not the deployed farm. Production remains untouched. Its small separate preflight workflow is independent of the single Unity license/build queue.

1. Preserve source geometry and plan provenance.
2. Declare the site recipe: paths, fences, optional garden, imported props anchored to named furniture, room approach points and release budgets.
3. Compile and validate the recipe in Node before launching Unity. It rejects missing anchors, duplicate IDs, invalid paths or out-of-room destinations. Recompute prop location from plan dimensions rather than hand-positioning it again after any furniture change.
4. Export original Three.js geometry + compiled recipe into native Unity scene. Terrain, spline roads, ProBuilder fences, crop LODs, glTFast lanterns and NavMesh all consume one data contract. Garden and fence counts are no longer hardcoded in the builder.
5. Run EditMode/PlayMode and browser acceptance. New release gate rejects source triangle count >12,000, complete artifact >22 MB, room reachability below 100%, or failed browser check. Thresholds are initial farm budgets, not proven Android budgets; revise with measured performance.
6. Publish only passed production builds. Preserve reports and screenshots. The new release gate deliberately does not allow a 0/5 reachable candidate to deploy even if compilation passes.

Scope: source-specific house/barn mesh adapters, specific test counts, camera and terrain extents remain farm-specific. This does NOT yet implement another building or full Orlane loader. The generic recipe contract is used by the current candidate, with tests that optional farm systems can be absent and source dimensions and furniture edits automatically propagate. No source map or copyrighted adventure text copied beyond the previously authorized geometry records.

## Historical inspection layer

See [TWAINE-HISTORICAL-AUDIT.md](TWAINE-HISTORICAL-AUDIT.md). The farm candidate adds a 29-angle actual camera sweep through the exterior, five rooms (four directions), roof underside, barn and yard. The browser gate checks each view state and captures images, not historical authenticity. The historical profile is provisional; the first source inspection records defects rather than assuming visual correctness.
