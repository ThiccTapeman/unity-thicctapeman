#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

struct Attributes
{
    COMMON_2D_INPUTS
    half4 color : COLOR;
    UNITY_SKINNED_VERTEX_INPUTS
};
struct Varyings
{
    COMMON_2D_OUTPUTS
    half4 color : COLOR;
};
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

Varyings JamSpriteVertex(Attributes input)
{
    UNITY_SKINNED_VERTEX_COMPUTE(input);
    SetUpSpriteInstanceProperties();
    input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
    Varyings output = CommonUnlitVertex(input);
    output.color = input.color * unity_SpriteColor;
    return output;
}

half JamSpriteAlpha(Varyings input)
{
    half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a * input.color.a;
    clip(alpha - 0.001h);
    return alpha;
}
