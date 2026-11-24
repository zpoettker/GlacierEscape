Shader "Custom/IceFlat"
{
    Properties
    {
        _MainTex ("Ice Mask (set by IceGrid)", 2D) = "white" {}
        _ColorA ("Gradient Top-Left", Color) = (0.1725, 0.2902, 0.6039, 1)
        _ColorB ("Gradient Bottom-Right", Color) = (0.2275, 0.1412, 0.4, 1)
        _Threshold ("Edge Threshold", Range(0, 1)) = 0.5
        _EdgeSoft ("Edge Softness", Range(0.5, 4)) = 1.2
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _ColorA, _ColorB;
            float _Threshold, _EdgeSoft;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float m = tex2D(_MainTex, i.uv).a;

                float w = max(fwidth(m) * _EdgeSoft * 0.5, 0.0001);
                float a = smoothstep(_Threshold - w, _Threshold + w, m);

                float t = saturate((i.uv.x + (1.0 - i.uv.y)) * 0.5);
                fixed3 c = lerp(_ColorA.rgb, _ColorB.rgb, t);

                return fixed4(c, a);
            }
            ENDCG
        }
    }
}
