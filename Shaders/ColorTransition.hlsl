#ifndef JAM_COLOR_TRANSITION_INCLUDED
#define JAM_COLOR_TRANSITION_INCLUDED
int _JamSwapSeed;
float _JamSwapProgress;
float _JamPixelSize;
float _JamEdgeScatter;
float _JamMaskEnabled;
TEXTURE2D(_JamTransitionMask);
float4 _JamMaskUvX, _JamMaskUvY, _JamMaskBounds;
float4 _JamMaskTilingOffset, _JamMaskSettings;
float4 _JamMaskTexelSize;
uint JamPixelHash(uint value)
{
    value ^= value >> 16;
    value *= 0x7feb352du;
    value ^= value >> 15;
    value *= 0x846ca68bu;
    value ^= value >> 16;
    return value;
}

float JamColorTransitionThreshold(float2 screenPosition)
{
    float pixelSize = max(1.0, _JamPixelSize);
    float2 screenSize = max(GetScaledScreenParams().xy, float2(1.0, 1.0));
    uint2 pixel = (uint2)floor(screenPosition / pixelSize);
    uint width = (uint)ceil(screenSize.x / pixelSize);
    uint index = pixel.y * width + pixel.x;

    // Sample the center of each transition cell, including clipped
    // cells along the screen border. All four edges lead to center.
    float2 cellMin = float2(pixel) * pixelSize;
    float2 cellMax = min(cellMin + pixelSize, screenSize);
    float2 fromCenter = abs((cellMin + cellMax) / screenSize - 1.0);
    float edgeDepth = 1.0 - max(fromCenter.x, fromCenter.y);

    // A stable random threshold staggers individual pixels within
    // the moving band. Each pixel switches once, without blends.
    float noise = ((JamPixelHash(index ^ JamPixelHash((uint)_JamSwapSeed)) >> 8) + 0.5) / 16777216.0;
    if (_JamMaskEnabled > 0.5)
    {
        // Screen-space UVs remain stable as the front moves inward.
        float2 screenUV = (cellMin + cellMax) * 0.5 / screenSize;
        float2 maskUV = frac(screenUV * _JamMaskTilingOffset.xy + _JamMaskTilingOffset.zw);
        float3 local = float3(maskUV, 1.0);
        float2 atlasUV = float2(dot(_JamMaskUvX.xyz, local), dot(_JamMaskUvY.xyz, local));
        float inside = all(atlasUV >= _JamMaskBounds.xy) && all(atlasUV <= _JamMaskBounds.zw) ? 1.0 : 0.0;
        // Point sampling avoids bleeding from neighboring atlas sprites.
        atlasUV = clamp(atlasUV, _JamMaskBounds.xy + _JamMaskTexelSize.xy * 0.5,
            _JamMaskBounds.zw - _JamMaskTexelSize.xy * 0.5);
        float4 mask = SAMPLE_TEXTURE2D_LOD(_JamTransitionMask, sampler_PointClamp, atlasUV, 0) * inside;
        float value = _JamMaskSettings.x < 0.5 ? mask.a
            : _JamMaskSettings.x < 1.5 ? dot(mask.rgb, float3(0.2126, 0.7152, 0.0722)) * mask.a : mask.r * mask.a;
        if (_JamMaskSettings.y > 0.5) value = 1.0 - value;
        noise = lerp(noise, saturate(value), _JamMaskSettings.z);
    }
    float scatter = max(0.01, _JamEdgeScatter);
    float threshold = (edgeDepth + noise * scatter) / (1.0 + scatter);
    return threshold;
}

bool JamColorTransitionRevealed(float2 screenPosition)
{
    return _JamSwapProgress >= 1.0 || (_JamSwapProgress > 0.0 && JamColorTransitionThreshold(screenPosition) < _JamSwapProgress);
}
#endif
