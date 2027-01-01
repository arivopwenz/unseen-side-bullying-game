// Pohon kota Unseen Side: tajuk dan batang bergoyang tertiup angin.
// Tekstur dikemas: R = terang, G = kuat pewarnaan, B = variasi rona, A = alfa.
// COLOR.rgb = rona, COLOR.a = kedalaman (AO). UV2 = (bobot ayun, fase, bobot getar, tembus cahaya).
Shader "UnseenSide/Pohon Kota"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Tekstur kemasan", 2D) = "white" {}
        _Cutoff ("Batas alfa", Range(0, 1)) = 0.4
        _Terang ("Terang", Range(0.5, 2)) = 1.15
        _Tembus ("Tembus cahaya", Range(0, 1)) = 0.45
        _Angin ("Kuat angin", Range(0, 2)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            half _Cutoff;
            half _Terang;
            half _Tembus;
            half _Angin;
            half _Cull;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
            float4 angin : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // Embusan bergerak searah jalan raya (sumbu X), jadi pohon mengayun bergiliran.
        float3 Tiup(float3 p, float4 w)
        {
            float t = _Time.y;
            float embus = 0.55 + 0.45 * sin(t * 0.55 - p.x * 0.045 + p.z * 0.03);
            float ayun = (sin(t * 1.15 + p.x * 0.11 + p.z * 0.07) * 0.6 + 0.55) * embus;
            p.x += ayun * w.x * 0.42 * _Angin;
            p.z += sin(t * 0.9 + p.x * 0.09 + 1.7) * w.x * 0.16 * _Angin;
            float g = t * (2.6 + w.y * 1.4) + w.y * 6.283;
            p += float3(sin(g), sin(g * 1.31 + 1.0) * 0.8, cos(g * 0.87)) * w.z * (0.045 + 0.05 * embus) * _Angin;
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : TEXCOORD3;
                half2 lain : TEXCOORD4; // tembus, kabut
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = Tiup(TransformObjectToWorld(v.positionOS.xyz), v.angin);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.color = v.color;
                o.lain = half2(v.angin.w, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(t.a - _Cutoff);
                half3 rona = i.color.rgb;
                // Variasi rona: sebagian daun/bunga condong hangat dan lebih terang.
                rona = lerp(rona, saturate(rona * half3(1.18, 1.10, 0.92) + 0.03), t.b);
                half3 albedo = lerp(half3(1.0, 0.95, 0.80), rona, t.g) * t.r * _Terang;

                half3 n = normalize(i.normalWS);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half bayang = l.shadowAttenuation; // distanceAttenuation tidak terisi untuk partikel pada Forward+
                half ndl = dot(n, l.direction);
                half terang = smoothstep(-0.25, 0.85, ndl); // peralihan lembut bergaya kartun
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half belakang = pow(saturate(dot(v, -normalize(l.direction + n * 0.35))), 3.0) * _Tembus * i.lain.x;
                half3 cahaya = l.color * (terang + belakang) * bayang;
                half3 ambien = SampleSH(n) * lerp(0.55, 1.0, i.color.a);
                half3 c = albedo * (cahaya * lerp(0.62, 1.0, i.color.a) + ambien);
                c = MixFog(c, i.lain.y);
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(Attributes v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v);
                float3 p = Tiup(TransformObjectToWorld(v.positionOS.xyz), v.angin);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 d = normalize(_LightPosition - p);
                #else
                    float3 d = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, d, d)));
                o.uv = v.uv; return o;
            }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(Attributes v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformWorldToHClip(Tiup(TransformObjectToWorld(v.positionOS.xyz), v.angin)); o.uv = v.uv; return o;
            }
            half frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; };
            V vert(Attributes v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformWorldToHClip(Tiup(TransformObjectToWorld(v.positionOS.xyz), v.angin)); o.uv = v.uv;
                o.n = TransformObjectToWorldNormal(v.normalOS); return o;
            }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
