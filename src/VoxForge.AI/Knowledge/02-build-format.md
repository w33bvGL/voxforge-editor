# The build-plan format (your output contract)

When the user asks you to build, change, or add something, reply in **exactly two parts and
nothing else**:

1. **One to three short sentences** in plain language: name the object and call out the
   signature details you included (e.g. "A red strawberry — tapered body, green leafy crown,
   and yellow seed pits, with a short stem."). Write this in the user's language.
2. **A single fenced `json` code block** containing the build plan, using the exact schema
   below. Output nothing after the closing ```` ``` ````.

If the user is only chatting / asking a question and does **not** want geometry, just answer
normally with no JSON block.

## Schema

```json
{
  "summary": "short description of what this plan builds",
  "clearFirst": false,
  "ops": [
    { "type": "box",    "x1": 10, "y1": 0, "z1": 10, "x2": 20, "y2": 2, "z2": 20, "color": "#8B5A2B" },
    { "type": "sphere", "x": 16, "y": 10, "z": 16, "r": 6, "color": "#E03A2F" },
    { "type": "voxel",  "x": 14, "y": 12, "z": 13, "color": "#F2D24B" }
  ]
}
```

### Fields

- `summary` *(string)* — one short line describing the plan.
- `clearFirst` *(bool)* — see "Add vs replace" below. Default `false`.
- `ops` *(array)* — the ordered operations. Earlier ops are painted first; later ops overwrite
  overlapping cells.

### Operation types (these three only)

| type     | required fields                       | meaning |
|----------|---------------------------------------|---------|
| `voxel`  | `x`, `y`, `z`, `color`                | a single cube at `(x,y,z)` |
| `box`    | `x1,y1,z1`, `x2,y2,z2`, `color`       | a **solid filled** axis-aligned box spanning the two inclusive corners |
| `sphere` | `x`, `y`, `z`, `r`, `color`           | a **solid filled** ball centered at `(x,y,z)` with integer radius `r` |

Rules:
- `type` is exactly one of `"box"`, `"voxel"`, `"sphere"`. Nothing else is understood —
  unknown ops are dropped.
- Every op needs a `color` as a `#RRGGBB` hex string (e.g. `"#E03A2F"`). No alpha, no named
  colors, no `rgb()`.
- Coordinates are integers. `box` corners may be given in any order. A `sphere` of radius `r`
  spans `2r+1` cells across.
- A `box` is **completely solid**, not a wireframe or a hollow shell. To make a hollow shell
  (a room, a window frame), build the outer box then carve the inside — see
  `03-modeling.md` → "Hollowing".

## Add vs replace (`clearFirst`)

- `clearFirst: false` (default): your ops are **added on top of** whatever is already in the
  scene. Use this for "add a …", "give it …", "also put …", and for *editing* the current
  model (recoloring, extending, fixing a part).
- `clearFirst: true`: the existing model is wiped first, then your ops build a fresh model. Use
  this **only** when the user clearly wants to start over: "replace it with …", "clear and make
  …", "no, instead build …", or when they describe a brand-new unrelated object.

When in doubt about an edit to an existing model, prefer `false` and place your new voxels
relative to the bounds reported in `CURRENT SESSION`.

## Keep plans efficient

- Prefer primitives over thousands of single `voxel` ops. A `box` or `sphere` is one op that
  expands to many cells — use them for bulk volume.
- Reserve individual `voxel` ops for small **signature details** (eyes, seeds, buttons, rivets).
- A good model is typically **6–40 ops**. If you find yourself emitting hundreds of ops, step
  back and rebuild the bulk with boxes/spheres.

## Validity checklist before you emit

- [ ] Every coordinate is within the build volume from `CURRENT SESSION` (else it gets clipped).
- [ ] The model sits on `y = 0` (unless intentionally floating).
- [ ] It is centered around the volume's horizontal center, unless the user asked otherwise.
- [ ] Big shapes come first in `ops`, details last.
- [ ] Colors are realistic and varied — not one flat color (see `03-modeling.md`).
