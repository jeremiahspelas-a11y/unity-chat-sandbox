#!/usr/bin/env bash
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
pin=47e4261e2476dd0302679ad823042b1bc550879e
source=https://github.com/Unity-Technologies/skills.git
target="$PWD/.unity-skills-upstream"
if [ ! -d "$target/.git" ]; then git init -q "$target"; git -C "$target" remote add origin "$source"; fi
test "$(git -C "$target" remote get-url origin)" = "$source"
if [ "$(git -C "$target" rev-parse HEAD 2>/dev/null || true)" != "$pin" ]; then
  git -C "$target" fetch --depth 1 origin "$pin"
  git -C "$target" checkout --detach "$pin"
fi
test "$(git -C "$target" rev-parse HEAD)" = "$pin"
# Standard project-local discovery locations. Never overwrite an existing unrelated skill.
for client in .agents .claude; do
  mkdir -p "$client/skills"
  for skill in "$target"/skills/*; do
    [ -f "$skill/SKILL.md" ] || continue
    name=$(basename "$skill")
    dest="$client/skills/$name"
    if [ -e "$dest" ] || [ -L "$dest" ]; then
      [ "$(realpath "$dest")" = "$skill" ] || { printf 'Preserving existing %s\n' "$dest"; continue; }
    else ln -s "../../.unity-skills-upstream/skills/$name" "$dest"; fi
  done
done
printf 'Unity official skills revision: %s\n' "$pin"
find "$target/skills" -name SKILL.md | wc -l
test -f .agents/skills/unity-pipeline/SKILL.md
test -f .claude/skills/unity-cli/SKILL.md
