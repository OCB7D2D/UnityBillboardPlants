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
