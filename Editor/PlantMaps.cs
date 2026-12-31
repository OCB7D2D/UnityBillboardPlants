using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace OcbBillboardPlants
{

	// Image processing to create the maps of a plant. All pixel arrays
	// start at the bottom left, as returned by `Texture2D.GetPixels32`.
	public static class PlantMaps
	{

		public static Color32[] CreateAlbedo(PlantSettings s, Color32[] pixels, Color32[] filled, int w, int h)
		{
			var result = new Color32[pixels.Length];
			var edges = filled;
			if (s.EdgeBlur > 0) edges = FromChannels(
				Array.ConvertAll(ToChannels(filled), channel => Blur(channel, w, h, s.EdgeBlur)));
			// Same function for all pixels, so only calculate it once per value
			byte[] red = ColorTable(s, s.Red), green = ColorTable(s, s.Green), blue = ColorTable(s, s.Blue);
			for (int i = 0; i < pixels.Length; i++)
			{
				var color = ScaleFoliage(s.FoliageBrightness, Color32.Lerp(edges[i], filled[i], pixels[i].a / 255f));
				result[i] = new Color32(red[color.r], green[color.g], blue[color.b], pixels[i].a);
			}
			return result;
		}

		// Leaves have more green than blue and not much more red than green
		private static Color32 ScaleFoliage(float brightness, Color32 c)
		{
			if (brightness == 1f || c.g <= c.b) return c;
			float scale = Mathf.Lerp(1f, brightness, Foliage(c)) / 255f;
			return new Color32(ToByte(c.r * scale), ToByte(c.g * scale), ToByte(c.b * scale), c.a);
		}

		private static byte[] ColorTable(PlantSettings s, float factor)
		{
			var table = new byte[256];
			for (int i = 0; i < table.Length; i++)
			{
				float value = Mathf.Pow(Mathf.Clamp01(i * factor / 255f), s.Gamma);
				table[i] = ToByte(1f - Mathf.Pow(1f - value, s.Highlights));
			}
			return table;
		}

		// Red is specular, green is occlusion and blue is translucency/smoothness
		public static Color32[] CreateAOST(PlantSettings settings,
			Color32[] median, float[] alpha, int w, int h, float[] height = null,
			float[] ownSpecular = null, float[] ownOcclusion = null)
		{
			int size = w * h;
			var result = new Color32[size];
			var specular = new float[size];
			var translucency = new float[size];
			for (int i = 0; i < size; i++)
			{
				Color c = median[i];
				specular[i] = c.r * 0.45f + c.g * 0.2f + c.b * 0.35f;
				translucency[i] = Mathf.Max(c.r, c.b) * 0.25f + c.g * 0.75f;
			}
			var occlusion = ownOcclusion;
			if (occlusion == null)
			{
				occlusion = CreateOcclusion(settings.Occlusion, median, alpha, w, h);
				if (height != null) occlusion = DepthOcclusion(
					settings.Occlusion, height, occlusion, alpha, w, h);
			}
			Normalize(specular, alpha);
			Normalize(translucency, alpha);
			for (int i = 0; i < size; i++)
			{
				float s = Mathf.Pow(specular[i], settings.Specular.Contrast) * occlusion[i];
				float t = Mathf.Pow(translucency[i], settings.Translucency.Contrast) * occlusion[i];
				result[i] = new Color32(
					ToByte(ownSpecular != null ? ownSpecular[i] : Mathf.Lerp(
						settings.Specular.Min, settings.Specular.Max, s)), ToByte(occlusion[i]),
					ToByte(Mathf.Lerp(settings.Translucency.Min, settings.Translucency.Max, t)), 255);
			}
			return result;
		}

		private static float[] CreateOcclusion(float strength, Color32[] median, float[] alpha, int w, int h)
		{
			var result = new float[w * h];
			var height = Luminance(median);
			var around = Blur(height, w, h, w / 64f);
			var density = Blur(alpha, w, h, w / 40f);
			GetExtent(alpha, w, out int bottom, out int top);
			for (int i = 0; i < result.Length; i++)
			{
				// Parts that are darker than their surrounding are deeper
				float cavity = Mathf.Clamp01((around[i] - height[i]) * 4f);
				// Little light reaches the lower part of dense plants
				float ground = Mathf.Clamp01(1f - (i / w - bottom) / (0.5f * Mathf.Max(1, top - bottom)));
				result[i] = (1f - strength * cavity) * (1f -
					strength * ground * Mathf.Clamp01(density[i] * 1.5f));
			}
			return result;
		}

		// Same as above, but with the known depth of the parts. Keeps the
		// average of the other occlusion, so the plant stays as bright.
		private static float[] DepthOcclusion(float strength,
			float[] height, float[] flat, float[] alpha, int w, int h)
		{
			int size = w * h;
			var mask = Array.ConvertAll(alpha, a => a >= 0.5f ? 1f : 0f);
			var inside = new float[size];
			for (int i = 0; i < size; i++) inside[i] = height[i] * mask[i];
			// Average around each pixel, without the empty parts
			var around = Blur(inside, w, h, w / 32f);
			var covered = Blur(mask, w, h, w / 32f);
			var density = Blur(alpha, w, h, w / 40f);
			var range = (float[])height.Clone();
			Normalize(range, alpha);
			GetExtent(alpha, w, out int bottom, out int top);
			var result = new float[size];
			double total = 0, wanted = 0;
			for (int i = 0; i < size; i++)
			{
				// Parts behind their surrounding and far back get less light
				float cavity = Mathf.Clamp01((around[i] / Mathf.Max(covered[i], 1e-4f) - height[i]) * 4f);
				float ground = Mathf.Clamp01(1f - (i / w - bottom) / (0.5f * Mathf.Max(1, top - bottom)));
				result[i] = (1f - strength * cavity) * (1f - 0.6f * strength * (1f - range[i]))
					* (1f - strength * ground * Mathf.Clamp01(density[i] * 1.5f));
				total += result[i] * mask[i];
				wanted += flat[i] * mask[i];
			}
			float scale = total > 0 ? (float)(wanted / total) : 1f;
			for (int i = 0; i < size; i++)
				result[i] = mask[i] > 0f ? Mathf.Clamp01(result[i] * scale) : flat[i];
			return result;
		}

		// A plain normal map (OpenGL, Y up) into the format of the game
		public static Color32[] ConvertNormal(Color32[] normals, float[] alpha)
		{
			var result = new Color32[normals.Length];
			for (int i = 0; i < normals.Length; i++)
			{
				var normal = alpha[i] > 0f ? new Vector3(normals[i].r / 127.5f - 1f,
					normals[i].g / 127.5f - 1f, normals[i].b / 127.5f - 1f).normalized : Vector3.forward;
				result[i] = Encode(normal);
			}
			return result;
		}

		// The grass textures of the game have a gamma encoded green channel
		private static Color32 Encode(Vector3 normal) => new Color32(ToByte(normal.x * 0.5f + 0.5f),
			ToByte(Mathf.Pow(Mathf.Clamp01(normal.y * 0.5f + 0.5f), 1f / 2.2f)),
			ToByte(normal.z * 0.5f + 0.5f), 255);

		public static Color32[] CreateNormal(PlantSettings s, Color32[] median, float[] alpha, int w, int h)
		{
			var result = new Color32[w * h];
			// Combine fine details with larger shapes and round borders
			var height = Luminance(median);
			var shapes = Blur(height, w, h, w / 128f);
			var borders = Blur(alpha, w, h, w / 170f);
			for (int i = 0; i < height.Length; i++)
				height[i] += shapes[i] + borders[i] * s.NormalRoundness;
			var round = s.Shape > 0f ? RoundShape(alpha, w, h) : new float[w * h];
			Parallel.For(0, h, y =>
			{
				int row = y * w, below = Mathf.Max(0, y - 1) * w, above = Mathf.Min(h - 1, y + 1) * w;
				for (int x = 0; x < w; x++)
				{
					int left = Mathf.Max(0, x - 1), right = Mathf.Min(w - 1, x + 1);
					float dx = (height[below + left] - height[below + right]) * 0.25f
						+ (height[row + left] - height[row + right]) * 0.5f
						+ (height[above + left] - height[above + right]) * 0.25f;
					float dy = (height[below + left] - height[above + left]) * 0.25f
						+ (height[below + x] - height[above + x]) * 0.5f
						+ (height[below + right] - height[above + right]) * 0.25f;
					// Slopes of the outline based shape, limited for sharp ridges
					float sx = Mathf.Clamp((round[row + left] - round[row + right]) * 0.5f, -1f, 1f);
					float sy = Mathf.Clamp((round[below + x] - round[above + x]) * 0.5f, -1f, 1f);
					var normal = new Vector3(dx * s.NormalStrength + sx * s.Shape * 0.7f,
						dy * s.NormalStrength + sy * s.Shape * 0.7f, 1f).normalized;
					result[row + x] = Encode(normal);
				}
			});
			return result;
		}

		// How much a color looks like the green of leaves (0 to 1)
		private static float Foliage(Color32 c)
		{
			if (c.g <= c.b) return 0f;
			return Mathf.Clamp01(2.5f * (c.g - c.b) / c.g)
				* Mathf.InverseLerp(0.7f, 0.9f, c.g / Mathf.Max(1f, c.r));
		}

		// Blossoms and fruits: saturated parts that don't have the hue of leaves
		private static float Blossom(Color32 c, float minSaturation)
		{
			Color.RGBToHSV(c, out float hue, out float saturation, out float value);
			float leaf = Mathf.InverseLerp(50f, 65f, hue * 360f)
				* (1f - Mathf.InverseLerp(165f, 190f, hue * 360f));
			return (1f - leaf)
				* Mathf.InverseLerp(minSaturation - 0.05f, minSaturation + 0.05f, saturation)
				* Mathf.InverseLerp(0.3f, 0.5f, value);
		}

		// Parts of the albedo with a color similar to the chosen one
		public static Color32[] CreateEmission(EmissionMap map, Color32[] albedo)
		{
			Color.RGBToHSV(map.GlowColor, out float hue, out _, out _);
			var result = new Color32[albedo.Length];
			for (int i = 0; i < albedo.Length; i++)
			{
				var c = albedo[i];
				Color.RGBToHSV(c, out float h, out float s, out float v);
				float distance = Mathf.Abs(Mathf.DeltaAngle(h * 360f, hue * 360f)) / 360f;
				// Fade out at the limits to avoid hard borders
				float weight = Mathf.Clamp01(2f - distance / map.HueRange)
					* Mathf.InverseLerp(map.MinSaturation - 0.1f, map.MinSaturation + 0.1f, s)
					* Mathf.InverseLerp(map.MinBrightness - 0.1f, map.MinBrightness + 0.1f, v)
					* (c.a / 255f) * map.Intensity / 255f;
				result[i] = new Color32(ToByte(c.r * weight),
					ToByte(c.g * weight), ToByte(c.b * weight), 255);
			}
			return result;
		}

		// Parts that should keep their colors
		public static Color32[] CreateColorMask(ColorMaskMap map, Color32[] filled) =>
			ToGray(Array.ConvertAll(filled, c => Blossom(c, map.MinSaturation)));

		// Leaves and blossoms move in the wind, stems and lower parts barely do
		public static Color32[] CreateFlutter(FlutterMap map,
			Color32[] filled, float[] alpha, int w, int h)
		{
			// Also set around the plant, so borders can move outwards
			var radius = LocalRadius(EdgeDistance(alpha, w, h), w, h);
			GetExtent(alpha, w, out int bottom, out int top);
			var result = new float[w * h];
			float width = map.LeafWidth * w / 2f;
			for (int i = 0; i < result.Length; i++)
			{
				float height = Mathf.Pow(Mathf.Clamp01((i / w - bottom)
					/ (float)Mathf.Max(1, top - bottom)), map.Height);
				float leaf = Mathf.Max(Mathf.InverseLerp(width * 0.5f, width, radius[i]),
					Blossom(filled[i], 0.25f));
				result[i] = map.Strength * height * Mathf.Lerp(0.2f, 1f, leaf);
			}
			return ToGray(Blur(result, w, h, w / 64f));
		}

		// Same values as the blue channel of the AOST map
		public static Color32[] CreateTranslucency(Color32[] aost) =>
			Array.ConvertAll(aost, c => new Color32(c.b, c.b, c.b, 255));

		// First and last row with visible pixels
		private static void GetExtent(float[] alpha, int w, out int bottom, out int top)
		{
			bottom = alpha.Length / w;
			top = 0;
			for (int i = 0; i < alpha.Length; i++)
			{
				if (alpha[i] < 0.5f) continue;
				bottom = Mathf.Min(bottom, i / w);
				top = Mathf.Max(top, i / w);
			}
		}

		private static Color32[] ToGray(float[] values) => Array.ConvertAll(values, value =>
			new Color32(ToByte(value), ToByte(value), ToByte(value), 255));

		// Distance of each pixel of the plant to its outline
		private static float[] EdgeDistance(float[] alpha, int w, int h)
		{
			var result = Array.ConvertAll(alpha, a => a < 0.5f ? 0f : float.MaxValue);
			float diagonal = Mathf.Sqrt(2f);
			// Two passes, each one continues from the neighbors already visited
			for (int pass = 0; pass < 2; pass++)
			{
				int step = pass == 0 ? 1 : -1;
				for (int n = 0; n < result.Length; n++)
				{
					int i = pass == 0 ? n : result.Length - 1 - n;
					if (result[i] == 0f) continue;
					int x = i % w, y = i / w, px = x - step, py = y - step;
					bool row = py >= 0 && py < h;
					if (px >= 0 && px < w) result[i] = Mathf.Min(result[i], result[y * w + px] + 1f);
					if (row) result[i] = Mathf.Min(result[i], result[py * w + x] + 1f);
					if (row && px >= 0 && px < w) result[i] = Mathf.Min(result[i], result[py * w + px] + diagonal);
					if (row && x + step >= 0 && x + step < w)
						result[i] = Mathf.Min(result[i], result[py * w + x + step] + diagonal);
				}
			}
			return result;
		}

		// Half the width of the leaf or stem around each pixel
		private static float[] LocalRadius(float[] distance, int w, int h)
		{
			const int reach = 16;
			var rows = new float[distance.Length];
			var result = new float[distance.Length];
			Parallel.For(0, h, y =>
			{
				for (int x = 0; x < w; x++)
					for (int i = Math.Max(0, x - reach); i <= Math.Min(w - 1, x + reach); i++)
						rows[y * w + x] = Math.Max(rows[y * w + x], Math.Min(reach, distance[y * w + i]));
			});
			Parallel.For(0, w, x =>
			{
				for (int y = 0; y < h; y++)
					for (int i = Math.Max(0, y - reach); i <= Math.Min(h - 1, y + reach); i++)
						result[y * w + x] = Math.Max(result[y * w + x], rows[i * w + x]);
			});
			return result;
		}

		// Height in pixels of stems and leaves with a round cross section
		private static float[] RoundShape(float[] alpha, int w, int h)
		{
			var distance = EdgeDistance(alpha, w, h);
			var radius = LocalRadius(distance, w, h);
			for (int i = 0; i < distance.Length; i++)
			{
				float r = Mathf.Max(1f, radius[i]), d = Mathf.Min(r, distance[i]);
				distance[i] = Mathf.Sqrt(d * (2f * r - d));
			}
			return Blur(distance, w, h, 1.5f);
		}

		public static byte ToByte(float value) => (byte)(Mathf.Clamp01(value) * 255f + 0.5f);

		private static float[] Luminance(Color32[] pixels) => Array.ConvertAll(
			pixels, c => (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f);

		private static float[][] ToChannels(Color32[] pixels) => new[] {
			Array.ConvertAll(pixels, c => c.r / 255f),
			Array.ConvertAll(pixels, c => c.g / 255f),
			Array.ConvertAll(pixels, c => c.b / 255f) };

		private static Color32[] FromChannels(float[][] channels)
		{
			var pixels = new Color32[channels[0].Length];
			for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(
				ToByte(channels[0][i]), ToByte(channels[1][i]), ToByte(channels[2][i]), 255);
			return pixels;
		}

		// Stretch the values of the plant to use the full range,
		// without the few pixels that are much darker or brighter
		private static void Normalize(float[] values, float[] alpha)
		{
			var visible = new List<float>();
			for (int i = 0; i < values.Length; i++)
				if (alpha[i] >= 0.5f) visible.Add(values[i]);
			if (visible.Count == 0) return;
			var sorted = visible.ToArray();
			Array.Sort(sorted);
			float min = sorted[(int)(sorted.Length * 0.03f)];
			float max = sorted[(int)(sorted.Length * 0.97f)];
			for (int i = 0; i < values.Length; i++)
				values[i] = Mathf.InverseLerp(min, max, values[i]);
		}

		// Replace the color of transparent pixels by the closest visible colors.
		// Parts further away get the average color, which compresses better.
		public static Color32[] FillTransparent(Color32[] pixels, int w, int h)
		{
			var weights = Array.ConvertAll(pixels, c => c.a < 16 ? 0f : c.a * c.a / 65025f);
			var channels = ToChannels(pixels);
			foreach (var channel in channels)
				for (int i = 0; i < weights.Length; i++) channel[i] *= weights[i];
			var result = (Color32[])pixels.Clone();
			var open = Array.ConvertAll(pixels, c => c.a < 16);
			for (float radius = 2f; radius <= 8f; radius *= 2f)
			{
				var weight = Blur(weights, w, h, radius);
				var colors = Array.ConvertAll(channels, channel => Blur(channel, w, h, radius));
				for (int i = 0; i < result.Length; i++)
				{
					if (!open[i] || weight[i] < 0.02f) continue;
					result[i] = new Color32(ToByte(colors[0][i] / weight[i]),
						ToByte(colors[1][i] / weight[i]), ToByte(colors[2][i] / weight[i]), pixels[i].a);
					open[i] = false;
				}
			}
			double total = 0, r = 0, g = 0, b = 0;
			for (int i = 0; i < weights.Length; i++)
			{
				total += weights[i];
				r += channels[0][i];
				g += channels[1][i];
				b += channels[2][i];
			}
			if (total == 0) return result;
			var average = new Color32(ToByte((float)(r / total)),
				ToByte((float)(g / total)), ToByte((float)(b / total)), 0);
			for (int i = 0; i < result.Length; i++) if (open[i])
				result[i] = new Color32(average.r, average.g, average.b, pixels[i].a);
			return result;
		}

		// Approximate a gaussian blur by three box blurs
		private static float[] Blur(float[] source, int w, int h, float sigma)
		{
			int radius = Mathf.Max(1, Mathf.RoundToInt((Mathf.Sqrt(4f * sigma * sigma + 1f) - 1f) / 2f));
			var from = (float[])source.Clone();
			var to = new float[source.Length];
			for (int i = 0; i < 3; i++)
			{
				Parallel.For(0, h, y => BoxBlur(from, to, y * w, 1, w, radius));
				Parallel.For(0, w, x => BoxBlur(to, from, x, w, h, radius));
			}
			return from;
		}

		// Blur a row or column, borders are extended
		private static void BoxBlur(float[] from, float[] to, int start, int step, int count, int radius)
		{
			double sum = 0;
			int last = count - 1;
			for (int i = -radius; i <= radius; i++)
				sum += from[start + Math.Min(last, Math.Max(0, i)) * step];
			for (int i = 0; i < count; i++)
			{
				to[start + i * step] = (float)(sum / (2 * radius + 1));
				sum += from[start + Math.Min(last, i + radius + 1) * step]
					- from[start + Math.Max(0, i - radius) * step];
			}
		}

		public static Color32[] FilterMedian(Color32[] pixels, int w, int h, int radius)
		{
			if (radius < 1) return pixels;
			var result = new Color32[pixels.Length];
			Parallel.For(0, h, y =>
			{
				int[] r = new int[256], g = new int[256], b = new int[256];
				int y0 = Math.Max(0, y - radius), y1 = Math.Min(h - 1, y + radius), count = 0;
				// Move the window along the row and only update changed columns
				for (int x = -radius; x < w; x++)
				{
					if (x + radius < w) count += AddColumn(pixels, x + radius, w, y0, y1, r, g, b, 1);
					if (x - radius > 0) count += AddColumn(pixels, x - radius - 1, w, y0, y1, r, g, b, -1);
					if (x >= 0) result[y * w + x] = new Color32(
						Median(r, count), Median(g, count), Median(b, count), 255);
				}
			});
			return result;
		}

		private static int AddColumn(Color32[] pixels, int x, int w, int y0, int y1,
			int[] r, int[] g, int[] b, int amount)
		{
			for (int y = y0; y <= y1; y++)
			{
				var pixel = pixels[y * w + x];
				r[pixel.r] += amount;
				g[pixel.g] += amount;
				b[pixel.b] += amount;
			}
			return (y1 - y0 + 1) * amount;
		}

		private static byte Median(int[] histogram, int count)
		{
			int value = 0;
			for (int sum = histogram[0]; sum <= count / 2; sum += histogram[value]) value++;
			return (byte)value;
		}

	}

}
