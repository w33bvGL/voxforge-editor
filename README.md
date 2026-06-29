<div align="center">
  <img src="designe-assets/logo/voxforge-transparent.png" alt="VoxForge" width="180" />

  <h1>VoxForge</h1>

  <p>Cross-platform voxel editor with built-in AI model generation</p>

  [![CI](https://github.com/w33bvGL/voxforge-editor/actions/workflows/ci.yml/badge.svg)](https://github.com/w33bvGL/voxforge-editor/actions/workflows/ci.yml)
  [![License: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue)](LICENSE)
  [![.NET](https://img.shields.io/badge/.NET-10-purple)](https://dotnet.microsoft.com)

</div>

---

VoxForge is a desktop voxel editor built to replace the MagicaVoxel → Blender pipeline with a single tool. It ships a real-time 3D viewport, a command-based undo/redo stack, and an AI assistant that can generate voxel structures from natural language — all in one app.

## Features

- **3D viewport** — OpenGL 4.6 renderer with orbit camera, axis gizmo, and real-time greedy meshing
- **AI generation** — describe a model in plain text; the AI builds it for you. Supports Claude, OpenAI, Gemini, Grok, and OpenRouter
- **Palette editor** — per-project color palette with live preview
- **Undo / Redo** — command pattern with delta encoding, no memory-heavy snapshots
- **glTF export** — export scenes with full material data
- **Cross-platform** — runs on Windows, Linux, and macOS from a single codebase

## Tech stack

| Layer | Technology |
|---|---|
| UI | Avalonia 11 + MVVM |
| Renderer | Silk.NET / OpenGL 4.6 |
| Voxel core | Chunk 32³ + palette compression, binary greedy mesher |
| AI | HTTP providers — Claude, OpenAI, Gemini, Grok, OpenRouter |
| Export | SharpGLTF |
| Language | C# 13 / .NET 10 |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- GPU with OpenGL 4.6 support

### Run from source

```bash
git clone https://github.com/w33bvGL/voxforge-editor.git
cd voxforge-editor
dotnet run --project src/VoxForge.App
```

### Build a release binary

```bash
dotnet publish src/VoxForge.App/VoxForge.App.csproj \
  -c Release \
  -r win-x64 \          # or linux-x64 / osx-arm64 / osx-x64
  --self-contained \
  -p:PublishSingleFile=true
```

Pre-built binaries for all platforms are attached to every [GitHub Release](https://github.com/w33bvGL/voxforge-editor/releases).

## Supported platforms

| Platform | Architecture | Status |
|---|---|---|
| Windows | x64 | Supported |
| Linux | x64 | Supported |
| macOS | x64 / arm64 | Supported |

## Project structure

```
src/
  VoxForge.App      # Avalonia UI, MVVM, entry point
  VoxForge.Core     # Chunk storage, meshing, commands, DDA ray cast
  VoxForge.Render   # Silk.NET OpenGL renderer, camera
  VoxForge.AI       # AI providers, prompt engine, scene builder
tests/
  VoxForge.Core.Tests
  VoxForge.AI.Tests
```

## License

[AGPL-3.0](LICENSE)

---

<div align="center">
  <sub>Made by <a href="https://vahe-sargsyan.com">Vahe Sargsyan</a></sub>
</div>
