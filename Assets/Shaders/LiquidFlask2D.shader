Shader "Custom/LiquidFlask2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TextureSampleAdd ("Texture Sample Add", Color) = (0,0,0,0)
        _LiquidTop ("Liquid Top", Color) = (1,1,1,1)
        _LiquidBottom ("Liquid Bottom", Color) = (1,1,1,1)
        _Fill ("Fill", Range(0,1)) = 0.5
        _BottomY ("Bottom Y", Range(0,1)) = 0.05
        _TopY ("Top Y", Range(0,1)) = 0.95
        _WaveAmplitude ("Wave Amp", Range(0,0.05)) = 0.006
        _WaveFrequency ("Wave Freq", Range(1,20)) = 7
        _WaveSpeed ("Wave Speed", Range(0,5)) = 1.5
        _FoamWidth ("Foam Width", Range(0,0.08)) = 0.018
        _FoamColor ("Foam Color", Color) = (1,1,1,1)
        _EdgeSoftness ("Edge Soft", Range(0,0.05)) = 0.01

        [HideInInspector] _ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
        [HideInInspector] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile _ UNITY_UI_CLIP_RECT
            #pragma multi_compile _ UNITY_UI_ALPHACLIP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float4 worldPosition : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_ST;
            float4 _Color;
            float4 _TextureSampleAdd;
            float4 _LiquidTop;
            float4 _LiquidBottom;
            float _Fill;
            float _BottomY;
            float _TopY;
            float _WaveAmplitude;
            float _WaveFrequency;
            float _WaveSpeed;
            float _FoamWidth;
            float4 _FoamColor;
            float _EdgeSoftness;
            float4 _ClipRect;

            float UIClip(float2 position, float4 clipRect)
            {
                float2 inside = step(clipRect.xy, position.xy) * step(position.xy, clipRect.zw);
                return inside.x * inside.y;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(positionWS);
                output.worldPosition = float4(positionWS, 1.0);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;

                float span = max(0.001, _TopY - _BottomY);
                float amp = min(abs(_WaveAmplitude), span * 0.45);
                float fill = saturate(_Fill);
                float wave = sin(uv.x * _WaveFrequency + _Time.y * _WaveSpeed) * amp;
                float base = lerp(_BottomY - 2.0 * amp, _TopY - 2.0 * amp, fill);
                float surface = base + wave;

                float soft = max(0.0001, _EdgeSoftness);
                float inside = fill > 0.0001 ? smoothstep(surface, surface - soft, uv.y) : 0.0;
                float foam = 1.0 - smoothstep(0.0, max(0.0001, _FoamWidth), abs(uv.y - surface));
                foam *= inside;

                float t = saturate((uv.y - _BottomY) / max(0.0001, surface - _BottomY));
                float3 liquid = lerp(_LiquidBottom.rgb, _LiquidTop.rgb, t);
                float3 color = lerp(liquid, _FoamColor.rgb, foam);

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) + _TextureSampleAdd;
                float4 tint = input.color * _Color;
                float clipFactor = 1.0;
                #ifdef UNITY_UI_CLIP_RECT
                    clipFactor = UIClip(input.worldPosition.xy, _ClipRect);
                #endif

                float alpha = saturate(tex.a * tint.a * inside * clipFactor);
                #ifdef UNITY_UI_ALPHACLIP
                    clip(alpha - 0.001);
                #endif

                float3 rgb = color * tex.rgb * tint.rgb;
                return half4(rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
