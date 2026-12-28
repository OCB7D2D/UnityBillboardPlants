using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OcbBillboardPlants
{

	// Converts the settings of the former `PlantPipeline` component
	public static class PipelineImporter
	{

		[MenuItem("Assets/Create/Billboard Plants from open scene")]
		private static void ImportScene()
		{
			var recipe = ScriptableObject.CreateInstance<PlantRecipe>();
			var folder = Convert(SceneManager.GetActiveScene(), recipe);
			if (recipe.Plants.Count == 0)
			{
				Debug.LogWarning("[BillboardPlants] No PlantPipeline components in the open scene");
				return;
			}
			var path = AssetDatabase.GenerateUniqueAssetPath($"Assets/{folder}.asset");
			recipe.OutputFolder = folder;
			AssetDatabase.CreateAsset(recipe, path);
			AssetDatabase.SaveAssets();
			Selection.activeObject = recipe;
		}

		// Add all components of the scene to the recipe,
		// returns the output folder of the first one
		public static string Convert(Scene scene, PlantRecipe recipe)
		{
			var folder = "";
			var components = scene.GetRootGameObjects()
				.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
				.Where(component => component != null && component.GetType().Name == "PlantPipeline");
			foreach (var component in components)
			{
				var source = new SerializedObject(component);
				float Float(string name) => source.FindProperty(name).floatValue;
				int Int(string name) => source.FindProperty(name).intValue;
				ValueRange Range(string name) => new ValueRange(Float(name + "Min"),
					Float(name + "Max"), Float(name + "Power"));
				if (folder == "") folder = source.FindProperty("OutputPath").stringValue;
				recipe.Plants.Add(new PlantEntry
				{
					Name = source.FindProperty("OutputName").stringValue,
					Input = (Texture2D)source.FindProperty("UncompressInput").objectReferenceValue,
					Settings = new PlantSettings
					{
						Red = Float("RedFactor"),
						Green = Float("GreenFactor"),
						Blue = Float("BlueFactor"),
						Gamma = Float("Brightness"),
						Highlights = Float("Lightness"),
						FoliageBrightness = Float("FoliageBrightness"),
						// Blurring n times is the same as a blur with a larger radius
						EdgeBlur = Int("BlurRadial") * Mathf.Sqrt(Int("BlurIterations")),
						Smoothing = Int("MedianFilter") / 2,
						Specular = Range("Specular"),
						Occlusion = Float("OcclusionStrength"),
						Translucency = Range("Translucency"),
						NormalStrength = Float("NormalStrength"),
						NormalRoundness = Float("NormalRoundness"),
					}
				});
			}
			recipe.Plants.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
			return folder;
		}

	}

}
