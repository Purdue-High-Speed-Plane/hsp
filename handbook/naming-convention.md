# Naming convention

## Teamcenter (team decision 2026-11-30)
- Teamcenter assigns the numeric **Item ID** (e.g. 015112). Do not try to change it.
- **Item Name**: `P3_<TEAM>_<Part>` using underscores. Teams: `WNG` Wings, `FUS` Fuselage, `AVI` Avionics,
  `GOR` Launch and Recovery, `PRP` Propulsion.
- Tail parts belong to Wings: `P3_WNG_HT_Spar`, `P3_WNG_VT_Rudder`.
- Suffixes: `_Asm` assembly, `_SubAsm` sub-assembly, `_Master` master with expressions and WAVE links,
  `_TLA` top-level assembly of a sub-team.
- Every new part: confirm the title bar reads **High Speed Plane / Designer** before creating it
  (owning group is set at creation).
- Keep `teamcenter/id-map.csv` up to date; CI checks the prefixes.

## GitHub
- Branches: `team/short-description`, lowercase, hyphens (`wings/aileron-linkage`).
- Issue titles start with the type: `[Task]`, `[Interface]`, `[Review]`, `[Test]`.
- Files: lowercase with hyphens (`wing-fuselage.md`). MATLAB: `hsp_` prefix for shared functions.
- Tags: `plane-3-pdr`, `plane-3-cdr`, `nx-tools-v8.2`.

## Drive
Mirror Teamcenter: `Plane 3 / <Team> / Docs, Test Data, Reviews`. Use the same `P3_<TEAM>_` prefix for
drawings and test files tied to a part.
