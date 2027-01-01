// Hamburan cahaya udara (atmospheric scattering) satu layar penuh, pengganti fog bawaan yang warnanya rata.
// Hasil = warna_layar * alfa + cahaya_hamburan, jadi tidak perlu menyalin layar.
Shader "Hidden/UnseenSide/Atmosfer Kota"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Atmosfer"
            ZTest Always ZWrite Off Cull Off
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            half3 _AtmKabut;      // warna udara di garis cakrawala
            half3 _AtmLangit;     // warna udara saat memandang ke atas
            half3 _AtmMatahari;   // warna hamburan di sekitar matahari
            float3 _AtmArah;      // arah menuju matahari
            float4 _AtmJarak;     // x = jarak mulai, y = kerapatan per meter, z = tinggi lapisan, w = pekat maksimum
            float4 _AtmCakrawala; // x = lebar kabut di langit, y = pekatnya (0 bila kamera tidak memakai langit)

            struct V { float4 positionCS : SV_POSITION; };
            V vert(uint id : SV_VertexID) { V o; o.positionCS = GetFullScreenTriangleVertexPosition(id); return o; }

            half4 frag(V i) : SV_Target
            {
                float2 uv = i.positionCS.xy / _ScaledScreenParams.xy;
                float d = LoadSceneDepth(uint2(i.positionCS.xy));
                #if !UNITY_REVERSED_Z
                    float ndc = lerp(UNITY_NEAR_CLIP_VALUE, 1, d); bool langit = d >= 0.999999;
                #else
                    float ndc = d; bool langit = d <= 0.0000001;
                #endif
                float3 p = ComputeWorldSpacePosition(uv, langit ? (UNITY_REVERSED_Z ? 0.00001 : 0.99999) : ndc, UNITY_MATRIX_I_VP);
                float3 sinar = p - _WorldSpaceCameraPos; float jarak = length(sinar); float3 arah = sinar / max(jarak, 1e-4);

                half pekat;
                if (langit) pekat = _AtmCakrawala.y * exp(-max(arah.y, 0) / _AtmCakrawala.x);
                else
                {
                    // Udara makin tipis ke atas: puncak gedung lebih jernih daripada kakinya.
                    float dy = sinar.y / _AtmJarak.z;
                    float lapisan = exp(-max(_WorldSpaceCameraPos.y, 0) / _AtmJarak.z) * (abs(dy) < 1e-3 ? 1 : (1 - exp(-dy)) / dy);
                    pekat = (1 - exp(-max(jarak - _AtmJarak.x, 0) * _AtmJarak.y * min(lapisan, 2))) * _AtmJarak.w;
                }

                // Mie (Henyey-Greenstein, g = 0.72) membuat udara hangat ke arah matahari.
                half c = dot(arah, _AtmArah); half g = 0.72;
                half mie = (1 - g * g) / pow(max(1 + g * g - 2 * g * c, 1e-3), 1.5) * 0.12;
                half3 udara = lerp(_AtmKabut, _AtmLangit, saturate(arah.y * 1.8)) + _AtmMatahari * min(mie, 1.2);
                return half4(udara * pekat, 1 - pekat);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
