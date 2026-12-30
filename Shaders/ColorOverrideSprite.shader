Shader "ThiccTapeman/Color Override Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _JamObjectOverrideColor ("Override Color", Vector) = (1,1,1,1)
        [HideInInspector] _JamObjectOverrideEnabled ("Override Enabled", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex JamSpriteVertex
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE
            #include "ColorOverrideSprite.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _JamObjectOverrideColor;
                float _JamObjectOverrideEnabled;
            CBUFFER_END
            half4 Frag(Varyings input) : SV_Target
            {
                return half4(_JamObjectOverrideColor.rgb, JamSpriteAlpha(input));
            }
            ENDHLSL
        }
    }
}
