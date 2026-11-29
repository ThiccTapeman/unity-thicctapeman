# Three-color sprite and tilemap palettes

Each level has a LevelColorManager with exactly three Source -> Replacement pairs.
The replacement swatches are also that level's three output palette colors. They
are fully opaque 8-bit colors; the third color can be anything, including black.

## Setup

- Put LevelColorManager on the root of a level and edit First, Second, and Third.
  The example art uses red, green, and black as its source keys. Each level can choose
  completely different replacement colors. Exact source keys map directly; other
  input colors use the nearest of the three source keys so no extra colors leak out.
- Use ThreeColors on SpriteRenderer objects under that root. Source Image can be
  assigned, or left empty for the renderer's current sprite/animation.
- Use ThreeColorTilemap on a TilemapRenderer under that root. Both Chunk and Individual
  rendering are supported, with per-batch texture sizes for mixed tile textures and
  atlases. The component does not alter tiles, TilemapCollider2D, or collision data.
- A Color Manager override can be assigned on either component. Otherwise the parent
  manager is used automatically. SpriteRenderer and tile vertex tint is applied
  before source-key matching; white tint preserves colors authored in the sprite.

The shared Resources/ThreeColors/Palette.asset still controls pixel size, snapping,
and dither-pattern options. Its three colors and Dithering Enabled toggle are the
fallback for objects without a level manager. A level manager has its own optional
Enable Dithering checkbox; normal gameplay leaves it disabled.

## Transition

1. Existing terrain stays visible. Outside the circle it keeps its current mapping.
2. Inside the circle, the incoming level's replacement colors are approximated by
   dithering with the outgoing level's three replacement swatches. Only incoming
   content and existing terrain inside the circle are dithered. Existing terrain
   keeps its own source keys and geometry, but each slot targets the corresponding
   incoming replacement. The player uses matching visual masks too.
3. After the circle fully covers the camera, the three output swatches gradually
   fade toward the incoming level's three replacements, interpolating in linear light.
   Every frame still contains at most those three current swatches, not both palettes.
4. Once the palette is close enough, the exact incoming swatches are applied and
   dithering switches off. The source-to-replacement mapping remains enabled.

The platformer retains the previous level's terrain and collision until the next
transition completes: level 1 remains visible through level 2 and is retired when
level 3 becomes playable. After handoff, retained terrain maps its source slots to
the active palette without dithering. It participates in the next circle recolor
until retirement, preserving the three-color limit throughout subsequent fades.
Authored source/replacement pairs stay unchanged. Leave Enable Dithering unchecked
on the level managers for normal rendering outside transitions.

Reveal Duration, Palette Fade Duration, Palette Match Threshold, and Ring Width are
editable on SimplePlatformerGame. The match threshold is the largest allowed RGB
channel difference between a current swatch and its destination, from 0 to 1.

## Dither options

- Dithering is disabled by default. The platformer enables it automatically only for
  incoming content during the transition, then disables it on completion.
- Pixel Size is the size of a dither dot in render-target pixels.
- Uniform Subpixel Size samples once per square cell and aligns vertices to its grid
  when snapping is enabled. Sprite/mesh silhouettes may still clip boundary cells.
- Common Dithering Patterns Only selects classic 4x4 Bayer ordered dithering instead
  of the custom 3x2 cell arrangement. Both options update live.
- Pixel Snapping aligns rendered vertices without changing Transform or physics.
  Dot-size snapping is only used while dithering is enabled; normal sprites remain
  sharply mapped without the coarse dither grid.

## Exact screenshot colors

Use a camera background from the active palette (the platformer manages this), point
filtered pixel art, native output resolution, and a lossless PNG. Disable antialiasing,
HDR output, post-processing, render scaling, and filtered upscaling that blend final
pixels. Other UI and materials must use the same three active colors.

Disabling either renderer component restores its previous material and property block.
Keep the Resources shaders and shared HLSL with the scripts. Built-in and URP are
supported; restart the effect after changing render pipelines at runtime.
