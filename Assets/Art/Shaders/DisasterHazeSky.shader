Shader "Rimbara/Disaster Haze Sky"
{
    Properties
    {
        [HDR] _SkyTint ("Horizon haze", Color) = (0.33, 0.31, 0.27, 1)
        _GroundColor ("Ground haze", Color) = (0.22, 0.21, 0.18, 1)
        _Exposure ("Exposure", Range(0, 4)) = 1
        _AtmosphereThickness ("Haze falloff", Range(0.2, 8)) = 1.8
        _ZenithDarkening ("Zenith darkening", Range(0, 1)) = 0.42
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            float4 _SkyTint;
            float4 _GroundColor;
            float _Exposure;
            float _AtmosphereThickness;
            float _ZenithDarkening;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float exposure = max(_Exposure, 0.0001);
                float3 horizon = _SkyTint.rgb * exposure;
                float3 zenith = horizon * (1.0 - saturate(_ZenithDarkening));
                float3 ground = _GroundColor.rgb * exposure;

                float up = saturate(dir.y);
                float t = pow(up, max(_AtmosphereThickness, 0.0001));
                float3 color = lerp(horizon, zenith, t);

                float below = saturate(-dir.y * 6.0);
                color = lerp(color, ground, below);

                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
