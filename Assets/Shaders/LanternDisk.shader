// Draws the lantern glow on a flattened Cylinder: a flat disc with a soft edge and an
// optional brighter rim. The shape comes from the object-space position, so there is no
// texture or UV mapping involved. Tune everything on the material in the Inspector.
Shader "Custom/LanternDisk"
{
    Properties
    {
        _Color ("Glow Color", Color) = (1, 0.65, 0.25, 1)
        _CenterAlpha ("Center Alpha", Range(0, 1)) = 0.3
        _InnerAlpha ("Inner Alpha", Range(0, 1)) = 0.2
        _RimAlpha ("Rim Alpha", Range(0, 1)) = 0.8
        _RimStart ("Rim Start", Range(0.5, 0.98)) = 0.88
        _EdgeSoftness ("Edge Softness", Range(0.005, 0.2)) = 0.05
        _Bands ("Bands (0 = smooth)", Range(0, 8)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            // Additive: adds light on top of what is underneath, so it glows instead of covering.
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _CenterAlpha, _InnerAlpha, _RimAlpha, _RimStart, _EdgeSoftness, _Bands;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 p : TEXCOORD0;   // position on the disc, -1..1 (1 = edge)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // A Unity cylinder has radius 0.5, so doubling x/z gives -1..1 across the disc.
                o.p = v.vertex.xz * 2.0;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float r = length(i.p);

                float fill = lerp(_CenterAlpha, _InnerAlpha, smoothstep(0.0, 1.0, r / _RimStart));
                if (_Bands > 0.5) fill = floor(fill * _Bands + 0.5) / _Bands;

                float rimIn = smoothstep(_RimStart, _RimStart + (1.0 - _RimStart) * 0.5, r);
                float a = lerp(fill, _RimAlpha, rimIn);
                a *= 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, r);
                if (r >= 1.0) a = 0;

                return fixed4(_Color.rgb, a);
            }
            ENDCG
        }
    }
}
