# Twaine historical visual audit

circa 1450–1520 design analogue, subject to source/module and owner approval. Bayleaf is a prosperous yeoman hall-house with furnishings interpreted circa 1540, not a direct template for a smaller farmhouse.

Orlane is fictional: no claim that it maps to one actual European date or region. N1 facts and existing source design take priority, with each deviation documented. The status below is a source-code audit, not visual approval or historical certification. Roof structure, kitchen smoke path, household services are priority defects.

| Area | Status | Evidence / unresolved |
|---|---|---|
| North elevation | partial | Original silhouette, entrance and aperture geometry present; structural and period finish review needed. |
| East elevation | unverified | Solid-wall appearance; no verified continuous load path. |
| South elevation | partial | Rear opening modeled; runoff and chimney alignment unverified. |
| West elevation | partial | Source geometry retained; glazing type and local materials need review. |
| Roof and attic | defect | Roof skin and porch rafters exist; main roof structural system not established. |
| Common room | partial | Five furnishing records; domestic objects and structural overhead details incomplete. |
| Parents chamber | partial | Bed and chest present; textiles and period joinery require reference review. |
| Children chamber | partial | Bunk and single bed modeled; modern-looking bunk form needs comparison to period shared/truckle beds. |
| Hall | partial | Door leaves and real apertures present; period hardware and passage lighting unverified. |
| Kitchen | defect | Hearth and barrel present; no demonstrated connected smoke path, cooking vessels or fuel supply. |
| Barn and farmyard | partial | Reconstructed stalls and hay; actual agricultural workflow and storage unverified. |
| Site services | defect | Vegetable rows planned; water source, sanitation and waste arrangements missing or unverified. |
| Night interior | unverified | Night lighting and imported lantern candidate not yet compiled; asset historical suitability not established. |
| Daily life | unverified | 15 furnishing records do not establish all household functions. |

## Acceptance

Inspect actual rendered frames at human eye height and from exterior sides, roof underside and barn. For every category record image, source reference, observed discrepancy, severity, correction and subsequent image. A shot is evidence of inspection coverage, not an automatic historical pass. Do not label a model historically approved until each material discrepancy is reviewed. Preserve the original module facts. 

## Reference sources

- [Open hearth, smoke bay, hood and late medieval chimney development](https://historicengland.org.uk/advice/your-home/improvement/open-fires-chimneys-and-flues/)
- [Timber roof and bracing, shutters, furnishings, privy, storage and farmstead organization](https://www.wealddown.co.uk/buildings/bayleaf-farmstead-chiddingstone/)
- [Archaeological reconstruction of smaller rural dwelling; contrast with prosperous farmstead](https://www.wealddown.co.uk/buildings/medieval-building-hangleton/)
- [Museum replica furniture and bedding](https://www.wealddown.co.uk/discover/domestic-life/furniture-furnishings/)

## Evidence-driven correction — revision 016 candidate

Historic England's [wall guidance](https://historicengland.org.uk/advice/your-home/maintain-repair/walls/) documents lime-rendered timber framing as well as exposed frames. [Traditional building construction](https://historicengland.org.uk/advice/technical-advice/retrofit-and-energy-efficiency-in-historic-buildings/traditional-buildings-and-energy-efficiency/properties-of-traditional-building-construction) describes protective lime finishes. Neither establishes a particular framing pattern for fictional Orlane. Therefore keep the existing white exterior and leave the concealed construction unresolved. Separate imported semantic white wall patches from trim and apply a native Unity limewash shader instead of wood grain. Give firebox back, cheeks, slab and lintel stone shading and firebox floor soot shading; source dimensions unchanged.

[North Cray](https://www.wealddown.co.uk/buildings/medieval-house-north-cray/) illustrates historically changing smoke systems rather than a universal chimney design. Export now records measured chimney candidate positions and hearth center, but marks flue verification false. Do not invent a roof truss, wall frame, or smoke flue from a generic image. The imported glTF lantern has no established period provenance. [Cowfold barn](https://www.wealddown.co.uk/buildings/barn-from-cowfold/) provides a documented crown-post and weatherboard analogue, dated c.1536; it is not direct proof for Twaine.

Three.js is used offline to read the existing generator and preserve geometry; the output uses Unity Mesh assets, materials, colliders, NavMesh, cameras, and Unity WebGL. No Three.js renderer is included in the Unity build. The latest deployed verified model is revision 010; this candidate is source-only until Unity tests and visual inspection succeed. Ten pure material classification checks run in preflight; new Unity test checks actual generated renderer materials. No historical approval claimed.
