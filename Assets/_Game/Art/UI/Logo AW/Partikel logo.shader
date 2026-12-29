// Every particle is a function of time: it streams in, orbits, then lands on its own point of the logo.
Shader "Unseen Side/Partikel Logo"
{
    Properties
    {
        [HDR] _Gold ("Aliran emas", Color) = (1, .66, .18, 1)
        [HDR] _Blue ("Aliran biru", Color) = (.16, .55, 1, 1)
        [HDR] _White ("Aliran putih", Color) = (.72, .86, 1, 1)
        _Ink ("Serpihan navy", Color) = (.035, .086, .192, 1)
        _Size ("Ukuran", Float) = .0115
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Gold, _Blue, _White, _Ink;
            float _Size;
            CBUFFER_END
            float4 _LogoBeat, _LogoLand;
            float4 _LogoSpin; // start speed, acceleration, orbit radius, tilt
            float _LogoDim;
            struct A { float3 target : POSITION; float4 corner : TEXCOORD0; float4 path : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; half4 color : TEXCOORD1; };

            float Turned(float t) { return _LogoSpin.x * t + .5 * _LogoSpin.y * t * t; }
            float Speed(float t) { return _LogoSpin.x + _LogoSpin.y * t; }

            float3 Orbit(float3 target, float4 seed, float4 path, float t)
            {
                float arrive = path.x, settle = path.y, stream = path.z, last = path.w;
                float2 s = seed.zw;
                float x = saturate((t - settle) / _LogoLand.z);
                float away = max(0, arrive - t);
                float angle = t < arrive ? Turned(arrive) - Speed(arrive) / 3 * log(1 + 3 * away)
                    : t < settle ? Turned(t) : Turned(settle) + Speed(settle) * _LogoLand.z * (x - .5 * x * x);
                angle += last;
                float jitter = (s.x - .5) * (s.y - .5);
                float ring = _LogoSpin.z + jitter * .42 * (1 + 2.2 * away) + 2.7 * pow(away, 1.35);
                float ease = x * x * (3 - 2 * x);
                float radius = lerp(ring, length(target.xy), ease) - .10 * sin(x * PI) * x;
                float3 p = float3(cos(angle), sin(angle), 0) * radius;
                p.z = (s.y - .5) * .16 * (1 - ease) * (1 + away * 3);
                // Three tilted rings close into one flat circle.
                float tilt = _LogoSpin.w * (1 - smoothstep(1.15, 2.45, t)) * (stream == 1 ? -.85 : 1);
                float a = stream * 1.0472 + .35 + t * .25; float3 axis = float3(cos(a), sin(a), 0);
                return p * cos(tilt) + cross(axis, p) * sin(tilt) + axis * dot(axis, p) * (1 - cos(tilt));
            }

            V Vert(A v)
            {
                V o; float t = _LogoBeat.x, since = t - _LogoBeat.y; float2 s = v.corner.zw;
                float3 now = Orbit(v.target, v.corner, v.path, t), before = Orbit(v.target, v.corner, v.path, t - .028);
                float land = saturate((t - v.path.y) / _LogoLand.z);
                half3 stream = v.path.z == 0 ? _Gold.rgb : v.path.z == 1 ? _Blue.rgb : _White.rgb;
                float flicker = .75 + .5 * frac(s.x * 17 + s.y * 9 + t * (1 + s.x));
                half3 color = lerp(stream * flicker * 1.25, half3(1.12, 1.12, 1.12), smoothstep(.55, 1, land));
                // Many fine grains, a few bright ones.
                float size = _Size * lerp(.34 + 1.5 * pow(s.x, 7), .72, land);
                float alpha = lerp(.62, .9, land) * smoothstep(0, .12, t) * (1 - smoothstep(.08, .34, t - v.path.y - _LogoLand.z));
                float cover = .15;
                if (since > 0)
                {
                    // One in seven bursts out with the shock wave.
                    float go = step(s.x, .15), life = .75 + s.y * .7, push = (.35 + 2.1 * frac(s.x * 71.3)) * (1 - exp(-2.6 * since));
                    float2 dir = normalize(v.target.xy + 1e-4);
                    dir = normalize(dir + float2(-dir.y, dir.x) * (.55 * since + .3 * (s.y - .5)));
                    now = float3(dir * (length(v.target.xy) + push), 0); before = now - float3(dir * .05 * exp(-2.6 * since), 0);
                    size = _Size * (.7 + 1.5 * frac(s.y * 37)) * saturate(1 - since / life) * go;
                    color = v.path.z == 0 ? _Gold.rgb : v.path.z == 1 ? _Blue.rgb : lerp(_Blue.rgb * .45, _Ink.rgb, .4);
                    alpha = go * (1 - smoothstep(_LogoBeat.z - .3, _LogoBeat.z + .2, t)); cover = 1;
                }
                float4 a = TransformWorldToHClip(now), b = TransformWorldToHClip(before);
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 d = (a.xy / a.w - b.xy / max(b.w, .05)) * float2(aspect, 1);
                float span = length(d); float2 along = span > 1e-5 ? d / span : float2(1, 0);
                span = min(span, .34);
                float2 unit = abs(UNITY_MATRIX_P._m11) / max(a.w, .15);
                float width = max(size * unit.y, size > 0 ? 1.5 / _ScreenParams.y : 0);
                float2 side = float2(-along.y, along.x);
                float2 offset = side * v.corner.y * width + along * (v.corner.x > 0 ? width : -width - span);
                a.xy += offset / float2(aspect, 1) * a.w;
                if (a.w < .15 || alpha * size <= 0) a = float4(2, 2, 2, 1);
                o.pos = a; o.uv = float3(v.corner.xy, saturate(span / (width * 4 + 1e-5)));
                // Long streaks spread the same light over more pixels.
                alpha *= lerp(1, .42, saturate(span / .12));
                o.color = half4(color * alpha, alpha * cover) * _LogoDim; return o;
            }
            half4 Frag(V i) : SV_Target
            {
                // A soft round dot at rest, a tapered comet in motion.
                float dot2 = saturate(1 - dot(i.uv.xy, i.uv.xy));
                float along = saturate(i.uv.x * .5 + .5), across = saturate(1 - i.uv.y * i.uv.y / max(along, .02));
                float comet = across * along * along * saturate((1 - along) * 9) * 1.7;
                return i.color * lerp(dot2 * dot2 * 1.5, comet, i.uv.z);
            }
            ENDHLSL
        }
    }
}
