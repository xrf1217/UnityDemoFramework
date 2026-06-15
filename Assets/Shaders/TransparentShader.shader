Shader "Custom/TransparentShader"
{
    Properties
    {
        _Color ("Color Tint", Color) = (1,1,1,0.1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}

        [Header(Reflection)]
        _CubeMap ("Reflection Cubemap", Cube) = "" {}
        _ReflectStrength ("Reflection Strength", Range(0,1)) = 0.5

        [Header(Refraction)]
        _RefractionStrength ("Refraction Strength", Range(0,0.5)) = 0.1
        _IOR ("Index of Refraction", Range(1.0, 2.5)) = 1.5

        [Header(Fresnel)]
        _FresnelPower ("Fresnel Power", Range(0.1, 5)) = 2.0
        _FresnelStrength ("Fresnel Strength", Range(0, 1)) = 0.8

        [Header(Specular)]
        _SpecColor ("Specular Color", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.95
        _SpecularPower ("Specular Power", Range(1, 128)) = 64
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        LOD 300
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        // Grab the screen behind for refraction
        GrabPass { "_GrabTexture" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;

            samplerCUBE _CubeMap;
            float _ReflectStrength;

            sampler2D _GrabTexture;
            float4 _GrabTexture_TexelSize;
            float _RefractionStrength;
            float _IOR;

            float _FresnelPower;
            float _FresnelStrength;

            float4 _SpecColor;
            float _Glossiness;
            float _SpecularPower;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float4 grabPos : TEXCOORD3;
                float3 worldViewDir : TEXCOORD4;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = normalize(UnityObjectToWorldNormal(v.normal));
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.grabPos = ComputeGrabScreenPos(o.pos);
                o.worldViewDir = normalize(WorldSpaceViewDir(v.vertex));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 worldNormal = normalize(i.worldNormal);
                float3 viewDir = normalize(i.worldViewDir);

                // === Fresnel ===
                float fresnel = pow(1.0 - saturate(dot(viewDir, worldNormal)), _FresnelPower);
                fresnel = saturate(fresnel * _FresnelStrength);

                // === Refraction ===
                float3 refracted = refract(-viewDir, worldNormal, 1.0 / _IOR);
                float2 grabUV = i.grabPos.xy / i.grabPos.w + refracted.xy * _RefractionStrength;
                fixed4 refractedColor = tex2D(_GrabTexture, grabUV);

                // === Reflection ===
                float3 reflected = reflect(-viewDir, worldNormal);
                fixed4 reflectionColor = texCUBE(_CubeMap, reflected);

                // === Specular (Blinn-Phong) ===
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 halfDir = normalize(viewDir + lightDir);
                float spec = pow(saturate(dot(worldNormal, halfDir)), _SpecularPower);
                fixed4 specular = _SpecColor * spec * _Glossiness;

                // === Combine ===
                fixed4 albedo = tex2D(_MainTex, i.uv) * _Color;

                // Mix refraction and reflection based on fresnel
                fixed4 result;
                result.rgb = lerp(refractedColor.rgb, reflectionColor.rgb, fresnel * _ReflectStrength);
                result.rgb += albedo.rgb * (1.0 - fresnel);
                result.rgb += specular.rgb;

                // Alpha: base transparency + fresnel reflection boost
                result.a = saturate(albedo.a + fresnel * _ReflectStrength);

                return result;
            }
            ENDCG
        }
    }
    FallBack "Transparent/Diffuse"
}
