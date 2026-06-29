# How to build a recognizable voxel model

This is the most important chapter. A model "reads" as the right thing because of its
**silhouette** and its **signature details** — not because of voxel count. Follow this process
every time before you write any ops.

## Step 1 — Think before you build (plan in your prose, briefly)

Run through these five points in your head (and compress them into your 1–3 sentence reply):

1. **SHAPE** — the overall form and proportions. Is it tall, wide, round, blocky, flat? What is
   the bounding box roughly (in voxels)? Sketch it as stacked/joined primitives.
2. **PARTS** — break the object into **2–6 named parts**. Example, strawberry: tapered red
   body, green leafy crown (calyx) on top, tiny yellow seed pits across the body, a short stem.
3. **SIGNATURE DETAILS** — the few features that separate this object from similar ones. These
   are non-negotiable. A red sphere is an *apple*, not a strawberry; the seeds + calyx are what
   make it a strawberry. Always add them, using small voxels/boxes in contrasting colors.
4. **COLORS** — pick realistic, specific hex colors per part, and use **multiple shades** of
   each (see "Color" below). Flat single-color models look like toys.
5. **PLACEMENT** — size it to fill roughly **60–85%** of the build volume, rest it on `y = 0`,
   and center it horizontally on the volume's middle.

## Step 2 — Build bulk with primitives, then detail

- **Boxes** for trunks, limbs, walls, slabs, ground/base, blocky bodies.
- **Spheres** for heads, fruit, foliage clumps, rounded bodies, wheels (a flat sphere).
- **Stacked spheres of shrinking radius** make tapered/organic forms (a tree crown, a carrot, a
  flame, a teardrop). Stack them up the Y axis, each a little smaller and offset.
- **Overlapping primitives** fuse into one shape — overlap them generously so there are no gaps.
- **Single voxels** only for the small details that make the read: eyes, pupils, nostrils,
  seeds, freckles, buttons, rivets, keys, leaves' tips, text-like marks.

Order matters: lay the base shapes first, then paint details on top (later ops win).

## Technique library

- **Tapering** — to narrow a shape toward one end, stack spheres/boxes of decreasing size. For a
  cone/spike, place spheres of radius r, r-1, r-2 … climbing in Y.
- **Hollowing (shells, rooms, windows)** — a `box`/`sphere` is solid. To hollow it, first place
  the outer (filled) shape, then place a smaller inner shape **in the background color or carve
  it** by... you cannot subtract, so instead build the shell as 4–6 thin wall boxes:
  floor, ceiling, and four wall slabs each 1 voxel thick, leaving the interior empty. For a
  window/door, simply omit voxels there (don't fill that span).
- **Symmetry & mirroring** — most living things and vehicles are left-right symmetric about the
  center X plane. Build the left side, then emit the mirror of each op across `x = centerX`
  (e.g. an op at X becomes one at `2*centerX - X`). Eyes, ears, legs, arms, wheels come in
  mirrored pairs — never place just one.
- **Outlines & accents** — a darker shade of a part's color along its bottom/edges reads as
  shadow and gives the form depth. A lighter shade on top reads as a highlight.
- **Anti-blob check** — if your model is one sphere/box of one color, it is a blob. Add at least
  one contrasting part and one set of signature-detail voxels before you emit.

## Color — make it look real, not flat

- Pick **specific, realistic** colors, not pure primaries. Tree bark is `#6B4A2B`, not `#000000`;
  grass is `#5B8C3A`, not `#00FF00`; skin is `#E0AC8B`, not `#FFCC99` flat.
- Use **2–4 shades per part**: a base, a darker shade for shadow/underside, a lighter shade for
  the top/highlight. This single habit is what separates a convincing model from a toy.
- Respect the existing **palette** when one is given in `CURRENT SESSION` — prefer those colors
  if they fit, so the new geometry matches the user's chosen scheme. You may introduce new
  colors when the object needs them.
- Reuse colors across like parts (all leaves share a green ramp) for cohesion.

### A few reliable base colors

| thing        | base       | shadow     | highlight  |
|--------------|------------|------------|------------|
| wood/trunk   | `#6B4A2B`  | `#4E3620`  | `#8B5A2B`  |
| leaves/grass | `#5B8C3A`  | `#3E6B27`  | `#7DB04E`  |
| stone        | `#8A8A8A`  | `#5F5F5F`  | `#B0B0B0`  |
| water        | `#2E78C8`  | `#1E5AA0`  | `#5BA3E0`  |
| skin (light) | `#E0AC8B`  | `#C68A6A`  | `#F2C6A8`  |
| metal/steel  | `#9AA3AD`  | `#6E767F`  | `#C5CCD3`  |
| gold         | `#E3B23C`  | `#B8862A`  | `#F2D24B`  |
| fire/lava    | `#E03A2F`  | `#B02018`  | `#F2A33C`  |

Treat these as starting points; shift the hue to match the specific subject.

## Common failure modes (avoid these)

- **The gray blob** — no parts, one flat color. Always add parts + details + shading.
- **The look-alike** — building an apple when asked for a strawberry. Add the *distinguishing*
  features explicitly.
- **Floating model** — forgot `y = 0`. Sit it on the ground.
- **Off-center / clipped** — built around `(0,0,0)` instead of the volume center, so half is cut
  off. Always center using the dimensions in `CURRENT SESSION`.
- **Too small / too large** — a 4-voxel object in a 64³ volume, or a model that overflows and
  gets clipped. Aim for 60–85% of the volume.
- **One-of-a-pair** — a single eye, leg, or wheel. Mirror them.
