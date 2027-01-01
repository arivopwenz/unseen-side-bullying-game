// Tembok, beton, paving, dan genteng sekolah. Tekstur dipetakan dalam satuan meter dari posisi dunia,
// jadi tidak melar mengikuti skala objek dan sambungan antar-tembok selalu menerus.
Shader "UnseenSide/Bangunan Sekolah"
{
    Properties
    {
        [MainColor] _BaseColor ("Warna", Color) = (1,1,1,1)
        [NoScaleOffset] _Warna ("Warna (tekstur)", 2D) = "white" {}
        [NoScaleOffset][Normal] _Normal ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _Masker ("Masker: R celah, G halus, B tinggi", 2D) = "white" {}
        _Ubin ("Ukuran ubin (meter)", Float) = 3
        _KuatNormal ("Kuat normal", Range(0,3)) = 1
        _Halus ("Pengali halus", Range(0,3)) = 1
        _Relief ("Kedalaman relief lantai (meter)", Range(0,0.06)) = 0
        _Nat ("Jarak nat ubin (meter, 0 = tanpa)", Float) = 0
        _Kusam ("Kusam dekat tanah", Range(0,1)) = 0.35
        _Belang ("Variasi warna luas", Range(0,1)) = 0.35
        _Pantulan ("Pantulan cahaya lantai", Range(0,0.5)) = 0.24
        [ToggleUI] _PakaiUV ("Pakai UV mesh", Float) = 0
        [ToggleUI] _PakaiRona ("Pakai warna titik", Float) = 0
        [ToggleUI] _Pita ("Tembok dua warna", Float) = 0
        [ToggleUI] _SatuSisi ("Hilang bila dilihat dari dalam tembok (UV = arah luar)", Float) = 0
        [ToggleUI] _BawahPutih ("Sisi bawah memakai warna lis", Float) = 0
        _WarnaBawah ("Warna tembok bawah", Color) = (0.55,0.64,0.77,1)
        _WarnaLis ("Warna lis", Color) = (0.92,0.91,0.89,1)
        _TinggiPita ("Tinggi: kaki, bawah lis, atas lis", Vector) = (0.22,1.49,1.62,0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _WarnaBawah, _WarnaLis;
            float4 _TinggiPita;
            float _Ubin, _Relief, _Nat;
            half _SatuSisi, _BawahPutih, _Pantulan, _KuatNormal, _Halus, _Kusam, _Belang, _PakaiUV, _PakaiRona, _Pita;
        CBUFFER_END
        float _DasarSekolah;
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        // Beberapa kamera cutscene berdiri di dalam tembok; lisnya tidak boleh tampak dari sana.
        float4 PosisiLis(float3 ws, float2 uv)
        {
            float3 luar = TransformObjectToWorldNormal(float3(uv.x, 0, uv.y));
            if (_SatuSisi > 0.5 && dot(uv, uv) > 0.25 && dot(_WorldSpaceCameraPos - ws, luar) + length(uv) - 1 < 0.1) return float4(2, 2, 2, 1);
            return TransformWorldToHClip(ws);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Warna); SAMPLER(sampler_Warna);
            TEXTURE2D(_Normal); SAMPLER(sampler_Normal);
            TEXTURE2D(_Masker); SAMPLER(sampler_Masker);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half3 color : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = PosisiLis(o.positionWS, v.uv);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv; o.color = v.color.rgb;
                return o;
            }

            float Acak(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Derau(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Acak(i), Acak(i + float2(1, 0)), f.x), lerp(Acak(i + float2(0, 1)), Acak(i + 1), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 P = i.positionWS; half3 N = normalize(i.normalWS); half3 V = GetWorldSpaceNormalizeViewDir(P);
                half3 an = abs(N); float2 m; half3 T, B; bool lantai = false;
                if (_PakaiUV > 0.5)
                {
                    m = i.uv;
                    float3 px = ddx(P), py = ddy(P); float2 ux = ddx(m), uy = ddy(m);
                    float3 a = cross(py, N), b = cross(N, px);
                    float3 t = a * ux.x + b * uy.x, s = a * ux.y + b * uy.y; float k = rsqrt(max(max(dot(t, t), dot(s, s)), 1e-20));
                    T = t * k; B = s * k;
                }
                else if (an.y > 0.6) { m = P.xz; T = half3(1, 0, 0); B = half3(0, 0, 1); lantai = N.y > 0; }
                else if (an.x > an.z) { m = P.zy; T = half3(0, 0, 1); B = half3(0, 1, 0); }
                else { m = P.xy; T = half3(1, 0, 0); B = half3(0, 1, 0); }

                float2 gx = ddx(m) / _Ubin, gy = ddy(m) / _Ubin, uv = m / _Ubin;
                float jarak = distance(P, _WorldSpaceCameraPos);

                // Relief paving: nat benar-benar tampak lebih rendah dari permukaan blok.
                if (_Relief > 0 && lantai)
                {
                    float dalam = _Relief * saturate(1.4 - jarak / 14.0);
                    if (dalam > 0.0005)
                    {
                        const int langkah = 10;
                        float2 geser = -V.xz / max(V.y, 0.22) * dalam / _Ubin / langkah; float h = 1, t = 1, h0 = 1, t0 = 1;
                        for (int q = 0; q < langkah; q++)
                        {
                            h = SAMPLE_TEXTURE2D_GRAD(_Masker, sampler_Masker, uv, gx, gy).b;
                            if (h >= t) break;
                            h0 = h; t0 = t; uv += geser; t -= 1.0 / langkah;
                        }
                        float d1 = h - t, d0 = t0 - h0; uv -= geser * saturate(d1 / max(d1 + d0, 1e-4)) * step(t, 0.999);
                    }
                }

                half3 warna = SAMPLE_TEXTURE2D_GRAD(_Warna, sampler_Warna, uv, gx, gy).rgb;
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_Normal, sampler_Normal, uv, gx, gy), _KuatNormal);
                half3 masker = SAMPLE_TEXTURE2D_GRAD(_Masker, sampler_Masker, uv, gx, gy).rgb;
                half celah = masker.r, halus = masker.g * _Halus;

                half3 dasar = _BaseColor.rgb;
                float tinggi = P.y - _DasarSekolah;
                if (_Pita > 0.5 && an.y < 0.6)
                {
                    float f = max(fwidth(tinggi), 1e-4);
                    dasar = lerp(_WarnaBawah.rgb, dasar, saturate((tinggi - _TinggiPita.y) / f + 0.5));
                    half lis = saturate((tinggi - _TinggiPita.y) / f + 0.5) * saturate((_TinggiPita.z - tinggi) / f + 0.5) + saturate((_TinggiPita.x - tinggi) / f + 0.5);
                    dasar = lerp(dasar, _WarnaLis.rgb, saturate(lis));
                }
                if (_BawahPutih > 0.5 && N.y < -0.3) dasar = _WarnaLis.rgb;
                if (_PakaiRona > 0.5) dasar *= i.color;

                if (_Nat > 0 && an.y > 0.6)
                {
                    float2 g = m / _Nat; float2 tepi = abs(frac(g) - 0.5) * _Nat; float2 f = max(fwidth(m), 1e-4);
                    float2 k = saturate((tepi - (0.5 * _Nat - 0.006)) / f + 0.5) * saturate(0.03 / f); half nat = max(k.x, k.y);
                    celah *= 1 - 0.55 * nat; warna *= 1 - 0.30 * nat; halus *= 1 - 0.7 * nat;
                    warna *= 0.965 + 0.07 * Acak(floor(g) + 3.7);
                }

                // Variasi luas memecah pengulangan tekstur; kaki tembok sedikit kusam oleh cipratan air.
                float2 luas = an.y > 0.6 ? P.xz : float2(P.x + P.z, P.y);
                half belang = Derau(luas * 0.23) * 0.6 + Derau(luas * 0.9 + 17) * 0.4 - 0.5;
                warna *= 1 + belang * 0.28 * _Belang;
                if (an.y < 0.6 && _Kusam > 0)
                {
                    half k = saturate(1 - tinggi / (0.35 + 0.55 * Derau(luas * 1.7))) * _Kusam;
                    warna = lerp(warna, warna * half3(0.70, 0.66, 0.58), k * k); halus *= 1 - 0.4 * k;
                }

                half3 n = normalize(T * nt.x + B * nt.y + N * max(nt.z, 0.05));
                // Celah juga menahan sedikit cahaya langsung supaya nat tetap terbaca di bawah matahari.
                half3 albedo = dasar * warna * lerp(1, celah, 0.45);

                InputData id = (InputData)0;
                id.positionWS = P; id.positionCS = i.positionCS; id.normalWS = n; id.viewDirectionWS = V;
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    id.shadowCoord = ComputeScreenPos(TransformWorldToHClip(P));
                #else
                    id.shadowCoord = TransformWorldToShadowCoord(P + N * 0.01);
                #endif
                // Pantulan hangat dari lantai yang kena matahari: mengisi tembok teduh dan sisi bawah atap supaya tidak abu-abu.
                id.bakedGI = SampleSH(n) + _MainLightColor.rgb * half3(1.0, 0.92, 0.80) * _Pantulan * saturate(0.55 - 0.45 * n.y);
                id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                id.shadowMask = half4(1, 1, 1, 1);
                SurfaceData sd = (SurfaceData)0;
                sd.albedo = albedo; sd.smoothness = saturate(halus); sd.occlusion = celah; sd.alpha = 1; sd.normalTS = nt;
                return half4(UniversalFragmentPBR(id, sd).rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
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
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return PosisiLis(TransformObjectToWorld(v.positionOS.xyz), v.uv); }
            half frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            struct V2F { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };
            V2F vert(Attributes v)
            {
                V2F o; UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = PosisiLis(TransformObjectToWorld(v.positionOS.xyz), v.uv); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o;
            }
            half4 frag(V2F i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
