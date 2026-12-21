#!/usr/bin/env bash
set -euo pipefail

# Runs after checkout/cache restore and before Unity's first C# compilation.
# Patch both the pinned submodule and any previously imported cached copy.
source_file="ThirdParty/SourceRepositories/GrokCodeReliant__OpenKit3D/Assets/HeroRig/Scripts/Runtime/HeroWeaponController.cs"
imported_file="Assets/LuminaryMaze/Art/Imported/HeroRig/Scripts/Runtime/HeroWeaponController.cs"

if [[ ! -f "$source_file" ]]; then
  echo "::error::OpenKit3D HeroWeaponController source is missing: $source_file"
  exit 1
fi

python3 - "$source_file" "$imported_file" <<'PY'
from pathlib import Path
import sys

required = (
    "readonly HashSet<UnityEngine.EntityId> _hitOnce = new HashSet<UnityEngine.EntityId>();",
    "UnityEngine.EntityId id = col.transform.root.GetEntityId();",
)

def patch(path: Path) -> None:
    text = path.read_text(encoding="utf-8-sig")
    replacements = {
        "readonly HashSet<int> _hitOnce = new HashSet<int>();": required[0],
        "readonly HashSet<EntityId> _hitOnce = new HashSet<EntityId>();": required[0],
        "int id = col.transform.root.GetInstanceID();": required[1],
        "int id = col.transform.root.GetEntityId();": required[1],
        "EntityId id = col.transform.root.GetEntityId();": required[1],
        "UnityEngine.EntityId id = col.transform.root.GetEntityId();": required[1],
    }
    for old, new in replacements.items():
        text = text.replace(old, new)

    if "GetInstanceID()" in text:
        raise SystemExit(f"Unsupported GetInstanceID() remains in {path}")
    if "readonly HashSet<int> _hitOnce" in text or "readonly HashSet<EntityId> _hitOnce" in text:
        raise SystemExit(f"Hit tracking collection is not fully migrated in {path}")
    if "int id = col.transform.root.GetEntityId();" in text or "EntityId id = col.transform.root.GetEntityId();" in text:
        raise SystemExit(f"EntityId is still stored in a non-qualified or int local in {path}")
    for expected in required:
        if expected not in text:
            raise SystemExit(f"Required EntityId migration did not match {path}: {expected}")

    path.write_text(text, encoding="utf-8")
    print(f"Patched HeroRig EntityId migration: {path}")

source = Path(sys.argv[1])
patch(source)

imported = Path(sys.argv[2])
if imported.is_file():
    patch(imported)
else:
    print(f"No cached imported HeroRig copy; Unity will import the patched submodule: {imported}")
PY
