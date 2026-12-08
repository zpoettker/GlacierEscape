Shader "Custom/ItemGhost"
{
    Properties
    {
        _Tint ("Color", Color) = (0, 0, 0, 1)
        _Alpha ("Opacity", Range(0, 1)) = 0.7
        _Softness ("Blur Softness", Range(0.05, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Tint;
            float _Alpha, _Softness;

            fixed4 frag (v2f_img i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2.0;
                float a = 1.0 - smoothstep(1.0 - _Softness, 1.0, d);
                a = pow(a, 1.5);
                return fixed4(_Tint.rgb, a * _Alpha);
            }
            ENDCG
        }
    }
}
