# Unity Chat Sandbox

Independent Unity 6 WebGL physics test. Launch a ball into a stack of six blocks and reset it. No other project source or assets are included.

## Setup
1. Configure Unity Personal licensing according to https://game.ci/docs/github/activation/ using repository Actions secrets (UNITY_LICENSE, UNITY_EMAIL, UNITY_PASSWORD). Never commit credentials.
2. Settings > Pages > Source > GitHub Actions.
3. Actions > Unity Web sandbox > Run workflow. The build checks WebAssembly output before publishing.

The project uses standard public GitHub runners, a pinned Unity 6 editor version, and no Work or Codex calls. Unity execution and Android playability are not verified until a successful build and device test. This is a batch build pipeline, not a persistent interactive editor.
