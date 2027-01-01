// Gedung kota Unseen Side: satu material untuk semua gedung supaya mudah di-batch.
// UV.xyz = (u, v, lapis tekstur). COLOR.rgb = rona dinding. Alfa tekstur = kaca.
Shader "UnseenSide/Gedung Kota"
{
    Properties
    {
        [NoScaleOffset] _Lapis ("Lapis tekstur", 2DArray) = "" {}
        _Terang ("Terang", Range(0.5, 1.5)) = 1.0
        _Pantul ("Pantulan langit di kaca", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D_ARRAY(_Lapis); SAMPLER(sampler_Lapis);
        CBUFFER_START(UnityPerMaterial)
            half _Terang;
            half _Pantul;
        CBUFFER_END
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float3 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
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
                float3 uv : TEXCOORD2;
                half3 color : TEXCOORD3;
                half kabut : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv; o.color = v.color.rgb; o.kabut = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D_ARRAY(_Lapis, sampler_Lapis, i.uv.xy, round(i.uv.z));
                // Lapis 12 = kanopi: garis putih tetap putih, garis kelabu diwarnai.
                half3 kanopi = lerp(i.color, half3(1, 0.97, 0.92), smoothstep(0.45, 0.8, t.r));
                half3 albedo = (abs(i.uv.z - 12) < 0.5 ? kanopi : t.rgb * i.color) * _Terang;

                half3 n = normalize(i.normalWS);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half terang = smoothstep(-0.05, 0.75, dot(n, l.direction)) * l.shadowAttenuation;
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 r = reflect(-v, n);
                half3 langit = lerp(half3(0.74, 0.90, 1.0), half3(0.20, 0.52, 0.92), saturate(r.y * 1.6 + 0.1));
                half tepi = 0.35 + 0.65 * pow(1 - saturate(dot(n, v)), 2);
                // Pantulan jalan yang hangat supaya deretan yang membelakangi matahari tetap cerah.
                half3 pantul = l.color * half3(0.20, 0.19, 0.18) * (1 - 0.6 * terang) * (0.75 + 0.25 * abs(n.z));
                half3 c = albedo * (l.color * terang * 0.66 + SampleSH(n) + pantul);
                c = lerp(c, langit * (0.75 + 0.35 * terang), t.a * _Pantul * tepi);
                c += l.color * pow(saturate(dot(r, l.direction)), 60) * t.a * l.shadowAttenuation * 0.8;
                return half4(MixFog(c, i.kabut), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            float4 vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 d = normalize(_LightPosition - p);
                #else
                    float3 d = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.normalOS), d)));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 positionCS : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.n = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(V i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
