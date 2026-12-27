# HSP: Purdue High Speed Plane

Student team building a carbon-fiber electric prop RC plane (Plane 3) targeting 100 m/s.

| Where | What |
|---|---|
| **Teamcenter** (NX) | All CAD, assemblies, BOM, WAVE links. Never store .prt files anywhere else. |
| **GitHub** (this repo) | Code, tools, handbook, tasks, decisions. |
| **Google Drive** | Documents, slides, photos, test data, sponsor material. |

## Start here
- New member: `handbook/onboarding.md`
- Naming: `handbook/naming-convention.md`
- Something broke: `handbook/troubleshooting.md`
- Dimensions: `handbook/dimensions.md`
- Why we chose X: `handbook/decisions/`
- Interfaces between sub-teams: `handbook/interfaces/`
- Task board: the org's **HSP Board** project

## Layout
```
handbook/   onboarding, naming, troubleshooting, dimensions, decisions, interfaces, reviews, roles
  teamcenter/  id-map.csv and monthly BOM snapshots
  procurement/ parts.csv
matlab/lib/    shared MATLAB functions (atmosphere, units)
matlab/tests/  tests for the shared library
tools/         NX ribbon tools and journals (move from Drive here)
scripts/       repo checks (run by CI)
```

## How to contribute
1. Find or create an issue (use a template).
2. Make a branch: `team/short-description` (e.g. `wings/aileron-linkage`). Web editor is fine.
3. Open a pull request using the template. One review from a code owner, then squash-merge.
4. Do not commit CAD, secrets, sponsor-confidential or export-controlled material.
