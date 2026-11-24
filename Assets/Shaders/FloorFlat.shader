Shader "Custom/FloorFlat"
{
    Properties
    {
        _CenterColor ("Center Color", Color) = (0.1647, 0.1882, 0.4392, 1)
        _EdgeColor ("Edge Color", Color) = (0.1059, 0.1216, 0.2706, 1)
        _Radius ("Gradient Radius", Float) = 8
        _OutColor ("Out Of Fuel Color", Color) = (0.0706, 0.0824, 0.1843, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _CenterColor, _EdgeColor, _OutColor;
            float _Radius;
            float4 _LanternWorldPos;
            float _LanternOut;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float d = length(i.worldPos.xz - _LanternWorldPos.xz) / max(_Radius, 0.01);
                float t = smoothstep(0.0, 1.0, saturate(d));
                fixed3 lit = lerp(_CenterColor.rgb, _EdgeColor.rgb, t);

                return fixed4(_LanternOut > 0.5 ? _OutColor.rgb : lit, 1);
            }
            ENDCG
        }
    }
}
