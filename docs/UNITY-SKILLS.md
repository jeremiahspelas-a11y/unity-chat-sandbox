# Official Unity skills integration
Upstream: https://github.com/Unity-Technologies/skills/tree/47e4261e2476dd0302679ad823042b1bc550879e
License: Unity Companion License; preserve upstream license and skill contents.
Install on every new shell-based agent checkout with `bash tools/install-unity-skills.sh`. This creates project-local skill discovery links for Codex-compatible agents and Claude Code without overwriting unrelated existing skills. For agents without shell access (including ordinary ChatGPT with GitHub connector), read the exact pinned upstream SKILL.md and its referenced documents via the GitHub connector before implementing relevant work; the connector does not automatically load these skills.

Use unity-cli + unity-pipeline for Editor work, package management before changing manifest, light-scene for lighting, optimize-web for browser builds, and project-auditor-fixes for profiling. Use Unity-native prefab/asset commands or versioned AgentScripts builders, not improvised external renderers.

Applied correction: the previous CLI test failed its readiness check. Official CLI integration-advanced.md documents that persistent batch-mode Editors may not appear in status. Probe the project-targeted actual Editor command, retain diagnostic error categories, and use script run with a versioned builder and dry-run. The persistent runner is isolated from the current farm publishing workflow. Installation and command execution are separate acceptance gates.
