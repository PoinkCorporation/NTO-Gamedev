Shader "Custom/Outline2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TextureSampleAdd ("Texture Sample Add", Color) = (0,0,0,0)
        _OutlineWidth ("Outline Width", Range(0, 8)) = 2
        _OutlineColor ("Outline Color", Color) = (1,1,1,1)
        _HoverColor ("Hover Color", Color) = (1,1,1,1)
        _OutlineOn ("Outline On", Range(0,1)) = 0
        _Selected ("Selected", Range(0,1)) = 0
        _Pressed ("Pressed", Range(0,1)) = 0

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
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float4 worldPosition : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            float4 _Color;
            float4 _TextureSampleAdd;
            float4 _OutlineColor;
            float4 _HoverColor;
            float _OutlineWidth;
            float _OutlineOn;
            float _Selected;
            float _Pressed;
            float4 _ClipRect;

            float UIClip(float2 position, float4 clipRect)
            {
                float2 inside = step(clipRect.xy, position.xy) * step(position.xy, clipRect.zw);
                return inside.x * inside.y;
            }

            float SampleAlpha(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.worldPosition = float4(positionWS, 1.0);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) + _TextureSampleAdd;
                float4 tint = IN.color * _Color;

                float2 texel = _MainTex_TexelSize.xy;
                if (texel.x <= 0.0 || texel.y <= 0.0)
                    texel = float2(1.0 / 256.0, 1.0 / 256.0);

                float outlineAlpha = 0.0;
                if (_OutlineOn > 0.5)
                {
                    float r = max(_OutlineWidth, 1.0);
                    for (int y = -2; y <= 2; y++)
                    {
                        for (int x = -2; x <= 2; x++)
                        {
                            if (x == 0 && y == 0)
                                continue;

                            float2 offset = float2(x, y) * texel * r;
                            outlineAlpha = max(outlineAlpha, SampleAlpha(IN.uv + offset));
                        }
                    }
                    outlineAlpha = saturate(outlineAlpha - tex.a);
                    outlineAlpha *= saturate(_OutlineOn);
                }

                float3 outlineTint = lerp(_OutlineColor.rgb, _HoverColor.rgb, saturate(_OutlineOn));
                outlineTint = lerp(outlineTint, float3(1.0, 0.85, 0.2), saturate(_Selected));
                outlineTint = lerp(outlineTint, float3(1.0, 0.6, 0.1), saturate(_Pressed));

                float clipFactor = 1.0;
                #ifdef UNITY_UI_CLIP_RECT
                    clipFactor = UIClip(IN.worldPosition.xy, _ClipRect);
                #endif

                float spriteAlpha = saturate(tex.a * tint.a * clipFactor);
                float borderAlpha = saturate(outlineAlpha * tint.a * clipFactor);
                float finalAlpha = saturate(spriteAlpha + borderAlpha);

                #ifdef UNITY_UI_ALPHACLIP
                    clip(finalAlpha - 0.001);
                #endif

                float3 spriteRgb = tex.rgb * tint.rgb;
                float3 finalRgb = (spriteRgb * spriteAlpha + outlineTint * borderAlpha) / max(0.0001, finalAlpha);

                return half4(finalRgb * finalAlpha, finalAlpha);
            }
            ENDHLSL
        }
    }
}
