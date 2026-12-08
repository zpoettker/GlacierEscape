Shader "Custom/StaffGlow"
{
    Properties
    {
        _Color ("Glow Color", Color) = (1, 0.55, 0.15, 1)
        _Intensity ("Strength", Range(0, 2)) = 0.8
        _Beam ("Beam Shape", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Intensity, _Beam;

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float a;
                if (_Beam > 0.5)
                {
                    float across = saturate(1.0 - abs(p.x));
                    float ends = saturate((1.0 - abs(p.y)) * 8.0);
                    a = across * across * ends;
                }
                else
                {
                    float round = saturate(1.0 - length(p));
                    a = round * round;
                }
                return fixed4(_Color.rgb, a * _Intensity);
            }
            ENDCG
        }
    }
}
