Shader "Custom/MapWall"
{
    Properties
    {
        _ColorA ("Gradient Top-Left", Color) = (0.1725, 0.2902, 0.6039, 1)
        _ColorB ("Gradient Bottom-Right", Color) = (0.2275, 0.1412, 0.4, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }

        Pass
        {
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ColorA, _ColorB;
            fixed4 _WallColorA, _WallColorB;
            float4 _MapInfo;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.world.xz - _MapInfo.xy;
                if (length(p) < _MapInfo.z) discard;

                float2 uv = p / max(_MapInfo.w, 0.01) + 0.5;
                float t = saturate((uv.x + (1.0 - uv.y)) * 0.5);
                fixed4 a = _WallColorA.a > 0.5 ? _WallColorA : _ColorA;
                fixed4 b = _WallColorB.a > 0.5 ? _WallColorB : _ColorB;
                return fixed4(lerp(a.rgb, b.rgb, t), 1);
            }
            ENDCG
        }
    }
}
