// Stage and solid logo of the boot animation. Logo space: circle radius ~1, centre at the origin.
Shader "Unseen Side/Logo AW"
{
    Properties
    {
        [NoScaleOffset] _Logo ("Logo (R tajam, G lembut, B lebar)", 2D) = "black" {}
        _Night ("Latar awal", Color) = (.012, .027, .067, 1)
        _Paper ("Latar terang", Color) = (.957, .965, .984, 1)
        _Ink ("Warna logo", Color) = (.035, .086, .192, 1)
        _Glow ("Cahaya", Color) = (.25, .62, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Logo); SAMPLER(sampler_Logo);
            CBUFFER_START(UnityPerMaterial)
            half4 _Night, _Paper, _Ink, _Glow;
            CBUFFER_END
            float4 _LogoBeat; // time, flash, fade start, fade length
            float4 _LogoLand; // settle start, sweep, settle length, first angle
            float _LogoDim;
            struct V { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            V Vert(float3 v : POSITION)
            {
                V o; float3 w = TransformObjectToWorld(v);
                o.pos = TransformWorldToHClip(w); o.p = w.xy; return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float t = _LogoBeat.x, since = t - _LogoBeat.y;
                float fade = smoothstep(0, 1, (t - _LogoBeat.z) / _LogoBeat.w);
                float r = length(i.p);
                // The logo swells on the impact, then keeps drifting slowly towards the viewer.
                float scale = since > 0 ? 1 + .075 * exp(-7 * since) * saturate(since * 30) + .018 * since + .05 * fade : 1;
                float2 q = i.p / scale;
                half3 m = SAMPLE_TEXTURE2D(_Logo, sampler_Logo, q / 2.4 + .5).rgb;

                // Solid shape follows the landing particles around the circle.
                float turn = frac((_LogoLand.w - atan2(i.p.y, i.p.x)) / TWO_PI);
                float landed = _LogoLand.x + turn * _LogoLand.y + _LogoLand.z;
                float solid = smoothstep(landed - .26, landed + .06, t);

                float charge = smoothstep(1.2, _LogoBeat.y, t);
                half3 night = _Night.rgb * (1.25 + .5 * charge) + _Glow.rgb * (.035 + .07 * charge) * exp(-r * r * .55);
                night += _Glow.rgb * m.b * solid * .22 + _Glow.rgb * m.g * solid * .12;
                night = lerp(night, 1.12, m.r * solid);

                // Impact: a disc of light opens and turns the logo into its real colours.
                float reach = 4.6 * (1 - pow(1 - saturate(since / .85), 3));
                float day = since > 0 ? smoothstep(reach + .012, reach - .012, r) : 0;
                half3 paper = _Paper.rgb * (1 - .045 * saturate(r * r * .12));
                float echo = 3.6 * (1 - pow(1 - saturate((since - .1) / 1.15), 3));
                paper = lerp(paper, _Glow.rgb, .20 * exp(-pow((r - echo) * 16, 2)) * saturate(1 - (since - .1) / 1.1) * step(.1, since));
                float band = (q.x + q.y * .45) * .75 - lerp(-1.7, 1.9, saturate((since - .55) / .75));
                half3 ink = lerp(half3(1.2, 1.25, 1.35), half3(.05, .30, .95), smoothstep(0, .20, since));
                ink = lerp(ink, _Ink.rgb, smoothstep(.12, .55, since)) + _Glow.rgb * .42 * exp(-band * band * 46);
                float leave = smoothstep(0, .62, fade);
                float shape = lerp(m.r, m.g, leave * .8) * (1 - leave);
                paper = lerp(paper, ink, shape);
                half3 c = lerp(night, paper, day);
                float rim = since > 0 ? exp(-abs(r - reach) * 20) * saturate(1 - since / .8) : 0;
                c += (_Glow.rgb * 1.6 + .7) * rim;
                c += 1.5 * exp(-r * r * 1.3) * smoothstep(-.10, 0, since) * exp(-max(since, 0) * 11);
                // Leave through deep blue instead of a flat grey.
                c = lerp(c, half3(.05, .17, .58) * (.55 + .75 * exp(-r * r * .3)), smoothstep(.18, .68, fade));
                c = lerp(c, _Night.rgb, smoothstep(.5, 1, fade));
                return half4(c * _LogoDim, 1);
            }
            ENDHLSL
        }
    }
}
