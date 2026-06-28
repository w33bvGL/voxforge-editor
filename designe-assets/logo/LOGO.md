# VoxForge — Логотип и иконка приложения

---

## Промт для генерации логотипа

Подходит для **Midjourney**, **DALL-E 3**, **Stable Diffusion XL**, **Ideogram**.

```
Professional app icon for a 3D voxel editor software called "VoxForge".

The icon shows a stylized anvil built entirely from voxel cubes (isometric,
Minecraft-style pixel blocks). The anvil sits slightly angled, rendered in
isometric 3D perspective. The top face glows with molten amber-orange light
(#FF6B35) as if freshly forged. The side faces are deep cool charcoal
(#1E1E2E). A few individual voxel cubes are "breaking off" or flying away
from the anvil edge — suggesting creation and construction.

Color palette:
  - Background: deep navy-black #0E0E16 (or transparent for SVG)
  - Voxel structure: #2A2A42 (dark) / #3D3D5C (mid) / #5A5AFF (highlight edge)
  - Glow / emissive: #FF6B35 (amber-orange), inner bloom #FFB347
  - Accent edge highlight: #7B7BFF (electric blue-violet)

Style: clean modern flat-3D, bold geometric shapes, no gradients on cube faces
(flat shading only), subtle outer glow, no text, reads clearly at 16×16 pixels.

The overall silhouette must be recognizable as an anvil even at small sizes.
Aspect ratio: 1:1 square. Render on transparent background.

--style raw --ar 1:1 --v 6
```

### Дополнительные варианты промта

**Минималистичный (Ideogram / DALL-E):**
```
Minimalist app icon: isometric voxel anvil, dark navy background #0E0E16,
electric blue (#5A5AFF) and amber (#FF6B35) accent colors, flat 3D cubes,
no text, crisp edges, app icon style, 1:1 square
```

**С буквами (если нужен логотип с текстом):**
```
[the icon above] + wordmark "VoxForge" in a clean geometric sans-serif
(similar to Inter or Geist), color #F5F5FA, placed to the right of the icon,
horizontal lockup, dark background
```

---

## Куда класть файлы

```
src/VoxForge.App/
└── Assets/
    └── Icons/
        ├── voxforge.svg          ← мастер (вектор, всегда делай первым)
        ├── voxforge-source.png   ← исходник 1024×1024 из генератора
        │
        ├── voxforge.ico          ← Windows (multi-size, см. ниже)
        ├── voxforge.icns         ← macOS
        │
        └── png/
            ├── icon-16.png
            ├── icon-32.png
            ├── icon-48.png
            ├── icon-64.png
            ├── icon-128.png
            ├── icon-256.png
            └── icon-512.png
```

---

## Нужные размеры

| Размер    | Где используется                                       |
|-----------|--------------------------------------------------------|
| 16×16     | Windows taskbar, Explorer (мелкий), Avalonia title bar |
| 32×32     | Windows taskbar (стандарт), меню                       |
| 48×48     | Windows Explorer (средний)                             |
| 64×64     | Linux app list                                         |
| 128×128   | macOS Finder, Linux                                    |
| 256×256   | Windows Explorer (крупный), Avalonia `Window.Icon`     |
| 512×512   | macOS Retina, Linux hiDPI                              |
| 1024×1024 | macOS Retina @2x, источник для всего                   |

---

## Как подключить в проект

### 1. Windows ICO (обязательно)

`voxforge.ico` — мультиразмерный файл. Сделать из PNG через ImageMagick:

```bash
magick voxforge-source.png \
  -define icon:auto-resize=256,128,64,48,32,16 \
  voxforge.ico
```

Прописать в `VoxForge.App.csproj`:

```xml
<PropertyGroup>
  <ApplicationIcon>Assets/Icons/voxforge.ico</ApplicationIcon>
</PropertyGroup>

<ItemGroup>
  <Content Include="Assets/Icons/voxforge.ico">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
</ItemGroup>
```

### 2. Avalonia — иконка окна

В `MainWindow.axaml` добавить атрибут `Icon`:

```xml
<Window ...
        Icon="/Assets/Icons/png/icon-256.png">
```

PNG должен быть включён в сборку как `AvaloniaResource` в `.csproj`:

```xml
<ItemGroup>
  <AvaloniaResource Include="Assets/**" />
</ItemGroup>
```

### 3. macOS ICNS

Нужен macOS для `iconutil`, или `png2icns` на Linux:

```bash
# Linux
png2icns voxforge.icns \
  png/icon-16.png png/icon-32.png png/icon-128.png \
  png/icon-256.png png/icon-512.png
```

---

## Быстрый старт (временная заглушка)

Пока логотипа нет — сгенерировать placeholder через ImageMagick:

```bash
magick -size 256x256 xc:"#0E0E16" \
  -fill "#5A5AFF" -draw "roundrectangle 48,48 208,208 16,16" \
  -fill "#FF6B35" -draw "roundrectangle 80,80 176,176 8,8" \
  Assets/Icons/png/icon-256.png
```
