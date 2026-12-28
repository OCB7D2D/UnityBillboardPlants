# Settings

## Colors

These only change the albedo map.

| Setting | Meaning | Default |
| --- | --- | --- |
| Red, Green, Blue | Factor for each color | 1 |
| Gamma | Higher values darken the dark and middle tones | 1 |
| Highlights | Higher values brighten the middle and light tones | 1 |
| Foliage Brightness | Only for green parts, blossoms keep their colors | 1 |
| Edge Blur | How far colors are blurred into soft edges | 3 |

## AOST map

Red is specular, green is occlusion and blue is translucency and smoothness.

| Setting | Meaning | Default |
| --- | --- | --- |
| Smoothing | Removes noise from the input, also for normals | 2 |
| Specular | Value of the darkest and brightest parts | 0.05 - 0.45 |
| Occlusion | Darkens cavities and dense parts near the ground | 0.6 |
| Translucency | Value of the darkest and brightest parts | 0.05 - 0.45 |

**Contrast** of specular and translucency: higher values limit them to the
brightest parts.

## Normal map

| Setting | Meaning | Default |
| --- | --- | --- |
| Normal Strength | Strength of the details | 1.25 |
| Normal Roundness | Rounds the borders of the whole plant | 1 |
| Shape | Rounds each stem and leaf according to its outline | 1 |
