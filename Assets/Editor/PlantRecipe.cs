using System;
using System.Collections.Generic;
using UnityEngine;

namespace OcbBillboardPlants
{

	// List of plants to create textures for
	[CreateAssetMenu(fileName = "Plants", menuName = "Billboard Plants", order = 2)]
	public class PlantRecipe : ScriptableObject
	{

		[Tooltip("Where to store the textures, relative to this asset")]
		public string OutputFolder = "Textures";

		[Tooltip("Create textures again shortly after a setting was changed")]
		public bool AutoCreate = true;

		[Tooltip("Bundle that will contain the textures, only used for painting.xml")]
		public string BundlePath = "#@modfolder:Resources/Plants.unity3d";

		public List<PlantEntry> Plants = new List<PlantEntry>();

	}

	public enum MapMode
	{
		Off,
		// Created from the input image
		Create,
		// Taken from an image you painted yourself
		Painted
	}

	public enum AostMode
	{
		// Created from the input image
		Create,
		// One finished image
		Image,
		// Own images for some of the channels
		Channels
	}

	[Serializable]
	public class PlantEntry
	{

		[Tooltip("Name of the created files, or empty for the name of the input")]
		public string Name = "";

		[Tooltip("Id of the grass in painting.xml, or empty for the name")]
		public string Id = "";

		[Tooltip("Image of the plant with a transparent background")]
		public Texture2D Input;

		[Tooltip("Albedo to use instead of the one created from the input")]
		public Texture2D Albedo;

		[Tooltip("Normal map to use instead of the one created from the input")]
		public Texture2D Normal;

		[Tooltip("Height of the parts, near is bright, used for the occlusion")]
		public Texture2D Height;

		[Tooltip("Where the AOST map comes from")]
		public AostMode AostSource = AostMode.Create;

		[Tooltip("Only used if the AOST source is `Image`")]
		public Texture2D Aost;

		[Tooltip("Grayscale image for AOST red, or empty to create it")]
		public Texture2D Specular;

		[Tooltip("Grayscale image for AOST green, or empty to create it")]
		public Texture2D Occlusion;

		public PlantSettings Settings = new PlantSettings();

		public EmissionMap Emission = new EmissionMap();
		public ColorMaskMap ColorMask = new ColorMaskMap();
		public FlutterMap Flutter = new FlutterMap();
		public ExtraMap Translucency = new ExtraMap();

		public string OutputName => !string.IsNullOrEmpty(Name) ? Name
			: Input != null ? Input.name : "";

	}

	// Maps a property of the colors into a range of values
	[Serializable]
	public struct ValueRange
	{
		public float Min;
		public float Max;
		// Higher values limit it to the brightest parts
		public float Contrast;

		public ValueRange(float min, float max, float contrast)
		{
			Min = min;
			Max = max;
			Contrast = contrast;
		}
	}

	[Serializable]
	public class PlantSettings
	{

		[Header("Colors")]

		[Range(0f, 2f)]
		public float Red = 1f;

		[Range(0f, 2f)]
		public float Green = 1f;

		[Range(0f, 2f)]
		public float Blue = 1f;

		[Range(0f, 2f)]
		[Tooltip("Higher values darken the dark and middle tones")]
		public float Gamma = 1f;

		[Range(0f, 2f)]
		[Tooltip("Higher values brighten the middle and light tones")]
		public float Highlights = 1f;

		[Range(0f, 2f)]
		[Tooltip("Only for green parts, blossoms and fruits keep their colors")]
		public float FoliageBrightness = 1f;

		[Range(0f, 32f)]
		[Tooltip("How far colors of the plant are blurred into its soft edges")]
		public float EdgeBlur = 3f;

		[Header("Specular, occlusion and translucency (AOST)")]

		[Range(0, 16)]
		[Tooltip("Removes noise from the input for the normal and AOST maps")]
		public int Smoothing = 2;

		[Tooltip("Value of the darkest and brightest parts (AOST red)")]
		public ValueRange Specular = new ValueRange(0.05f, 0.45f, 1.25f);

		[Range(0f, 1f)]
		[Tooltip("Darkens cavities and dense parts near the ground (AOST green)")]
		public float Occlusion = 0.6f;

		[Tooltip("Value of the darkest and brightest parts (AOST blue)")]
		public ValueRange Translucency = new ValueRange(0.05f, 0.45f, 1.25f);

		[Header("Normal map")]

		[Range(0f, 8f)]
		public float NormalStrength = 1.25f;

		[Range(0f, 4f)]
		[Tooltip("Rounds the borders of leaves and stems")]
		public float NormalRoundness = 1f;

		[Range(0f, 2f)]
		[Tooltip("Rounds stems and leaves according to their outline")]
		public float Shape = 1f;

	}

	[Serializable]
	public class ExtraMap
	{
		public MapMode Mode = MapMode.Off;
		[Tooltip("Only used if the mode is `Painted`")]
		public Texture2D Painted;
	}

	[Serializable]
	public class EmissionMap : ExtraMap
	{
		[ColorUsage(false)]
		[Tooltip("Parts with a similar color will glow")]
		public Color GlowColor = new Color(0.2f, 0.4f, 1f);

		[Range(0.01f, 0.5f)]
		[Tooltip("How much the hue may differ from the color")]
		public float HueRange = 0.08f;

		[Range(0f, 1f)]
		[Tooltip("Greyish parts below this saturation don't glow")]
		public float MinSaturation = 0.35f;

		[Range(0f, 1f)]
		[Tooltip("Dark parts below this brightness don't glow")]
		public float MinBrightness = 0.3f;

		[Range(0f, 2f)]
		public float Intensity = 1f;
	}

	[Serializable]
	public class ColorMaskMap : ExtraMap
	{
		[Range(0f, 1f)]
		[Tooltip("Parts that are not green and above this saturation are masked")]
		public float MinSaturation = 0.25f;
	}

	[Serializable]
	public class FlutterMap : ExtraMap
	{
		[Range(0f, 1f)]
		public float Strength = 1f;

		[Range(0.25f, 4f)]
		[Tooltip("Higher values limit the movement to the top of the plant")]
		public float Height = 1f;

		[Range(0.005f, 0.1f)]
		[Tooltip("Thinner parts count as stems, relative to the image width")]
		public float LeafWidth = 0.02f;
	}

}
