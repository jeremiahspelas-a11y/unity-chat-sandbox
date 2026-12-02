# Native Unity Editor authoring lane

This isolated branch intentionally uses the real pinned Unity Editor and ProBuilder for native asset creation. Blender is not required. No production deployment is performed.

The initial acceptance fixture is a 3 m wide timber-and-plaster wall with a 1 m clear doorway. It is synthetic, not a historically certified final Orlane asset. The Editor creates native Mesh and Material assets and a Prefab, and a real EditMode test checks persistence, mesh attributes, collision from both sides, and clear doorway.

In an open Unity Editor use **Orlane > Native Asset Lab > Build Timber Door Wall**. In CI the same method runs during EditMode tests. Artifact includes native Unity files and XML/log evidence. No result is verified until the workflow passes. Existing farm and production branches are unchanged.

Official Unity CLI/Pipeline is a separate live-editor control capability: https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package . It requires an accessible editor host and Unity authentication; this branch's existing licensed batch runner does not establish live CLI connection. Do not expose an editor port or token publicly. A successful batch editor test proves native authoring, not live control or visual quality.
