# Dungeon Scavenger

![Unity CI - Dungeon Scavenger](https://github.com/dangquoctien/GameDungeon-Scavenger/actions/workflows/main.yml/badge.svg)

A short idle/AFK mobile RPG where players take on the role of a "Scavenger" janitor at **Dungeon Corp**, sneaking behind AI Hero KOLs to collect resources, clean up battlefields, and avoid making noise that attracts monsters.

---

## 🛠 Tech Stack & Tools
- **Game Engine:** Unity
- **Language:** C#
- **UI Framework:** UI Toolkit
- **Version Control:** Git / GitHub
- **CI/CD:** GitHub Actions

## ⚙️ CI/CD Workflow (GitHub Actions)
This repository uses **GitHub Actions** (`.github/workflows/main.yml`) to automatically run sanity checks on every `push` and `pull_request` to the `main` branch (or manually via `workflow_dispatch`):
1. **Checkout repository:** Fetches the latest source code.
2. **Verify Unity project structure:** Ensures core directories (`Assets/`, `Packages/`, `ProjectSettings/`) exist.
3. **Check C# scripts count:** Confirms C# source files are present inside `Assets/`.
4. **Large file scan:** Scans and reports files larger than `50MB` to help keep the repository clean.

## 📁 Project Structure
- `Assets/` — Game scripts, sprites, UI assets, scenes, and prefabs
- `Packages/` — Unity package manifest and dependencies
- `ProjectSettings/` — Unity project configuration
- `Docs/` — Project documentation and reports
- `.github/workflows/` — GitHub Actions CI configuration

## 🚀 Getting Started
1. Clone the repository:
   ```bash
   git clone [https://github.com/dangquoctien/GameDungeon-Scavenger.git](https://github.com/dangquoctien/GameDungeon-Scavenger.git)
