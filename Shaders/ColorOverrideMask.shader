Shader "Hidden/ThiccTapeman/Color Override Mask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _JamObjectOverrideEnabled ("Override Enabled", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex JamSpriteVertex
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE
            #include "ColorOverrideSprite.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _JamObjectOverrideEnabled;
            CBUFFER_END
            half4 Frag(Varyings input) : SV_Target
            {
                // Ordinary opaque sprites write zero over earlier overrides,
                // preserving their normal sorting and occlusion in the mask.
                return half4(_JamObjectOverrideEnabled, 0, 0, JamSpriteAlpha(input));
            }
            ENDHLSL
        }
    }
}
