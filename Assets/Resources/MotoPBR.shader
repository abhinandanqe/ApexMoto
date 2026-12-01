Shader "ApexMoto/RealisticPBR"
{
    Properties
    {
        _MainTex ("Albedo Texture", 2D) = "white" {}
        _Color ("Base Color", Color) = (1, 1, 1, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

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
                UNITY_FOG_COORDS(3)
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Metallic;
            float _Smoothness;
            fixed4 _EmissionColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 L = normalize(float3(0.45, 0.80, 0.35));
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 H = normalize(L + V);
                float3 R = reflect(-V, N);

                fixed4 tex = tex2D(_MainTex, i.uv);
                float3 albedo = tex.rgb * _Color.rgb;
                float3 diffuseCol = albedo * (1.0 - _Metallic * 0.85);
                float3 specTint = lerp(float3(0.04, 0.04, 0.04), albedo, _Metallic);

                float ndotl = saturate(dot(N, L));
                float hemi = N.y * 0.5 + 0.5;
                float3 envSky = lerp(float3(0.14, 0.14, 0.16), float3(0.48, 0.58, 0.72), hemi);

                float shininess = lerp(8.0, 160.0, _Smoothness);
                float spec = pow(saturate(dot(N, H)), shininess) * lerp(0.2, 1.4, _Smoothness);
                float fresnel = pow(1.0 - saturate(dot(N, V)), 4.0);
                float3 envReflect = lerp(float3(0.16, 0.17, 0.20), float3(0.65, 0.76, 0.90), saturate(R.y * 0.5 + 0.5));

                float3 lit = diffuseCol * (envSky * 0.65 + float3(1.05, 0.98, 0.90) * ndotl * 0.90);
                lit += specTint * envReflect * (0.35 + fresnel * 0.65) * (_Smoothness * 1.15);
                lit += lerp(specTint, float3(1, 0.97, 0.92), 0.5) * spec;
                lit += _EmissionColor.rgb;

                fixed4 col = fixed4(lit, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}