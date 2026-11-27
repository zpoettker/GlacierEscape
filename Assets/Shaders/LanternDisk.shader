Shader "Custom/LanternDisk"
{
    Properties
    {
        _CenterColor ("Center Color", Color) = (0.851, 0.541, 0.306, 1)
        _EdgeColor ("Edge Color", Color) = (0.890, 0.698, 0.400, 1)
        _Alpha ("Opacity", Range(0, 1)) = 0.85
        _EdgeSoftness ("Edge Softness", Range(0.02, 1)) = 0.3
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-200" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _CenterColor, _EdgeColor;
            float _Alpha, _EdgeSoftness;
            float4 _MapInfo;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 p : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);

                o.p = v.vertex.xz * 2.0;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float r = length(i.p);
                if (r >= 1.0) discard;
                if (_MapInfo.z > 0.0 && length(i.world.xz - _MapInfo.xy) > _MapInfo.z) discard;

                fixed3 c = lerp(_CenterColor.rgb, _EdgeColor.rgb, smoothstep(0.0, 1.0, r));

                float a = _Alpha * (1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, r));

                return fixed4(c, a);
            }
            ENDCG
        }
    }
}
