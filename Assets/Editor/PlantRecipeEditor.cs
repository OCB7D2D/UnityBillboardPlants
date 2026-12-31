using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OcbBillboardPlants
{

	[CustomPropertyDrawer(typeof(ValueRange))]
	public class ValueRangeDrawer : PropertyDrawer
	{

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
			EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			var min = property.FindPropertyRelative("Min");
			var max = property.FindPropertyRelative("Max");
			var contrast = property.FindPropertyRelative("Contrast");
			position.height = EditorGUIUtility.singleLineHeight;
			var rect = EditorGUI.PrefixLabel(position, label);
			var indent = EditorGUI.indentLevel;
			EditorGUI.indentLevel = 0;
			float low = min.floatValue, high = max.floatValue;
			var left = new Rect(rect.x, rect.y, 45, rect.height);
			var right = new Rect(rect.xMax - 45, rect.y, 45, rect.height);
			EditorGUI.BeginChangeCheck();
			low = EditorGUI.FloatField(left, low);
			high = EditorGUI.FloatField(right, high);
			EditorGUI.MinMaxSlider(new Rect(left.xMax + 5, rect.y,
				rect.width - 100, rect.height), ref low, ref high, 0f, 1f);
			if (EditorGUI.EndChangeCheck())
			{
				min.floatValue = Mathf.Clamp01(low);
				max.floatValue = Mathf.Clamp01(high);
			}
			EditorGUI.indentLevel = indent;
			position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
			EditorGUI.indentLevel++;
			EditorGUI.Slider(position, contrast, 0.1f, 8f, new GUIContent("Contrast",
				"Higher values limit it to the brightest parts"));
			EditorGUI.indentLevel--;
		}

	}

	[CustomEditor(typeof(PlantRecipe))]
	public class PlantRecipeEditor : Editor
	{

		// Wait until the user stops changing values
		const double Delay = 2.5;

		private int selected = 0;
		private double createAt = double.MaxValue;
		private static string copied = null;

		private PlantRecipe Recipe => (PlantRecipe)target;

		private void OnEnable() => EditorApplication.update += Waiter;

		private void OnDisable()
		{
			EditorApplication.update -= Waiter;
			// Don't lose changes made just before leaving
			if (createAt == double.MaxValue) return;
			var recipe = Recipe;
			EditorApplication.delayCall += () => CreateOutdated(recipe);
		}

		private void Waiter()
		{
			if (EditorApplication.timeSinceStartup < createAt) return;
			createAt = double.MaxValue;
			CreateOutdated(Recipe);
			Repaint();
		}

		private static void CreateOutdated(PlantRecipe recipe)
		{
			if (recipe == null) return;
			CreateAll(recipe, recipe.Plants.Where(plant => PlantCreator.GetError(recipe, plant) == null
				&& PlantCreator.IsOutdated(recipe, plant)).ToList());
		}

		private static void CreateAll(PlantRecipe recipe, List<PlantEntry> plants)
		{
			try
			{
				for (int i = 0; i < plants.Count; i++)
				{
					EditorUtility.DisplayProgressBar("Creating plant textures",
						plants[i].OutputName, (float)i / plants.Count);
					PlantCreator.Create(recipe, plants[i]);
				}
			}
			finally
			{
				EditorUtility.ClearProgressBar();
			}
		}

		public override void OnInspectorGUI()
		{
			serializedObject.Update();
			EditorGUI.BeginChangeCheck();
			EditorGUILayout.PropertyField(serializedObject.FindProperty("OutputFolder"));
			EditorGUILayout.PropertyField(serializedObject.FindProperty("BundlePath"));
			EditorGUILayout.PropertyField(serializedObject.FindProperty("AutoCreate"));
			var changed = EditorGUI.EndChangeCheck();

			EditorGUILayout.Space();
			DrawDropArea();

			var plants = serializedObject.FindProperty("Plants");
			if (plants.arraySize > 0)
			{
				selected = Mathf.Clamp(selected, 0, plants.arraySize - 1);
				var names = Recipe.Plants.Select((plant, i) => $"{i + 1}: {plant.OutputName}").ToArray();
				selected = EditorGUILayout.Popup("Plant", selected, names);
				EditorGUI.BeginChangeCheck();
				DrawPlant(plants.GetArrayElementAtIndex(selected));
				changed |= EditorGUI.EndChangeCheck();
			}

			changed |= serializedObject.ApplyModifiedProperties();
			// Also create textures again after undo or redo
			changed |= Event.current.commandName == "UndoRedoPerformed";
			if (changed && Recipe.AutoCreate)
				createAt = EditorApplication.timeSinceStartup + Delay;

			if (Recipe.Plants.Count > 0) DrawActions(Recipe.Plants[selected]);
		}

		private void DrawPlant(SerializedProperty plant)
		{
			EditorGUILayout.PropertyField(plant.FindPropertyRelative("Input"));
			EditorGUILayout.PropertyField(plant.FindPropertyRelative("Name"));
			EditorGUILayout.PropertyField(plant.FindPropertyRelative("Id"));
			EditorGUILayout.PropertyField(plant.FindPropertyRelative("Albedo"));
			EditorGUILayout.PropertyField(plant.FindPropertyRelative("Normal"));
			EditorGUILayout.PropertyField(plant.FindPropertyRelative("Height"));
			var source = plant.FindPropertyRelative("AostSource");
			EditorGUILayout.PropertyField(source, new GUIContent("AOST Source"));
			EditorGUI.indentLevel++;
			if (source.enumValueIndex == (int)AostMode.Image)
				EditorGUILayout.PropertyField(plant.FindPropertyRelative("Aost"), new GUIContent("AOST"));
			else if (source.enumValueIndex == (int)AostMode.Channels)
			{
				EditorGUILayout.PropertyField(plant.FindPropertyRelative("Specular"));
				EditorGUILayout.PropertyField(plant.FindPropertyRelative("Occlusion"));
			}
			EditorGUI.indentLevel--;
			var settings = plant.FindPropertyRelative("Settings");
			var end = settings.GetEndProperty();
			for (var child = settings.Copy(); child.NextVisible(child.propertyPath == settings.propertyPath)
				&& !SerializedProperty.EqualContents(child, end);)
				EditorGUILayout.PropertyField(child, true);
			EditorGUILayout.Space();
			EditorGUILayout.LabelField("Optional maps", EditorStyles.boldLabel);
			foreach (var name in new[] { "Emission", "ColorMask", "Flutter", "Translucency" })
				DrawExtraMap(plant.FindPropertyRelative(name));
		}

		// Only show the options that are used by the selected mode
		private static void DrawExtraMap(SerializedProperty map)
		{
			var mode = map.FindPropertyRelative("Mode");
			EditorGUILayout.PropertyField(mode, new GUIContent(map.displayName));
			if (mode.enumValueIndex == (int)MapMode.Off) return;
			EditorGUI.indentLevel++;
			if (mode.enumValueIndex == (int)MapMode.Painted)
				EditorGUILayout.PropertyField(map.FindPropertyRelative("Painted"));
			else
			{
				var end = map.GetEndProperty();
				for (var child = map.Copy(); child.NextVisible(child.propertyPath == map.propertyPath)
					&& !SerializedProperty.EqualContents(child, end);)
					if (child.name != "Mode" && child.name != "Painted")
						EditorGUILayout.PropertyField(child, true);
			}
			EditorGUI.indentLevel--;
		}

		private void DrawActions(PlantEntry plant)
		{
			var error = PlantCreator.GetError(Recipe, plant);
			if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
			else if (plant.Input.width != PlantCreator.Size || plant.Input.height != PlantCreator.Size)
				EditorGUILayout.HelpBox($"The game expects images of {PlantCreator.Size} x "
					+ $"{PlantCreator.Size} pixels", MessageType.Info);

			using (new EditorGUILayout.HorizontalScope())
			{
				using (new EditorGUI.DisabledScope(error != null))
					if (GUILayout.Button("Create")) PlantCreator.Create(Recipe, plant);
				if (GUILayout.Button("Create all")) CreateAll(Recipe, Recipe.Plants);
				if (GUILayout.Button("Fix import settings")) Recipe.Plants
					.ForEach(PlantCreator.FixImportSettings);
			}
			using (new EditorGUILayout.HorizontalScope())
			{
				if (GUILayout.Button("Copy settings"))
					copied = JsonUtility.ToJson(plant.Settings);
				using (new EditorGUI.DisabledScope(copied == null))
					if (GUILayout.Button("Paste settings"))
					{
						Undo.RecordObject(Recipe, "Paste plant settings");
						JsonUtility.FromJsonOverwrite(copied, plant.Settings);
						Changed();
					}
				if (GUILayout.Button("Remove plant"))
				{
					Undo.RecordObject(Recipe, "Remove plant");
					Recipe.Plants.Remove(plant);
					Changed();
					GUIUtility.ExitGUI();
				}
			}
			if (GUILayout.Button("Copy painting.xml entries"))
				EditorGUIUtility.systemCopyBuffer = PlantCreator.GetPaintingXml(Recipe);
			if (error == null) DrawPreview(plant);
		}

		private void Changed()
		{
			EditorUtility.SetDirty(Recipe);
			if (Recipe.AutoCreate) createAt = EditorApplication.timeSinceStartup + Delay;
		}

		private void DrawPreview(PlantEntry plant)
		{
			var maps = PlantCreator.GetMaps(plant);
			float size = (EditorGUIUtility.currentViewWidth - 40) / 3;
			for (int i = 0; i < maps.Count; i += 3)
			{
				var row = GUILayoutUtility.GetRect(size * 3, size + EditorGUIUtility.singleLineHeight);
				for (int n = 0; n < 3 && i + n < maps.Count; n++)
				{
					var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(
						PlantCreator.GetPath(Recipe, plant, maps[i + n]));
					var rect = new Rect(row.x + n * size, row.y, size - 4, size - 4);
					if (texture != null && maps[i + n] == "albedo")
						EditorGUI.DrawTextureTransparent(rect, texture, ScaleMode.ScaleToFit);
					else if (texture != null) EditorGUI.DrawPreviewTexture(rect, texture,
						null, ScaleMode.ScaleToFit);
					rect.y += rect.height;
					rect.height = EditorGUIUtility.singleLineHeight;
					EditorGUI.LabelField(rect, maps[i + n], EditorStyles.miniLabel);
				}
			}
		}

		private void DrawDropArea()
		{
			var rect = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));
			GUI.Box(rect, "Drop plant images or folders here", EditorStyles.helpBox);
			var current = Event.current;
			if (!rect.Contains(current.mousePosition)) return;
			if (current.type != EventType.DragUpdated && current.type != EventType.DragPerform) return;
			DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
			if (current.type == EventType.DragPerform)
			{
				DragAndDrop.AcceptDrag();
				Undo.RecordObject(Recipe, "Add plants");
				selected = Recipe.Plants.Count;
				AddPlants(Recipe, DragAndDrop.objectReferences
					.Select(AssetDatabase.GetAssetPath));
				serializedObject.Update();
				Changed();
			}
			current.Use();
		}

		// Names of painted maps, e.g. `poppy.emission.png` next to `poppy.png`
		static readonly string[] Suffixes = { "emission", "colormask", "flutter", "translucency" };
		static readonly string[] Created = { "albedo", "aost", "normal", "height",
			"specular", "occlusion" };

		public static void AddPlants(PlantRecipe recipe, IEnumerable<string> paths)
		{
			var files = paths.Where(path => !string.IsNullOrEmpty(path)).SelectMany(path =>
				AssetDatabase.IsValidFolder(path) ? AssetDatabase.FindAssets("t:Texture2D",
					new[] { path }).Select(AssetDatabase.GUIDToAssetPath)
				: new[] { path }).Distinct().OrderBy(path => path);
			foreach (var file in files)
			{
				var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
				if (texture == null || recipe.Plants.Any(plant => plant.Input == texture)) continue;
				var suffix = Path.GetExtension(texture.name).TrimStart('.').ToLowerInvariant();
				if (Suffixes.Contains(suffix) || Created.Contains(suffix)) continue;
				var plant = new PlantEntry { Input = texture };
				var stem = file.Substring(0, file.Length - Path.GetExtension(file).Length);
				var maps = new ExtraMap[] { plant.Emission, plant.ColorMask, plant.Flutter, plant.Translucency };
				// Files in the output folder were created before, not provided
				if (Path.GetDirectoryName(file).Replace('\\', '/') != PlantCreator.GetFolder(recipe))
				{
					Texture2D Find(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(
						$"{stem}.{name}{Path.GetExtension(file)}");
					plant.Albedo = Find("albedo");
					plant.Aost = Find("aost");
					plant.Normal = Find("normal");
					plant.Height = Find("height");
					plant.Specular = Find("specular");
					plant.Occlusion = Find("occlusion");
					if (plant.Aost != null) plant.AostSource = AostMode.Image;
					else if (plant.Specular != null || plant.Occlusion != null)
						plant.AostSource = AostMode.Channels;
				}
				for (int i = 0; i < maps.Length; i++)
				{
					maps[i].Painted = AssetDatabase.LoadAssetAtPath<Texture2D>(
						$"{stem}.{Suffixes[i]}{Path.GetExtension(file)}");
					if (maps[i].Painted != null) maps[i].Mode = MapMode.Painted;
				}
				recipe.Plants.Add(plant);
			}
			EditorUtility.SetDirty(recipe);
		}

	}

}
