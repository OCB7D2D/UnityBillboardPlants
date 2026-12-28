# Getting started

## Input images

- One image per plant, seen from the side, with a transparent background
- The plant stands on the bottom of the image
- 512 × 512 pixels, as the game expects it

**Fix import settings** makes all images of the asset readable and
uncompressed, and limits them to 512 pixels.

## The asset

One asset holds a list of plants, each with its own settings. Use **Plant** to
select the one to change. **Copy settings** and **Paste settings** copy all
settings of a plant to another one.

| Option | Meaning |
| --- | --- |
| Output Folder | Where to store the textures, relative to the asset |
| Bundle Path | Bundle with the textures, only used for `painting.xml` |
| Auto Create | Create textures again shortly after a change |
| Name | Name of the created files, the input's name if empty |
| Id | Id of the grass in `painting.xml`, the name if empty |

## Created files

Each plant gets `name.albedo.png`, `name.aost.png` and `name.normal.png`. Their
import settings are set when they are created. Later changes of yours are kept.

No files are removed. Delete them yourself if you rename a plant or turn an
optional map off.

## Use them in a mod

The textures must be in an asset bundle, e.g. created with
[UnityAssetExporter](https://github.com/OCB7D2D/UnityAssetExporter). Then add
the entries from **Copy painting.xml entries** to `Config/painting.xml`:

```xml
<configs>
	<append xpath="/paints">
		<grass id="poppy">
			<property name="Diffuse" value="#@modfolder:Resources/Plants.unity3d?assets/textures/poppy.albedo.png"/>
			<property name="Normal" value="#@modfolder:Resources/Plants.unity3d?assets/textures/poppy.normal.png"/>
			<property name="AOST" value="#@modfolder:Resources/Plants.unity3d?assets/textures/poppy.aost.png"/>
		</grass>
	</append>
</configs>
```

Players need the
[OcbCustomTextures](https://github.com/OCB7D2D/OcbCustomTextures) core mod. Its
documentation explains how to add blocks that use these textures.

## Coming from the PlantPipeline script

Open a scene that uses the script, and select
**Assets > Create > Billboard Plants from open scene**. This creates an asset
with all plants and settings of the scene. It writes to the same folder as the
script did. Textures differ only by the new **Shape** option, set it to 0 to
get the same files as before.
