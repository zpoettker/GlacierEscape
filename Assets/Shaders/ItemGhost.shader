Shader "Custom/ItemGhost"
{
    Properties
    {
        _MainTex ("Item Texture", 2D) = "white" {}
        _ItemColor ("Item Color", Color) = (1, 0.7, 0.3, 1)
        _Tint ("Ice Tint", Color) = (0, 0, 0, 1)
        _Mix ("Tint Amount", Range(0, 1)) = 1
        _Blur ("Blur Size", Range(0, 0.6)) = 0.25
        _Alpha ("Opacity", Range(0, 1)) = 0.7
        _Pad ("Padding (set by Item)", Float) = 1.8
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

            sampler2D _MainTex;
            fixed4 _ItemColor, _Tint;
            float _Mix, _Blur, _Alpha, _Pad;

            float4 Tap (float2 uv)
            {
                float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0)) * _ItemColor;
                return float4(c.rgb * c.a, c.a) * inside;
            }

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 uv = (i.uv - 0.5) * _Pad + 0.5;

                float4 sum = Tap(uv);
                float weight = 1.0;

                for (int k = 0; k < 12; k++)
                {
                    float a = k * (6.2831853 / 12.0);
                    float2 dir = float2(cos(a), sin(a));
                    sum += Tap(uv + dir * _Blur);
                    sum += Tap(uv + dir * _Blur * 0.5);
                    weight += 2.0;
                }

                float alpha = sum.a / weight;
                float3 rgb = sum.rgb / max(sum.a, 0.0001);
                rgb = lerp(rgb, _Tint.rgb, _Mix);

                return fixed4(rgb, alpha * _Alpha);
            }
            ENDCG
        }
    }
}
