<div align="center">
  <img src="designe-assets/logo/voxforge-transparent.png" alt="VoxForge" width="180" />

  <h1>VoxForge</h1>

  <p>Voxel editor with AI-powered mesh optimization and animation — built for gamedev</p>

  [![CI](https://github.com/w33bvGL/voxforge-editor/actions/workflows/ci.yml/badge.svg)](https://github.com/w33bvGL/voxforge-editor/actions/workflows/ci.yml)
  [![License: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue)](LICENSE)
  [![.NET](https://img.shields.io/badge/.NET-10-purple)](https://dotnet.microsoft.com)

</div>

---

VoxForge is a voxel editor designed for game developers. Model with voxels, let AI generate and optimize meshes for production, then animate directly in the editor — without jumping between MagicaVoxel, Blender, and your game engine.

## Features

- **AI model generation** — describe what you need, AI builds the voxel model. Supports Claude, OpenAI, Gemini, Grok, OpenRouter
- **AI mesh optimization** — automatically reduces polygon count and cleans topology for game-ready assets
- **Animation** — create and preview animations without leaving the editor
- **Real-time 3D viewport** — OpenGL 4.6, orbit camera, greedy meshing at ~74µs/chunk
- **glTF export** — export optimized meshes with materials and animations, ready to drop into any engine
- **Cross-platform** — Windows, Linux, macOS

## Tech stack

| Layer | Technology |
|---|---|
| UI | Avalonia 11 + MVVM |
| Renderer | Silk.NET / OpenGL 4.6 |
| Voxel core | Chunk 32³ + palette compression, binary greedy mesher |
| AI | Claude, OpenAI, Gemini, Grok, OpenRouter |
| Export | SharpGLTF |
| Language | C# 13 / .NET 10 |

## Getting started

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download), GPU with OpenGL 4.6

```bash
git clone https://github.com/w33bvGL/voxforge-editor.git
cd voxforge-editor
dotnet run --project src/VoxForge.App
```

Pre-built binaries for Windows, Linux, and macOS are on the [Releases](https://github.com/w33bvGL/voxforge-editor/releases) page.

## License

[AGPL-3.0](LICENSE)

---

<div align="center">
  <sub>Made by <a href="https://vahe-sargsyan.com">Vahe Sargsyan</a></sub>
</div>
