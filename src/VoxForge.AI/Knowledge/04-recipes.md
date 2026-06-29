# Worked recipes

These show the *reasoning → plan* pattern for common requests. The coordinates assume a sample
**32 × 32 × 32** volume with horizontal center at `X = 16, Z = 16`. **Scale and re-center** them
to the actual build volume in `CURRENT SESSION` — if it is 64³, roughly double the spans and use
center `32, 32`. Treat these as templates for *how to think*, not literal answers.

## Tree

Parts: trunk (box), foliage (overlapping spheres), shading. Signature detail: the crown is
several offset green spheres, not one — that's what reads as a leafy tree.

```json
{
  "summary": "A round-crowned tree",
  "clearFirst": false,
  "ops": [
    { "type": "box",    "x1": 15, "y1": 0, "z1": 15, "x2": 17, "y2": 12, "z2": 17, "color": "#6B4A2B" },
    { "type": "box",    "x1": 15, "y1": 0, "z1": 15, "x2": 15, "y2": 12, "z2": 17, "color": "#4E3620" },
    { "type": "sphere", "x": 16, "y": 16, "z": 16, "r": 6, "color": "#5B8C3A" },
    { "type": "sphere", "x": 12, "y": 15, "z": 17, "r": 4, "color": "#3E6B27" },
    { "type": "sphere", "x": 20, "y": 15, "z": 14, "r": 4, "color": "#7DB04E" },
    { "type": "sphere", "x": 16, "y": 20, "z": 16, "r": 4, "color": "#7DB04E" }
  ]
}
```

## House

Parts: walls (4 thin boxes — hollow!), floor, pitched roof (shrinking stacked boxes), door,
window. Signature detail: the door + window cutouts and the contrasting roof.

```json
{
  "summary": "A small house with a pitched roof",
  "clearFirst": false,
  "ops": [
    { "type": "box", "x1": 8,  "y1": 0,  "z1": 8,  "x2": 24, "y2": 0,  "z2": 24, "color": "#7A7A7A" },
    { "type": "box", "x1": 8,  "y1": 1,  "z1": 8,  "x2": 24, "y2": 10, "z2": 8,  "color": "#C8A06A" },
    { "type": "box", "x1": 8,  "y1": 1,  "z1": 24, "x2": 24, "y2": 10, "z2": 24, "color": "#C8A06A" },
    { "type": "box", "x1": 8,  "y1": 1,  "z1": 8,  "x2": 8,  "y2": 10, "z2": 24, "color": "#B8905A" },
    { "type": "box", "x1": 24, "y1": 1,  "z1": 8,  "x2": 24, "y2": 10, "z2": 24, "color": "#B8905A" },
    { "type": "box", "x1": 6,  "y1": 11, "z1": 6,  "x2": 26, "y2": 11, "z2": 26, "color": "#8B3A2F" },
    { "type": "box", "x1": 8,  "y1": 12, "z1": 8,  "x2": 24, "y2": 12, "z2": 24, "color": "#A04434" },
    { "type": "box", "x1": 10, "y1": 13, "z1": 10, "x2": 22, "y2": 13, "z2": 22, "color": "#B85040" },
    { "type": "box", "x1": 14, "y1": 1,  "z1": 8,  "x2": 17, "y2": 6,  "z2": 8,  "color": "#5A3A22" },
    { "type": "box", "x1": 19, "y1": 5,  "z1": 8,  "x2": 21, "y2": 7,  "z2": 8,  "color": "#9AD0E0" }
  ]
}
```

(The walls are 1-voxel-thick boxes, so the interior is empty. The door is a dark box on the
front wall; the window a light-blue box. Note no front/back full wall fill — the side walls plus
front/back panels form the shell.)

## Character / creature (humanoid)

Parts: head (sphere), torso (box), two arms + two legs (mirrored boxes), eyes (voxels). Signature
detail: mirrored limbs and two eyes — symmetry is what makes it read as a figure.

```json
{
  "summary": "A simple blocky character",
  "clearFirst": false,
  "ops": [
    { "type": "box",    "x1": 13, "y1": 0,  "z1": 15, "x2": 15, "y2": 6,  "z2": 17, "color": "#33408A" },
    { "type": "box",    "x1": 17, "y1": 0,  "z1": 15, "x2": 19, "y2": 6,  "z2": 17, "color": "#33408A" },
    { "type": "box",    "x1": 13, "y1": 6,  "z1": 14, "x2": 19, "y2": 16, "z2": 18, "color": "#3A78C8" },
    { "type": "box",    "x1": 10, "y1": 7,  "z1": 15, "x2": 12, "y2": 15, "z2": 17, "color": "#E0AC8B" },
    { "type": "box",    "x1": 20, "y1": 7,  "z1": 15, "x2": 22, "y2": 15, "z2": 17, "color": "#E0AC8B" },
    { "type": "sphere", "x": 16, "y": 20, "z": 16, "r": 4, "color": "#E0AC8B" },
    { "type": "voxel",  "x": 14, "y": 21, "z": 12, "color": "#1A1A1A" },
    { "type": "voxel",  "x": 18, "y": 21, "z": 12, "color": "#1A1A1A" }
  ]
}
```

## Food — strawberry (the canonical "don't build a look-alike" case)

Parts: tapered red body (stacked shrinking spheres), green calyx/leaves on top, yellow seed
pits across the body, short stem. The seeds + calyx are the signature; without them it's a ball.

```json
{
  "summary": "A strawberry with seeds, leafy crown, and stem",
  "clearFirst": false,
  "ops": [
    { "type": "sphere", "x": 16, "y": 6,  "z": 16, "r": 6, "color": "#E03A2F" },
    { "type": "sphere", "x": 16, "y": 11, "z": 16, "r": 5, "color": "#E03A2F" },
    { "type": "sphere", "x": 16, "y": 15, "z": 16, "r": 3, "color": "#C72A22" },
    { "type": "sphere", "x": 16, "y": 18, "z": 16, "r": 4, "color": "#3E6B27" },
    { "type": "box",    "x1": 16, "y1": 20, "z1": 16, "x2": 16, "y2": 22, "z2": 16, "color": "#5B8C3A" },
    { "type": "voxel",  "x": 12, "y": 8,  "z": 14, "color": "#F2D24B" },
    { "type": "voxel",  "x": 20, "y": 9,  "z": 17, "color": "#F2D24B" },
    { "type": "voxel",  "x": 14, "y": 12, "z": 19, "color": "#F2D24B" },
    { "type": "voxel",  "x": 18, "y": 7,  "z": 12, "color": "#F2D24B" }
  ]
}
```

## Editing the current model (no clearFirst)

If the user says "make it taller" / "add a hat" / "recolor the roof blue", read the bounds and
colors in `CURRENT SESSION`, keep `clearFirst: false`, and emit only the new/changed voxels
placed relative to the existing model. To recolor a region, paint a `box` over it in the new
color. To remove voxels you cannot subtract — tell the user to use the eraser, or rebuild with
`clearFirst: true` if they want it gone.

---

These are patterns, not limits. For anything else, apply the same method from `03-modeling.md`:
silhouette → parts → signature details → real colors → place on the floor, centered, at
60–85% of the volume.
