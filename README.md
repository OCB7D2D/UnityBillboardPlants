# UnityBillboardPlants

Unity package to create the textures of 7D2D grass and plants. Paint one image
of a plant with a transparent background, and the package creates the albedo,
normal and AOST map for it. It can also create maps for glowing and other
effects.

![Inspector with the flowers of the sample](.images/inspector.png)

## Install

Add the Git URL using the Unity Package Manager, or add it to
`Packages/manifest.json`:

```json
{
  "dependencies": {
    "ch.ocbnet.billboardplants": "https://github.com/OCB7D2D/UnityBillboardPlants.git#upm@master"
  }
}
```

## Quick start

1. Create an asset via **Assets > Create > Billboard Plants**.
2. Drop your plant images, or a folder with them, on the field at the top.
3. Click **Fix import settings**, then **Create all**.
4. Click **Copy painting.xml entries** and paste them into your mod.

Textures are created again shortly after you change a setting.

The package includes the plants of OCB with all their settings. Import them
from **Package Manager > OCB Unity Billboard Plants > Samples**, to use them as
a starting point for your own plants.

## Documentation

- [Getting started](Docs/getting-started.md): input images, files and how to use
  them in a mod
- [Settings](Docs/settings.md): what every option does
- [Optional maps](Docs/optional-maps.md): emission, color mask, flutter and
  translucency

## Changelog

### Unreleased

- Take the albedo, AOST and normal map of a plant from own images, or its
  specular and occlusion channels, and occlusion from a height image

### Version 1.0.0

- Initial version
