# Godot Scene & Resource Preview Handler (Windows Explorer)

A lightweight, native **Windows Explorer Preview Handler** for Godot `.tscn` (Scene) and `.tres` (Resource) files. Inspect your Godot scenes, node trees, attached scripts, property overrides, sub-resources, and signal connections directly inside the Windows Explorer Preview Pane (`Alt + P`) — **without launching Godot**.

---

## Features

- **Collapsible Scene Hierarchy Tree** — Displays node types (`[3D]`, `[2D]`, `[UI]`, `[Scene]`, `[Audio]`), `%UniqueNames`, groups, and attached script filenames at a glance.
- **Node & Resource Inspector** — Click any node or resource to see its exported property overrides with automatically resolved `ExtResource` and `SubResource` targets.
- **Scripts & External Resources Tab** — Quick table of every `res://` dependency, script, packed scene, texture, and UID.
- **Sub-Resources Tab** — Browse embedded shapes, materials, curves, and shaders with their properties.
- **Signals Tab** — View all `[connection]` entries (`Signal`, `From`, `To`, `Method`).
- **Live Search / Filter** — Filter nodes, types, scripts, and resources instantly.
- **Automatic Dark / Light Theme** — Adapts to your Windows Explorer theme.
- **Standalone Tester App** — Drag-and-drop `.tscn` / `.tres` files into `GodotPreviewTester.exe` to preview without even registering COM.
- **Godot 3 & Godot 4 Support** — Handles both `format=2` and `format=3` text formats.

---

## Quick Install (Beginners)

1. Ensure you have the **.NET 8 Desktop Runtime (x64)** installed on Windows.
2. Download the latest `GodotPreviewHandler-win-x64.zip` from the **GitHub Actions** tab (or **Releases**).
3. Extract the ZIP to a permanent folder (for example: `C:\Tools\GodotPreviewHandler`).
4. Double-click **`Install.bat`** and approve the Administrator prompt.
5. Open Windows Explorer, press **`Alt + P`** to open the Preview Pane, and click any `.tscn` or `.tres` file!

To uninstall later, double-click **`Uninstall.bat`**.

---

## Building from Source (Developers)

```powershell
dotnet build GodotPreviewHandler.sln -c Release -p:Platform=x64
```

Then run `scripts/Install.bat` (or `scripts/Install.ps1` in an elevated PowerShell).

---

## Automatic GitHub Builds

This repository includes `.github/workflows/build.yml`.
- Every push to `main` / `master` automatically builds the x64 Preview Handler + Standalone Tester and uploads `GodotPreviewHandler-win-x64.zip` as a workflow artifact.
- Pushing a version tag (e.g., `git tag v1.0.0 && git push origin v1.0.0`) automatically publishes a **GitHub Release** with the ready-to-install ZIP attached.
