Shader "Custom/Vignette"
{
    Properties
    {
        _MainTex ("Screen", 2D) = "white" {}
        _Color ("Vignette Color", Color) = (0.043, 0.055, 0.141, 1)
        _Radius ("Clear Radius", Range(0, 1.5)) = 0.45
        _Softness ("Softness", Range(0.05, 1.5)) = 0.7
        _Strength ("Edge Darkness", Range(0, 1)) = 0.7
        _OutStrength ("Out Of Fuel Darkness", Range(0, 1)) = 0.9
        _SunFeather ("Sun Spot Edge Softness", Range(0.05, 1.5)) = 0.4
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _Radius, _Softness, _Strength, _OutStrength, _SunFeather;
            float4 _Center;
            float4 _SunCenter;
            float4 _SunRadius;
            float _Aspect;
            float _Out;

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);

                float2 d = i.uv - _Center.xy;
                d.x *= _Aspect;
                float r = length(d);

                float vignette = smoothstep(_Radius, _Radius + _Softness, r) * _Strength;
                float a = lerp(vignette, _OutStrength, _Out);

                float2 sunOffset = i.uv - _SunCenter.xy;
                sunOffset.x *= _Aspect;
                float e = length(sunOffset / max(_SunRadius.xy, float2(0.0001, 0.0001)));
                float sunMask = 1.0 - smoothstep(1.0, 1.0 + _SunFeather, e);
                a *= 1.0 - sunMask * _Out;

                col.rgb = lerp(col.rgb, _Color.rgb, a);
                return col;
            }
            ENDCG
        }
    }
}
