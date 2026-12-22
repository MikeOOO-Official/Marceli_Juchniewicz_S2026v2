Shader "Custom/LowburnParticleURP"
{
    Properties
    {
        [MainTexture] _MainTex ("Albedo / Flipbook", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Energy ("Energy", Range(0, 16)) = 1.5

        _UseRamp ("Use Ramp (R channel)", Float) = 0
        _RampTex ("Ramp Texture", 2D) = "white" {}
        _Cooling ("Cooling", Range(0, 1)) = 0

        _Flipbook ("Flipbook (X=Cols, Y=Rows)", Vector) = (1, 1, 0, 0)
        _SnapRes ("Snap Resolution (0 = off)", Vector) = (320, 240, 0, 0)
        _ColorLevels ("Color Levels", Range(2, 256)) = 32
        _DitherStrength ("Dither Strength", Range(0, 1)) = 1
        _DitherScale ("Dither Scale", Range(1, 8)) = 2

        [KeywordEnum(Additive, DitherClip)] _Mode ("Blend Mode", Float) = 0
        [Toggle] _UseCustomDataZ ("Use Particle CustomData.z For Frame", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }

            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _MODE_ADDITIVE _MODE_DITHERCLIP
            #pragma shader_feature_local _USECUSTOMDATAZ_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_RampTex);
            SAMPLER(sampler_RampTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Tint;
                float _Energy;
                float _UseRamp;
                float _Cooling;
                float4 _Flipbook;
                float2 _SnapRes;
                float _ColorLevels;
                float _DitherStrength;
                float _DitherScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float4 custom     : TEXCOORD1; // opcjonalnie CustomData (z = phase)
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 color       : COLOR;
                float2 uv          : TEXCOORD0;
                float  life        : TEXCOORD1;
            };

            float Bayer4(float2 fragPos)
            {
                int2 p = int2(fmod(floor(fragPos / max(_DitherScale, 1.0)), 4.0));
                int idx = p.x + p.y * 4;
                const float m[16] = {
                    0.0,  8.0,  2.0, 10.0,
                    12.0, 4.0,  14.0, 6.0,
                    3.0,  11.0, 1.0,  9.0,
                    15.0, 7.0,  13.0, 5.0
                };
                return (m[idx] + 0.5) / 16.0;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float4 posHCS = TransformObjectToHClip(IN.positionOS.xyz);

                if (_SnapRes.x > 0.0 && _SnapRes.y > 0.0)
                {
                    float2 grid = _SnapRes * 0.5;
                    float2 ndc = posHCS.xy / max(posHCS.w, 0.0001);
                    ndc = round(ndc * grid) / grid;
                    posHCS.xy = ndc * posHCS.w;
                }

                OUT.positionHCS = posHCS;

                float cols = max(_Flipbook.x, 1.0);
                float rows = max(_Flipbook.y, 1.0);
                float2 uv = IN.uv * _MainTex_ST.xy + _MainTex_ST.zw;

                #if defined(_USECUSTOMDATAZ_ON)
                    float total = cols * rows;
                    float frame = floor(saturate(IN.custom.z) * total);
                    frame = clamp(frame, 0.0, total - 1.0);
                    float col = fmod(frame, cols);
                    float row = floor(frame / cols);
                    uv = (IN.uv + float2(col, row)) / float2(cols, rows);
                #endif

                OUT.uv = uv;
                OUT.color = IN.color;
                OUT.life = saturate(IN.custom.y);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 col = tex;

                if (_UseRamp > 0.5)
                {
                    float heat = saturate(tex.r * (1.0 - _Cooling * IN.life));
                    half4 ramp = SAMPLE_TEXTURE2D(_RampTex, sampler_RampTex, float2(heat * 0.999, 0.5));
                    col = half4(ramp.rgb, ramp.a * tex.a);
                }

                col *= IN.color * _Tint;
                col.rgb *= _Energy;

                float bayer = Bayer4(IN.positionHCS.xy);
                float lv = max(_ColorLevels - 1.0, 1.0);
                col.rgb = floor(col.rgb * lv + lerp(0.5, bayer, _DitherStrength)) / lv;

                #if defined(_MODE_DITHERCLIP)
                    clip(col.a - lerp(0.5, bayer, _DitherStrength));
                #endif

                return col;
            }
            ENDHLSL
        }
    }
}