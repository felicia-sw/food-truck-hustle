# Contributing

How the team works in this repo. Short version: **never commit to `main` directly; open a pull request.**

## 1. Branches

`main` is protected and always opens and plays in Unity. Every change goes on its own branch:

| Prefix | For | Example |
| :--- | :--- | :--- |
| `feature/` | new gameplay, animation, assets | `feature/customer-queue` |
| `fix/` | bug fixes | `fix/fridge-door-pivot` |
| `docs/` | READMEs and guides | `docs/animation-api` |
| `test/` | test scenes and tools | `test/animation-test-scene` |
| `chore/` | packages, settings, cleanup | `chore/update-urp` |

```bash
git switch main
git pull
git switch -c feature/short-description
```

Keep a branch to one topic. Small branches are easier to review and merge.

## 2. Commits

Use [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): what changed`, written as a command.

```
feat(animation): add Wave clip to CustomerAnimator
fix(fryer): stop basket clipping through the oil
docs: explain Split Animation Clips
```

Types: `feat`, `fix`, `docs`, `test`, `chore`, `refactor`. Add a body when the *why* is not obvious.

## 3. Pull requests

1. Push your branch: `git push -u origin feature/short-description`.
2. Open a PR into `main` and fill in the template.
3. Check it in Unity first: no Console errors, the scene opens, Play mode works.
4. Ask a teammate to look at it. Merge with **"Create a merge commit"** so the branch stays visible in history.
5. Delete the branch after merging.

## 4. Unity rules (avoid merge pain)

- **Always commit the `.meta` file** with its asset. A missing `.meta` breaks every reference to that asset.
- **One person per scene at a time.** Scene files merge badly. Say in the group chat before you edit a shared scene, or work in your own scene.
- Open the project with **Unity 6000.6.x** (Unity 6.6). Do not upgrade the editor in a PR without agreeing first.
- Do not commit `Library/`, `Temp/`, `Logs/`, `UserSettings/` or IDE files; `.gitignore` already excludes them.
- Re-exported FBX: keep the same file name so Unity keeps its GUID, then run **Food Truck Hustle → Split Animation Clips**.

## 5. Asset sources

Blender sources, textures and renders stay in the team Google Drive (`Asset/Modeling`, `Texturing`, `Lighting`,
`Animation`). This repo holds the Unity project and the exported FBX files.
