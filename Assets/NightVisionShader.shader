
Shader "Custom/NightVision"
{
    Properties
    {
        _MainTex ("Camera Texture", 2D) = "white" {}
        _Brightness ("Brightness", Range(1, 3)) = 1.5
        _Noise ("Noise", Range(0, 0.1)) = 0.012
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
            float _Brightness;
            float _Noise;

            fixed4 frag(v2f_img i) : SV_Target
            {
                // ภาพสีปกติจากกล้อง
                fixed4 col = tex2D(_MainTex, i.uv);

                // เพิ่มความสว่างโดยไม่เปลี่ยนสี
                col.rgb = saturate(col.rgb * _Brightness);

                // Noise แบบกล้องวงจรปิด
                float2 pixel = floor(i.uv * _ScreenParams.xy);

                float noise = frac(
                    sin(dot(
                        pixel + floor(_Time.y * 12),
                        float2(12.9898, 78.233)
                    )) * 43758.5453
                ) - 0.5;

                col.rgb = saturate(col.rgb + noise * _Noise);

                return col;
            }

            ENDCG
        }
    }
}
