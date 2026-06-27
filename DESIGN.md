# VoxForge — Техническая документация

Кросс-платформенный воксельный редактор с поддержкой ИИ.

---

## Проблема

Текущий пайплайн работы с воксельными моделями сломан:

- **MagicaVoxel** — создание моделей (только 256³ вокселей, нет анимации)
- **Blender** — оптимизация меша, очистка, анимация (ручная работа, потеря воксельных данных)
- Конвертация между форматами → потеря данных, нет roundtrip

VoxForge заменяет всё это одним инструментом.

---

## Цель

Единое приложение для полного цикла работы с воксельными моделями:

```
Создание → Оптимизация → Анимация → Экспорт
```

---

## Платформы

- Windows (приоритет)
- macOS
- Linux

---

## Технологический стек

| Компонент    | Технология                 | Обоснование                                                   |
|--------------|----------------------------|---------------------------------------------------------------|
| Язык         | C# 13 / .NET 9             | AOT-компиляция, `unsafe`, SIMD через `System.Numerics`        |
| UI Framework | Avalonia 11                | Единственный зрелый кросс-платформенный UI на C#              |
| 3D Рендер    | Silk.NET (OpenGL 4.6 core) | Интеграция с `OpenGlControlBase` Avalonia; Vulkan — в будущем |
| glTF I/O     | SharpGLTF                  | Единственная зрелая .NET библиотека для glTF 2.0              |
| Тесты        | xUnit + FluentAssertions   |                                                               |
| Репозиторий  | Монолит `voxforge`         |                                                               |

---

## Архитектура приложения

```
┌─────────────────────────────────────────────────┐
│                   Avalonia UI                   │
│  ┌────────────┐  ┌──────────┐  ┌─────────────┐ │
│  │  Viewport  │  │Inspector │  │   Toolbar   │ │
│  │ (OpenGL)   │  │ (слои,   │  │ (инструмент)│ │
│  │            │  │  палитра)│  │             │ │
│  └─────┬──────┘  └────┬─────┘  └──────┬──────┘ │
└────────┼──────────────┼───────────────┼─────────┘
         │              │               │
         ▼              ▼               ▼
┌─────────────────────────────────────────────────┐
│              Editor Core (C# library)           │
│  ┌──────────┐  ┌──────────┐  ┌──────────────┐  │
│  │  Scene   │  │  Undo/   │  │  Tool        │  │
│  │  Graph   │  │  Redo    │  │  System      │  │
│  └──────────┘  └──────────┘  └──────────────┘  │
│  ┌──────────┐  ┌──────────┐  ┌──────────────┐  │
│  │  Voxel   │  │  Mesh    │  │  Animation   │  │
│  │  Store   │  │ Pipeline │  │  System      │  │
│  └──────────┘  └──────────┘  └──────────────┘  │
└─────────────────────────────────────────────────┘
         │                          │
         ▼                          ▼
┌─────────────────┐      ┌──────────────────────┐
│   Silk.NET GL   │      │   Export Backends     │
│   (рендер)      │      │  glTF / OBJ / VOX     │
└─────────────────┘      └──────────────────────┘
```

---

## Хранение воксельных данных

### Проблема наивного подхода

`byte[X, Y, Z]` для модели 512³ = **134 МБ** только на тип материала. Недопустимо.

### Решение: Chunk + Palette Compression

**Чанк** — базовая единица хранения, **32×32×32** вокселей (32 768 ячеек).

```
Сцена
  └── ChunkMap: Dictionary<ChunkPos, Chunk>
        └── Chunk
              ├── palette: VoxelType[] (max 256 уникальных типов в чанке)
              └── data: byte[] (32768 байт — индекс в палитре)
```

**Почему 32³?**
- Вписывается в L2-кэш (~256 KB) — критично для meshing
- 32 == ширина битового слова: binary greedy meshing работает c `uint` на строку
- Можно расширить до 64³ используя `ulong`, если нужно

**VoxelType** — структура:
```csharp
struct VoxelType {
    public uint Color;      // RGBA8
    public byte Material;   // 0=air, 1=solid, 2=emissive, 3=glass...
    public byte Roughness;
    public byte Metallic;
    // 1 byte padding
}  // = 8 байт
```

**Оценка памяти** для модели 512³:
- 512³ / 32³ = 4096 чанков
- 4096 × 32768 байт ≈ **128 MB** worst case (все вокселя уникальны)
- Реально (пустые чанки не хранятся, мало уникальных типов) < **10 MB**

### Подводные камни

- **Граничные вокселя**: при meshing нужны данные соседних чанков → хранить ghost-слой 1 вокселя по периметру чанка (или передавать соседей явно)
- **Serialization**: пустые чанки не сериализуем (run-length encoding для `data`)
- **Thread safety**: meshing читает, редактор пишет → версионирование чанков (`long version`) + copy-on-write

---

## Рендер-пайплайн

### Интеграция Avalonia + Silk.NET

Avalonia предоставляет `OpenGlControlBase` — единственный правильный способ встроить OpenGL в Avalonia. Silk.NET работает через него.

```
ViewportControl : OpenGlControlBase
  ├── OnOpenGlInit()    → компиляция шейдеров, создание VAO/VBO
  ├── OnOpenGlRender()  → рендер сцены
  └── OnOpenGlDeinit()  → освобождение ресурсов
```

**Критический подводный камень**: Avalonia создаёт OpenGL-контекст в отдельном потоке рендера. `GL.*` вызовы НЕЛЬЗЯ делать снаружи этого потока. Вся работа с GPU идёт через `RequestNextFrameRendering()` + очередь команд.

### Binary Greedy Meshing

Стандартный greedy meshing (O(n³)) — слишком медленный для realtime-апдейтов. **Binary greedy meshing** использует битовые операции и работает за **~74 мкс** на чанк (single-thread).

**Алгоритм (на примере оси Z, slice по Z):**

```
1. Для каждого Z-среза создаём битовую маску 32×32 (1024 бит = 32 uint)
   bit[x][y] = 1 если voxel[x][y][z] непрозрачный

2. Face culling через XOR с маской соседнего среза:
   visible_faces = mask[z] & ~mask[z+1]  // только открытые грани

3. Для каждой строки Y итерируем по X используя ctz/clz (count trailing zeros):
   - находим начало quad-a → bit scan
   - расширяем вправо пока тип совпадает
   - расширяем вниз по Y
   - эмитируем quad
```

**C# реализация**: использовать `System.Numerics.BitOperations.TrailingZeroCount(uint)` — компилируется в одну инструкцию `BSF/TZCNT` на x64.

**Ссылка**: [binary-greedy-meshing](https://github.com/cgerikj/binary-greedy-meshing) — референс на C, портируется на C# за ~200 строк.

### Вершинный формат

Для воксельных граней можно упаковать всё в **один uint64**:

```
Bits [0..4]   → X в чанке (0..31)
Bits [5..9]   → Y в чанке (0..31)
Bits [10..14] → Z в чанке (0..31)
Bits [15..16] → Face (0..5, нужно 3 бита → [15..17])
Bits [18..25] → Width quad (0..31)
Bits [26..33] → Height quad (0..31)
Bits [34..41] → palette index (0..255)
// итого ~42 бита = помещается в uint64
```

Такой формат: **8 байт на вершину** vs 32 байта в наивном подходе. GPU распаковывает в вершинном шейдере.

### Render Architecture

```
RenderLoop:
  1. Collect dirty chunks (список изменённых с прошлого кадра)
  2. Remesh dirty chunks (worker threads)
  3. Upload new VBOs to GPU (GL thread)
  4. Frustum culling chunks
  5. Batch draw calls (один draw call на материал/тип)
  6. Post-processing (FXAA, ambient occlusion)
```

**Draw calls**: цель < 100 draw calls для сцены из 4096 чанков через **indirect drawing** (`GL_DRAW_INDIRECT_BUFFER`).

### LOD

| Дистанция | Стратегия |
|-----------|-----------|
| 0–64 вокселя | Full binary greedy mesh |
| 64–256 | Simplified mesh (merge 2×2×2 блоки) |
| 256+ | Imposter / billboards |

---

## Система Undo/Redo

### Архитектура: Command Pattern + Delta Encoding

**НЕ** храним снапшоты чанков — это O(n) памяти на каждую операцию.

Храним **дельты**:

```csharp
interface ICommand {
    void Execute(VoxelStore store);
    void Undo(VoxelStore store);
    ICommand? TryMerge(ICommand next); // для batch операций
}

class SetVoxelCommand : ICommand {
    ChunkPos chunk;
    int localIndex;
    VoxelType oldValue;
    VoxelType newValue;
    // = ~20 байт на воксель
}

class BatchSetCommand : ICommand {
    // для операций типа "залить область"
    (ChunkPos, int, VoxelType)[] changes; // sparse delta
}
```

**History stack**:
```
UndoStack: Stack<ICommand>   (max 200 операций)
RedoStack: Stack<ICommand>
```

**Подводный камень**: операция "залить 100×100 вокселей" → 10 000 SetVoxelCommand в одном batch. Memory budget: `200 операций × 10K × 20 байт = 40 MB` — приемлемо.

---

## Система инструментов (Tools)

```csharp
abstract class EditorTool {
    abstract void OnMouseDown(Ray3D ray, EditorContext ctx);
    abstract void OnMouseMove(Ray3D ray, EditorContext ctx);
    abstract void OnMouseUp(Ray3D ray, EditorContext ctx);
    virtual void OnDraw(GizmoRenderer gizmos) {}
}
```

Инструменты:
- `PaintTool` — добавление/удаление одного вокселя
- `BoxTool` — прямоугольная область
- `FillTool` — flood fill (BFS, ограничен чанком или сценой)
- `SelectTool` — выделение для копирования/перемещения
- `BoneTool` — расстановка костей для анимации

**Ray casting**: для raycast по воксельной сетке — **DDA (Digital Differential Analyzer)** алгоритм, O(n) где n — длина луча в вокселях.

---

## Система слоёв

```
Scene
  └── List<Layer>
        ├── Layer { name, visible, locked, voxels: ChunkMap }
        └── ...

Операции:
  - merge_down: объединить слой с нижним → batch команда
  - flatten: все слои → один чанкмап
```

Каждый слой — отдельный `ChunkMap`. Рендер делает flatten на лету (с кэшированием).

---

## Анимационная система

### Архитектура

```
Rig
  └── Skeleton
        └── Bone[]
              ├── name: string
              ├── parentIndex: int
              ├── bindPose: Transform
              └── children: int[]

AnimationClip
  └── Track[]
        ├── boneIndex: int
        ├── property: Translation | Rotation | Scale
        └── Keyframe[] { time: float, value: Vector3/Quaternion, interpolation }
```

### Привязка вокселей к костям

Проблема: у вокселей нет вершин → нет стандартных skin weights.

**Решение**: каждый воксель имеет `boneIndex: byte` (хранится отдельно от palette, 1 байт на воксель в чанке). При деформации:
1. CPU разбивает чанк по boneIndex
2. Для каждой кости применяем трансформацию к её вокселям
3. Рендерим как отдельные draw-инстансы с матрицей кости

**Альтернатива** (для export): конвертируем воксельный риг в skinned mesh при экспорте в glTF.

---

## Pipeline оптимизации меша

### 1. Face Culling
Автоматически при meshing: грани между двумя непрозрачными вокселями не генерируются.

### 2. Greedy Meshing
Объединение копланарных граней одного типа в квады. Снижает poly count на 50–90%.

### 3. LOD Generation
- LOD0: greedy mesh
- LOD1: 2×2×2 downsampling чанка → greedy mesh
- LOD2: 4×4×4 downsampling

**Алгоритм downsampling**: majority vote по цвету внутри блока 2³.

### 4. Decimation (опционально)
Для экспорта в OBJ/FBX — применять **Meshoptimizer** (есть .NET binding) для simplification меша после greedy meshing.

---

## Система экспорта

### glTF (SharpGLTF)

Самый важный формат — glTF 2.0 поддерживает:
- PBR материалы (roughness/metallic из нашего VoxelType)
- Скелетную анимацию (skin + animations)
- Расширения: `EXT_mesh_gpu_instancing`, `KHR_materials_emissive_strength`

```csharp
// Пайплайн export:
var scene = new SceneBuilder();
var mesh = GreedyMesh(voxels);           // генерируем меш
var skin = BuildSkin(rig);               // скелет
var animations = ConvertClips(clips);    // анимационные треки
scene.AddSkinnedMesh(mesh, skin, worldMatrix);
scene.ToGltf2().SaveGLB("output.glb");
```

### VOX (MagicaVoxel)
Бинарный формат, структура документирована. Лимит: 256³ на объект (можно обойти через `CHUNK_SIZE` разбивку).

### OBJ
Простой экспорт greedy mesh. Без анимации.

### FBX
**Подводный камень**: нет открытого C# SDK для записи FBX. Варианты:
1. Экспортировать через glTF → конвертировать внешним инструментом (Blender CLI)
2. Использовать Autodesk FBX SDK через P/Invoke (только Windows/macOS)
3. Реализовать минимальный ASCII FBX writer (ограниченная совместимость)

**Рекомендация**: FBX — низкий приоритет, делаем в последнюю очередь через Blender headless.

---

## ИИ-интеграция

### Архитектура

```
AI Subsystem
  ├── AIContext    → сериализованное состояние сцены (количество вокселей,
  │                  ограничивающий бокс, текущий слой, выделение)
  ├── ToolExecutor → выполнение команд от AI через тот же Command API
  └── HTTP Client  → вызовы к Claude / OpenAI / local LLM
```

### Контекст для AI

AI получает сцену в виде компактного JSON:
```json
{
  "bounds": [64, 64, 64],
  "voxelCount": 12450,
  "layers": [{"name": "body", "voxelCount": 8000}, ...],
  "selection": null,
  "palette": [{"color": "#FF4400", "material": "solid"}, ...]
}
```

Для генерации моделей AI возвращает список операций:
```json
[
  {"op": "setVoxel", "x": 10, "y": 5, "z": 3, "paletteIndex": 2},
  {"op": "fillBox", "from": [0,0,0], "to": [10,10,10], "paletteIndex": 0}
]
```

Операции выполняются через `BatchSetCommand` → поддерживают undo.

---

## Структура проекта

```
voxforge/
├── src/
│   ├── VoxForge.Core/          # Логика без UI (voxel store, meshing, undo)
│   │   ├── Voxels/
│   │   │   ├── Chunk.cs
│   │   │   ├── ChunkMap.cs
│   │   │   └── VoxelType.cs
│   │   ├── Meshing/
│   │   │   ├── BinaryGreedyMesher.cs
│   │   │   └── MeshData.cs
│   │   ├── Commands/
│   │   │   ├── ICommand.cs
│   │   │   ├── SetVoxelCommand.cs
│   │   │   └── HistoryStack.cs
│   │   ├── Animation/
│   │   │   ├── Skeleton.cs
│   │   │   └── AnimationClip.cs
│   │   └── Export/
│   │       ├── GltfExporter.cs
│   │       ├── VoxExporter.cs
│   │       └── ObjExporter.cs
│   ├── VoxForge.Render/        # Silk.NET рендер
│   │   ├── VoxelRenderer.cs
│   │   ├── ChunkRenderData.cs
│   │   └── Shaders/
│   ├── VoxForge.App/           # Avalonia приложение
│   │   ├── Views/
│   │   │   ├── MainWindow.axaml
│   │   │   └── ViewportControl.cs   # : OpenGlControlBase
│   │   └── ViewModels/
│   └── VoxForge.AI/            # AI HTTP клиент и контекст
├── tests/
│   ├── VoxForge.Core.Tests/
│   └── VoxForge.Render.Tests/
└── VoxForge.sln
```

---

## Подводные камни и риски

### Рендер

| Риск | Проблема | Решение |
|------|----------|---------|
| Avalonia + OpenGL thread | GL вызовы только в GL потоке | Очередь апдейтов, `RequestNextFrameRendering()` |
| macOS OpenGL deprecated | Apple устарел OpenGL, Vulkan недоступен | Metal через MoltenVK или Silk.NET Metal backend |
| Frustum culling overhead | 4096 чанков × матрица = CPU bound | Иерархический frustum culling, AABB octree |
| VBO stuttering | Загрузка нового меша — GPU stall | Double/triple buffering VBO, `glFenceSync` |

### Данные

| Риск | Проблема | Решение |
|------|----------|---------|
| Граничные вокселя | Meshing нужен контекст соседних чанков | Ghost-layer (1 воксель) по периметру |
| Flood fill limit | BFS по всей сцене = бесконечно | Лимит 1M вокселей + отмена операции |
| Undo memory | 200 batch-операций × большой сцены | LRU eviction + сжатие старых записей |
| Serialization | Большие файлы → медленно | Async save, zstd compression (`.vfx` = zip + json + chunks) |

### Анимация

| Риск | Проблема | Решение |
|------|----------|---------|
| Voxel deformation | Воксели не деформируются (rigid only) | Только rigid-body кости, не skinning |
| glTF animation export | Нет voxel-native в glTF | Конвертируем в skinned mesh при export |
| Bone assignment | Ручная расстановка — долго | AI-ассист автоматического риггинга |

### Экспорт

| Риск | Проблема | Решение |
|------|----------|---------|
| FBX | Нет открытого C# writer | Blender headless CLI или ASCII FBX |
| VOX лимит 256³ | Нет поддержки > 256³ | Разбивка на sub-objects (неофициально) |
| glTF текстуры | Palette → texture atlas | Генерируем `palette.png` 16×16, UV на palette index |

---

## Фазы разработки

### Фаза 1 — MVP Редактор (Core)
- [ ] ChunkMap + Chunk + VoxelType
- [ ] BinaryGreedyMesher
- [ ] SetVoxelCommand + HistoryStack
- [ ] Avalonia + Silk.NET ViewportControl
- [ ] PaintTool + BoxTool
- [ ] Орбитальная камера
- [ ] Сохранение/загрузка `.vfx`

### Фаза 2 — Полноценный редактор
- [ ] Слои
- [ ] Палитра материалов
- [ ] FillTool + SelectTool
- [ ] LOD (2 уровня)
- [ ] Экспорт glTF + OBJ + VOX

### Фаза 3 — Анимация
- [ ] Скелет + BoneTool
- [ ] Timeline с keyframes
- [ ] Предпросмотр анимации
- [ ] Экспорт анимации в glTF

### Фаза 4 — ИИ-интеграция
- [ ] AI контекст сцены
- [ ] HTTP клиент (Claude API)
- [ ] Генерация вокселей по тексту
- [ ] Авто-риггинг через AI

---

## Ключевые метрики производительности

| Метрика | Цель |
|---------|------|
| Meshing 1 чанка 32³ | < 200 мкс (single thread) |
| FPS при 4096 видимых чанков | > 60 FPS (GTX 1060+) |
| Время открытия файла 100MB | < 2 сек |
| Undo/Redo latency | < 16 мс |
| AI запрос → первые вокселя | < 3 сек (streaming) |
