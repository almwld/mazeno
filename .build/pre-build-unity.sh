#!/usr/bin/env bash
set -euo pipefail

# Unity Build Automation runs this after cloning/restoring cache and before Unity starts.
# Patch the pinned OpenKit3D submodule before Unity's first C# compilation.
source_file="ThirdParty/SourceRepositories/GrokCodeReliant__OpenKit3D/Assets/HeroRig/Scripts/Runtime/HeroWeaponController.cs"

if [[ ! -f "$source_file" ]]; then
  echo "::error::OpenKit3D HeroWeaponController source is missing: $source_file"
  exit 1
fi

python3 - "$source_file" <<'PY'
from pathlib import Path
import sys

path = Path(sys.argv[1])
text = path.read_text(encoding="utf-8-sig")
old_set = "readonly HashSet<int> _hitOnce = new HashSet<int>();"
new_set = "readonly HashSet<EntityId> _hitOnce = new HashSet<EntityId>();"
old_id = "col.transform.root.GetInstanceID()"
new_id = "col.transform.root.GetEntityId()"

if old_set in text:
    text = text.replace(old_set, new_set)
if old_id in text:
    text = text.replace(old_id, new_id)

if old_id in text or "GetInstanceID()" in text:
    raise SystemExit("Unsupported GetInstanceID() remains in HeroWeaponController.cs")
if new_id not in text or new_set not in text:
    raise SystemExit("HeroRig EntityId migration did not match the expected source")
path.write_text(text, encoding="utf-8")
print("Patched HeroRig weapon hit tracking to Unity EntityId before Unity compilation.")
PY
