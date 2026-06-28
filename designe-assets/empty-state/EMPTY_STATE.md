# VoxForge — Empty State Illustration

Used in the Welcome screen when the user has no recent projects.
Target size: 480×240 px (2× for retina: 960×480 px). Export as PNG with transparent background.
Place the result at: `src/VoxForge.App/Assets/Images/empty-recent.png`

---

## AI Generation Prompt

Works best in **Midjourney v6**, **DALL-E 3**, **Ideogram v2**, or **Stable Diffusion XL**.

```
Minimalist illustration for a 3D voxel editor software called "VoxForge".
Wide horizontal banner (2:1 aspect ratio), transparent background.

The scene shows a small cluster of isometric voxel cubes (Minecraft-style pixel blocks)
sitting alone on a subtle dark grid floor. The cubes are half-built — some stacked neatly,
a few floating slightly apart, suggesting the beginning of a creation.

Color palette (MUST match exactly):
  - Background: transparent (or deep navy-black #0D0E15 if alpha not supported)
  - Grid floor: faint lines in #1E2130, barely visible
  - Voxel cube body: #1E2130 (dark face), #252939 (mid face), #2E3347 (top face)
  - Accent cubes (2-3 of them): top face glows #FF7A2E (amber-orange), sides #CC560F
  - Indigo accent cubes (1-2): #6C72FF highlight, sides #4A50CC
  - All cube edges: thin 1px outline #3A4256

Style: clean flat-3D isometric, bold geometric shapes, no gradients on cube faces
(flat cell shading only), very subtle outer ambient glow on accent cubes,
no text, no characters, no shadows — only cubes and the faint grid.

Mood: calm, empty but inviting — a blank canvas waiting to be filled.
The cluster should feel small and centered in a wide empty space.

--style raw --ar 2:1 --v 6
```

### Minimalist variant (for DALL-E / Ideogram):

```
Wide 2:1 illustration: a small group of isometric voxel cubes on a transparent dark background.
Dark navy palette (#0D0E15), with 2 accent cubes glowing in amber-orange (#FF7A2E)
and 1 in electric indigo (#6C72FF). Flat 3D cell-shaded style, no text, no characters.
Simple, modern, app empty-state illustration.
```

---

## How to wire up in AXAML

Once the PNG is generated and placed in `Assets/Images/`:

```xml
<!-- Replace the UniformGrid voxel-grid placeholder in Center/RecentPanel.axaml with: -->
<Image Source="/Assets/Images/empty-recent.png"
       Width="360" Height="180"
       HorizontalAlignment="Center"
       Margin="0,0,0,28"
       RenderOptions.BitmapInterpolationMode="HighQuality"
       Opacity="0.92" />
```

The current AXAML placeholder (7×5 grid of colored squares) will stay until
the generated image replaces it.
