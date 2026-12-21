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

replacements = {
    "readonly HashSet<int> _hitOnce = new HashSet<int>();":
        "readonly HashSet<UnityEngine.EntityId> _hitOnce = new HashSet<UnityEngine.EntityId>();",
    "int id = col.transform.root.GetInstanceID();":
        "UnityEngine.EntityId id = col.transform.root.GetEntityId();",
    "int id = col.transform.root.GetEntityId();":
        "UnityEngine.EntityId id = col.transform.root.GetEntityId();",
}

for old, new in replacements.items():
    text = text.replace(old, new)

if "GetInstanceID()" in text:
    raise SystemExit("Unsupported GetInstanceID() remains in HeroWeaponController.cs")
if "readonly HashSet<UnityEngine.EntityId> _hitOnce = new HashSet<UnityEngine.EntityId>();" not in text:
    raise SystemExit("HeroRig hit tracking HashSet was not migrated to EntityId")
if "int id = col.transform.root.GetEntityId();" in text:
    raise SystemExit("EntityId is still being implicitly converted to int")
if "UnityEngine.EntityId id = col.transform.root.GetEntityId();" not in text:
    raise SystemExit("HeroRig EntityId local variable migration did not match the expected source")

path.write_text(text, encoding="utf-8")
print("Patched HeroRig hit tracking: HashSet<EntityId> and EntityId local variable.")
PY
