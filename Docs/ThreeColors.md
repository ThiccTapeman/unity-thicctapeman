# Three colors

Add `ColorPaletteRendererFeature` to the URP renderer your camera uses. Assign `TwoColorPalette` and `ColorOverrideMask` from the Shaders folder

`ColorManager` matches each pixel to the closest of the three source colors. The targets are the colors you start with. `SwapPairs(0, 1)` swaps the first two targets without changing the saved pairs

If you want a sprite to keep its own color, add `ColorOverride` and pick the color there
