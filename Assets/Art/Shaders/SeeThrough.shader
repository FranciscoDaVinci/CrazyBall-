Shader "CrazyBall/SeeThrough"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Glossiness ("Smoothness", Range(0, 1)) = 0
        _GhostColor ("Ghost Color", Color) = (0.5, 0.5, 0.52, 0.22)
        _GhostSmoothness ("Ghost Smoothness", Range(0, 1)) = 0.1
        _Fade ("Fade", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            ZWrite On
            ColorMask 0
        }

        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _GhostColor;
        half _Metallic;
        half _Glossiness;
        half _GhostSmoothness;
        half _Fade;

        struct Input
        {
            float2 uv_MainTex;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 solid = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = lerp(solid.rgb, _GhostColor.rgb, _Fade);
            o.Metallic = lerp(_Metallic, 0, _Fade);
            o.Smoothness = lerp(_Glossiness, _GhostSmoothness, _Fade);
            o.Alpha = lerp(1, _GhostColor.a, _Fade);
        }
        ENDCG

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            fixed4 _GhostColor;
            half _Fade;

            static const float Pattern[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            struct v2f
            {
                V2F_SHADOW_CASTER;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half alpha = lerp(1, _GhostColor.a, _Fade);
                int x = (int)fmod(i.pos.x, 4);
                int y = (int)fmod(i.pos.y, 4);
                clip(alpha - (Pattern[y * 4 + x] + 0.5) / 16.0);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
