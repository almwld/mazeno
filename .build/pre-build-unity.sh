#!/usr/bin/env bash
set -euo pipefail

source_file="ThirdParty/SourceRepositories/GrokCodeReliant__OpenKit3D/Assets/HeroRig/Scripts/Runtime/HeroWeaponController.cs"
imported_file="Assets/LuminaryMaze/Art/Imported/HeroRig/Scripts/Runtime/HeroWeaponController.cs"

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
    }
    for old, new in replacements.items():
        text = text.replace(old, new)

    # Normalize the hit identity declaration even when an earlier patch has
    # already changed GetInstanceID() to GetEntityId(), or whitespace differs.
    import re
    text, declaration_count = re.subn(
        r"(?m)^([ \\t]*)(?:int|EntityId|UnityEngine\\.EntityId|var)\\s+id\\s*=\\s*col\\.transform\\.root\\.Get(?:InstanceID|EntityId)\\(\\)\\s*;",
        lambda match: match.group(1) + required[1],
        text,
    )
    if declaration_count == 0:
        raise SystemExit(f"No supported hit identity declaration found in {path}")

    if "GetInstanceID()" in text:
        raise SystemExit(f"Unsupported GetInstanceID() remains in {path}")
    if "readonly HashSet<int> _hitOnce" in text or "readonly HashSet<EntityId> _hitOnce" in text:
        raise SystemExit(f"Hit tracking collection is not fully migrated in {path}")
    if "int id = col.transform.root.GetEntityId();" in text or "EntityId id = col.transform.root.GetEntityId();" in text:
        raise SystemExit(f"EntityId is still stored in an incompatible local in {path}")
    for expected in required:
        if expected not in text:
            raise SystemExit(f"Required EntityId migration did not match {path}: {expected}")

    path.write_text(text, encoding="utf-8")
    print(f"Patched HeroRig EntityId migration: {path}")

paths = [Path(value) for value in sys.argv[1:]]
available = [path for path in paths if path.is_file()]
if not available:
    raise SystemExit("OpenKit3D HeroWeaponController was not found in either the submodule or imported Assets cache.")
for path in available:
    patch(path)
PY
