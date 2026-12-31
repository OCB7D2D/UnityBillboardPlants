using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace OcbBillboardPlants
{

	// Reads the inputs of a recipe and writes the created maps
	public static class PlantCreator
	{

		// Increase to create all textures again after changing the code
		const int Version = 2;

		// Size of grass textures in the game
		public const int Size = 512;

		public static string GetFolder(PlantRecipe recipe)
		{
			var folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(recipe));
			folder = Path.Combine(folder, recipe.OutputFolder ?? "").Replace('\\', '/');
			// Resolve `..` to get a path Unity knows
			var root = Path.GetFullPath(".").Replace('\\', '/').TrimEnd('/') + "/";
			var full = Path.GetFullPath(folder).Replace('\\', '/');
			return full.StartsWith(root) ? full.Substring(root.Length).TrimEnd('/') : folder;
		}

		public static string GetPath(PlantRecipe recipe, PlantEntry plant, string map) =>
			$"{GetFolder(recipe)}/{plant.OutputName}.{map}.png";

		private static IEnumerable<(string Name, ExtraMap Map)> ExtraMaps(PlantEntry plant)
		{
			yield return ("emission", plant.Emission);
			yield return ("colormask", plant.ColorMask);
			yield return ("flutter", plant.Flutter);
			yield return ("translucency", plant.Translucency);
		}

		// Names of all maps that are created for a plant
		public static List<string> GetMaps(PlantEntry plant)
		{
			var maps = new List<string> { "albedo", "aost", "normal" };
			maps.AddRange(ExtraMaps(plant).Where(extra =>
				extra.Map.Mode != MapMode.Off).Select(extra => extra.Name));
			return maps;
		}

		// Returns why the textures can't be created, or null
		public static string GetError(PlantRecipe recipe, PlantEntry plant)
		{
			if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(recipe)))
				return "The recipe must be saved as an asset";
			if (plant.Input == null) return "No input image";
			if (recipe.Plants.Count(other => string.Equals(other.OutputName,
				plant.OutputName, StringComparison.OrdinalIgnoreCase)) > 1)
				return $"More than one plant is named {plant.OutputName}";
			var sources = new List<Texture2D> { plant.Input };
			if (plant.AostSource == AostMode.Image && plant.Aost == null)
				return "No AOST image";
			foreach (var source in OwnMaps(plant))
			{
				if (source.width != plant.Input.width || source.height != plant.Input.height)
					return $"{source.name} must have the size of the input";
				sources.Add(source);
			}
			foreach (var (name, map) in ExtraMaps(plant))
			{
				if (map.Mode != MapMode.Painted) continue;
				if (map.Painted == null) return $"No painted image for {name}";
				if (map.Painted.width != plant.Input.width || map.Painted.height != plant.Input.height)
					return $"{map.Painted.name} must have the size of the input";
				sources.Add(map.Painted);
			}
			foreach (var source in sources)
			{
				if (!source.isReadable || GraphicsFormatIsCompressed(source))
					return $"{source.name} must be readable and uncompressed";
				var path = AssetDatabase.GetAssetPath(source);
				// Never overwrite any of the images we read from
				if (GetMaps(plant).Any(map => string.Equals(path, GetPath(recipe,
					plant, map), StringComparison.OrdinalIgnoreCase)))
					return $"{source.name} would be overwritten, change the name or folder";
			}
			return null;
		}

		private static bool GraphicsFormatIsCompressed(Texture2D texture) =>
			UnityEngine.Experimental.Rendering.GraphicsFormatUtility
				.IsCompressedFormat(texture.format);

		// Make all input and painted images readable for the creator
		public static void FixImportSettings(PlantEntry plant)
		{
			var sources = GetSources(plant);
			foreach (var source in sources)
			{
				var path = AssetDatabase.GetAssetPath(source);
				if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
				importer.isReadable = true;
				importer.textureCompression = TextureImporterCompression.Uncompressed;
				importer.crunchedCompression = false;
				importer.mipmapEnabled = false;
				importer.maxTextureSize = Mathf.Min(importer.maxTextureSize, Size);
				foreach (var platform in new[] { "Standalone", "Server", "WebGL" })
					importer.ClearPlatformTextureSettings(platform);
				importer.SaveAndReimport();
			}
		}

		// Assigned images that replace parts of the creation
		private static IEnumerable<Texture2D> OwnMaps(PlantEntry plant)
		{
			var maps = new List<Texture2D> { plant.Albedo, plant.Normal, plant.Height };
			if (plant.AostSource == AostMode.Image) maps.Add(plant.Aost);
			else if (plant.AostSource == AostMode.Channels)
				maps.AddRange(new[] { plant.Specular, plant.Occlusion });
			return maps.Where(map => map != null);
		}

		// All images a plant is created from
		private static IEnumerable<Texture2D> GetSources(PlantEntry plant) =>
			new[] { plant.Input }.Concat(OwnMaps(plant))
				.Concat(ExtraMaps(plant).Select(extra => extra.Map.Painted))
				.Where(source => source != null);

		public static bool IsOutdated(PlantRecipe recipe, PlantEntry plant) =>
			GetState(recipe, plant) != ReadState(recipe, plant);

		// Create all maps of a plant, returns false on errors
		public static bool Create(PlantRecipe recipe, PlantEntry plant)
		{
			var error = GetError(recipe, plant);
			if (error != null)
			{
				Debug.LogError($"[BillboardPlants] {plant.OutputName}: {error}", recipe);
				return false;
			}
			var timer = System.Diagnostics.Stopwatch.StartNew();
			var settings = plant.Settings;
			int w = plant.Input.width, h = plant.Input.height;
			var pixels = plant.Input.GetPixels32();
			// Continue the colors of the plant into transparent parts, so
			// neither edges nor smaller mips pick up any background color
			var filled = PlantMaps.FillTransparent(pixels, w, h);
			var median = PlantMaps.FilterMedian(filled, w, h, settings.Smoothing);
			var alpha = new float[w * h];
			for (int i = 0; i < alpha.Length; i++) alpha[i] = pixels[i].a / 255f;
			var albedo = plant.Albedo != null ? plant.Albedo.GetPixels32()
				: PlantMaps.CreateAlbedo(settings, pixels, filled, w, h);
			bool channels = plant.AostSource == AostMode.Channels;
			var aost = plant.AostSource == AostMode.Image ? plant.Aost.GetPixels32()
				: PlantMaps.CreateAOST(settings, median, alpha, w, h, Gray(plant.Height),
					channels ? Gray(plant.Specular) : null,
					channels ? Gray(plant.Occlusion) : null);
			var maps = new Dictionary<string, Color32[]> {
				{ "albedo", albedo }, { "aost", aost },
				{ "normal", plant.Normal == null ? PlantMaps.CreateNormal(settings, median, alpha, w, h)
					: PlantMaps.ConvertNormal(plant.Normal.GetPixels32(), alpha) } };
			foreach (var (name, map) in ExtraMaps(plant))
			{
				if (map.Mode == MapMode.Painted) maps[name] = map.Painted.GetPixels32();
				else if (map.Mode != MapMode.Create) continue;
				else if (map is EmissionMap emission) maps[name] = PlantMaps.CreateEmission(emission, albedo);
				else if (map is ColorMaskMap mask) maps[name] = PlantMaps.CreateColorMask(mask, filled);
				else if (map is FlutterMap flutter) maps[name] = PlantMaps.CreateFlutter(flutter, filled, alpha, w, h);
				else maps[name] = PlantMaps.CreateTranslucency(aost);
			}
			Directory.CreateDirectory(GetFolder(recipe));
			var created = new List<string>();
			foreach (var map in maps)
			{
				var path = GetPath(recipe, plant, map.Key);
				if (!File.Exists(path)) created.Add(map.Key);
				WriteTexture(path, map.Key, map.Value, w, h);
			}
			foreach (var map in maps.Keys)
			{
				var path = GetPath(recipe, plant, map);
				AssetDatabase.ImportAsset(path);
				// Keep changes made by the user for existing files
				if (created.Contains(map)) SetImportSettings(path, map);
			}
			var state = StatePath(recipe, plant);
			Directory.CreateDirectory(Path.GetDirectoryName(state));
			File.WriteAllText(state, GetState(recipe, plant));
			Debug.Log($"[BillboardPlants] Created textures of {plant.OutputName} in {timer.ElapsedMilliseconds}ms");
			return true;
		}

		// Values of a grayscale image, or null if there is none
		private static float[] Gray(Texture2D image) => image == null ? null
			: Array.ConvertAll(image.GetPixels32(), c => c.r / 255f);

		private static void WriteTexture(string path, string map, Color32[] pixels, int w, int h)
		{
			var texture = new Texture2D(w, h, map == "albedo" ?
				TextureFormat.RGBA32 : TextureFormat.RGB24, false);
			texture.SetPixels32(pixels);
			File.WriteAllBytes(path, texture.EncodeToPNG());
			UnityEngine.Object.DestroyImmediate(texture);
		}

		private static void SetImportSettings(string path, string map)
		{
			if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
			importer.textureType = map == "normal" ?
				TextureImporterType.NormalMap : TextureImporterType.Default;
			importer.sRGBTexture = map == "albedo" || map == "emission";
			importer.alphaIsTransparency = map == "albedo";
			importer.isReadable = true;
			importer.mipmapEnabled = false;
			importer.wrapMode = TextureWrapMode.Clamp;
			importer.filterMode = FilterMode.Trilinear;
			importer.anisoLevel = 8;
			importer.maxTextureSize = Size;
			importer.SaveAndReimport();
		}

		private static string StatePath(PlantRecipe recipe, PlantEntry plant) =>
			$"Library/BillboardPlants/{AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(recipe))}.{plant.OutputName}.txt";

		private static string ReadState(PlantRecipe recipe, PlantEntry plant)
		{
			var path = StatePath(recipe, plant);
			return File.Exists(path) ? File.ReadAllText(path) : null;
		}

		// Settings, inputs and created files. The files are included to
		// create them again if they are replaced or removed.
		private static string GetState(PlantRecipe recipe, PlantEntry plant)
		{
			var state = new StringBuilder($"{Version}\n{GetFolder(recipe)}\n");
			state.Append(JsonUtility.ToJson(plant) + "\n");
			foreach (var source in GetSources(plant))
				state.Append(AssetDatabase.GetAssetDependencyHash(
					AssetDatabase.GetAssetPath(source)) + "\n");
			using (var md5 = MD5.Create())
				foreach (var map in GetMaps(plant))
				{
					var path = GetPath(recipe, plant, map);
					state.Append(File.Exists(path) ? BitConverter.ToString(
						md5.ComputeHash(File.ReadAllBytes(path))) + "\n" : "missing\n");
				}
			return state.ToString();
		}

		private static string PropertyName(string map) =>
			map == "colormask" ? "ColorMask" : char.ToUpperInvariant(map[0]) + map.Substring(1);

		// Entries to copy into `painting.xml`
		public static string GetPaintingXml(PlantRecipe recipe)
		{
			var xml = new StringBuilder();
			var folder = GetFolder(recipe).ToLowerInvariant();
			foreach (var plant in recipe.Plants)
			{
				if (plant.Input == null) continue;
				var id = string.IsNullOrEmpty(plant.Id) ? plant.OutputName : plant.Id;
				xml.Append($"<grass id=\"{SecurityElement.Escape(id)}\">\n");
				var maps = new List<(string, string)> {
					("Diffuse", "albedo"), ("Normal", "normal"), ("AOST", "aost") };
				foreach (var (name, map) in ExtraMaps(plant))
					if (map.Mode != MapMode.Off) maps.Add((PropertyName(name), name));
				foreach (var (property, map) in maps)
					xml.Append($"\t<property name=\"{property}\" value=\"" + SecurityElement.Escape(
						$"{recipe.BundlePath}?{folder}/{plant.OutputName.ToLowerInvariant()}.{map}.png") + "\"/>\n");
				xml.Append("</grass>\n");
			}
			return xml.ToString();
		}

	}

}
