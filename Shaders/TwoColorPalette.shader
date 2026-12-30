Shader "ThiccTapeman/Three Color Palette"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Three Color Palette"
            ZTest Always ZWrite Off Cull Off Blend Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // Globals deliberately stay outside Properties: one manager, one palette.
            float _JamPaletteEnabled;
            float4 _JamSource0, _JamSource1, _JamSource2;
            float4 _JamTarget0, _JamTarget1, _JamTarget2, _JamIncoming, _JamSecondIncoming;
            int _JamSwappingId, _JamSecondSwappingId;
            float _JamColorOverridesActive;
            TEXTURE2D_X(_JamColorOverrideMask);

            #include "ColorTransition.hlsl"

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 source = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, 0);
                if (_JamPaletteEnabled < 0.5)
                    return source;
                if (_JamColorOverridesActive > 0.5
                    && SAMPLE_TEXTURE2D_X_LOD(_JamColorOverrideMask, sampler_PointClamp, input.texcoord, 0).r > 0.5)
                    return float4(source.rgb, 1.0);

                float3 delta0 = source.rgb - _JamSource0.rgb;
                float3 delta1 = source.rgb - _JamSource1.rgb;
                float3 delta2 = source.rgb - _JamSource2.rgb;
                // Exact keys map directly. Any other shade maps to the nearer key,
                // including lit edges and transparent sprites over the background.
                float distance0 = dot(delta0, delta0);
                float distance1 = dot(delta1, delta1);
                int slot = distance0 <= distance1 ? 0 : 1;
                if (dot(delta2, delta2) < min(distance0, distance1)) slot = 2;
                float3 outputColor = slot == 0 ? _JamTarget0.rgb : slot == 1 ? _JamTarget1.rgb : _JamTarget2.rgb;

                if (slot == _JamSwappingId || slot == _JamSecondSwappingId)
                {
                    if (JamColorTransitionRevealed(input.positionCS.xy))
                        outputColor = slot == _JamSwappingId ? _JamIncoming.rgb : _JamSecondIncoming.rgb;
                }

                return float4(outputColor, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Screen Pixel Transition"
            ZTest Always ZWrite Off Cull Off Blend Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragScreen
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "ColorTransition.hlsl"
            float _JamScreenCoverProgress;
            float4 _JamScreenCoverColor;
            float4 FragScreen(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_JamScreenCoverProgress >= 1.0 || (_JamScreenCoverProgress > 0.0
                    && JamColorTransitionThreshold(input.positionCS.xy) < _JamScreenCoverProgress))
                    return float4(_JamScreenCoverColor.rgb, 1.0);
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
