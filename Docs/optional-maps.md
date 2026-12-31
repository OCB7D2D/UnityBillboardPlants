# Optional maps

All are off by default. Each can be **Created** from the input, or **Painted**
by you. A painted image must have the size of the input. If you drop `poppy.png`
with a `poppy.emission.png` next to it, the latter is used automatically. The
same works for the other maps.

| Map | Meaning | Used by the core mod |
| --- | --- | --- |
| Emission | Color of the glow | Version 1.1.0 and later |
| Color Mask | Parts that keep their color | Version 1.1.0 and later |
| Flutter | How much a part flutters in the wind | Version 1.1.0 and later |
| Translucency | How much light shines through | Version 1.1.0 and later |

All need OcbPrettyGrass 0.8.0 or later. Without a translucency map the blue
channel of AOST is used, so only paint one if it should differ.

## Normal and height sources

The normal and AOST maps are created from the colors of the input, which mostly
shows edges and veins. Better sources can be assigned to a plant:

- **Normal**: a plain normal map (OpenGL, Y up). It is converted into the format
  of the game and used instead of the created one. Normal Strength, Normal
  Roundness and Shape have no effect then.
- **Height**: a grayscale image, near parts bright. Occlusion is then taken from
  the depth of the parts instead of their brightness. The average stays the
  same, so the plant does not get darker.

Such maps can be made with AI models like Marigold. `poppy.normal.png` and
`poppy.height.png` next to `poppy.png` are used automatically when dropped.

## Own albedo and AOST

Every map can be your own. An assigned **Albedo** is used as it is, and the
color settings have no effect then. **AOST Source** sets where the AOST map
comes from:

- **Create**: all channels are created from the input (default).
- **Image**: one finished AOST image, used as it is.
- **Channels**: grayscale images for **Specular** (red) and **Occlusion**
  (green). An empty one is created. An own occlusion also darkens a created
  specular and translucency. For own translucency use the Translucency map
  above.

The input is still needed, the other maps are created from it. Files like
`poppy.albedo.png`, `poppy.aost.png`, `poppy.specular.png` and
`poppy.occlusion.png` next to `poppy.png` are used automatically when dropped,
unless they are in the output folder.

## Emission

Parts with a color similar to **Glow Color** will glow. Pick the color from the
albedo preview, it should be a saturated one. **Hue Range** sets how much the
hue may differ. **Min Saturation** and **Min Brightness** exclude greyish and
dark parts.

`painting.xml` entries include the `Emission` property. Plants only glow with
OcbCustomTextures 1.1.0 and OcbPrettyGrass 0.8.0 or later. To change the glow
over the day, add `<glow>` curves, as described in the documentation of
[OcbCustomTextures](https://github.com/OCB7D2D/OcbCustomTextures).

## Color mask

White parts are blossoms and fruits: saturated colors without the hue of leaves.
They keep their color despite the grass color variation. Dry or yellow plants may
be masked completely, raise **Min Saturation** or paint the mask then.

## Flutter

White parts move the most: leaves and blossoms near the top. Stems and lower
parts barely move. **Height** limits it to the top. Parts thinner than **Leaf
Width** count as stems.

## Translucency

A grayscale copy of the blue channel of the AOST map.
