# Reusable Unity CI template

Any repository can run real Unity (licence → EditMode/PlayMode tests → build) on GitHub-hosted runners by
calling this repository's reusable workflow. Requirements in the calling repository: Actions secrets
`UNITY_EMAIL` and `UNITY_PASSWORD` (a Unity ID with a Personal licence; no `UNITY_LICENSE` file needed).

```yaml
# .github/workflows/unity.yml in your project
name: Unity
on: { push: { branches: [main] }, workflow_dispatch: {} }
jobs:
  unity:
    uses: jeremiahspelas-a11y/unity-chat-sandbox/.github/workflows/unity-reusable.yml@main   # pin to a commit SHA for stability
    with:
      unity-version: 6000.3.29f1
      image-tag: ubuntu-6000.3.29f1-webgl-4.0.0     # or ...-android-4.0.0 for Android builds
      build-method: MyGame.Editor.BuildScripts.WebGL # static method; reads -customBuildPath
      pre-method: ''                                  # optional scene/asset generation before tests
    secrets: inherit
```

How it works: `template/unity-batch.sh` runs inside GameCI's `unityci/editor` image, uses the Editor's own Unity
Licensing Client (`--activate-ulf`, Personal) with your secrets, returns the licence when the job ends, and writes
`artifacts/` (NUnit XML, logs, build, `status.txt`). Output `status` is `success` or `failure`.

Costs and privacy: public repositories run on free standard runners. Private repositories can call this public
workflow, but their minutes count against the account's allowance, and their code stays in their own runner/logs.
Never call it from a public repo with private assets. Asset Store packages are not redistributable: keep them out of
public repositories (download them in a private repo only).
