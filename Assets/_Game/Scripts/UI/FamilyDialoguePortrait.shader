Shader "Unseen Side/UI/Family Dialogue Portrait"
{
    Properties
    {
        [PerRendererData] _MainTex ("Portrait", 2D) = "white" {}
        _PortraitAspect ("Portrait Aspect", Float) = 1
        _BlueLight ("Background Light", Color) = (.866, .899, .951, 1)
        _BlueShade ("Background Shade", Color) = (.735, .791, .884, 1)
        _Nameplate ("Nameplate", Color) = (1, .834, .384, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Attributes { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float _PortraitAspect;
            fixed4 _BlueLight, _BlueShade, _Nameplate;

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                const float width = 1172.0 / 467.0;
                float2 p = float2(i.uv.x * width, i.uv.y);
                float2 center = p - float2(.5, .5);
                float circleDistance = length(center);
                float pillDistance = distance(p, float2(clamp(p.x, .53, width - .18), .5));
                float circleEdge = max(fwidth(circleDistance), .001);
                float pillEdge = max(fwidth(pillDistance), .001);
                float circle = 1.0 - smoothstep(.497 - circleEdge, .497, circleDistance);
                float pill = 1.0 - smoothstep(.177 - pillEdge, .177, pillDistance);
                float2 photoScale = float2(min(1, 1 / _PortraitAspect), min(1, _PortraitAspect));
                fixed3 photo = tex2D(_MainTex, saturate(.5 + center * photoScale)).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    float3 srgb = LinearToGammaSpace(photo);
                #else
                    float3 srgb = photo;
                #endif
                float green = srgb.g - max(srgb.r, srgb.b);
                float keyed = smoothstep(.09, .20, green);
                fixed3 blue = lerp(_BlueLight.rgb, _BlueShade.rgb, saturate(length(center) * 1.48));
                fixed3 face = lerp(photo, blue, keyed);
                float label = pill * (1 - circle);
                float opacity = saturate(circle + label);
                fixed3 rgb = face * circle + _Nameplate.rgb * label;
                return fixed4(rgb * i.color.rgb * i.color.a, opacity * i.color.a);
            }
            ENDCG
        }
    }
}
