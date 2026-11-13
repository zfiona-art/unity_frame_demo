Shader "Custom/ToonWithHighlight_Fresnel_Normal_URP"
{
    Properties
    {
        // =============================
        // 基础贴图与颜色
        // =============================
        _MainTex ("基础贴图（RGB）", 2D) = "white" {}
        _Color ("主颜色", Color) = (1,1,1,1)

        // =============================
        // 法线贴图（新增）
        // =============================
        [Normal]
        _NormalMap ("法线贴图", 2D) = "bump" {}
        _NormalStrength ("法线强度", Range(0,2)) = 1

        // =============================
        // 阴影
        // =============================
        _ShadowColor ("阴影颜色", Color) = (0.5,0.5,0.5,1)
        _ShadowThreshold ("阴影阈值", Range(0,1)) = 0.5
        _ShadowSmoothness ("阴影平滑度", Range(0,0.5)) = 0.1

        // =============================
        // 高光（HDR颜色，原强度逻辑）
        // =============================
        _HighlightColor ("高光颜色(HDR)", Color) = (1,1,1,1)
        _HighlightSize ("高光面积", Range(0,1)) = 0.1
        _HighlightSmoothness ("高光平滑度", Range(0,0.3)) = 0.05
        _HighlightIntensity ("高光强度", Range(0,2)) = 1

        // =============================
        // 描边
        // =============================
        _OutlineColor ("描边颜色", Color) = (0,0,0,1)
        _Outline ("描边宽度", Range(0.0,0.2)) = 0.005

        // =============================
        // 菲涅尔（HDR + 强度）
        // =============================
        _FresnelColor ("菲涅尔颜色(HDR)", Color) = (1,1,1,1)
        _FresnelIntensity ("菲涅尔强度", Range(0,10)) = 1
        _FresnelPower ("菲涅尔宽度", Range(0.1,10)) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"
        }

        // =============================
        // 描边 Pass（不使用法线贴图，保持原逻辑）
        // =============================
        Pass
        {
            Name "OUTLINE"
            Tags
            {
                "LightMode"="MyOutline"
            }

            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _NormalStrength;
                float4 _ShadowColor;
                float _ShadowThreshold;
                float _ShadowSmoothness;
                float4 _HighlightColor;
                float _HighlightSize;
                float _HighlightSmoothness;
                float _HighlightIntensity;
                float4 _FresnelColor;
                float _FresnelIntensity;
                float _FresnelPower;
                float _Outline;
                float4 _OutlineColor;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                float3 normalVS = TransformWorldToViewDir(normalWS);
                float4 posCS = TransformObjectToHClip(v.positionOS);
                posCS.xy += normalVS.xy * _Outline * 100.0;
                o.positionHCS = posCS;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }

        // =============================
        // 主 Pass：Toon + 法线贴图 + 高光 + 菲涅尔
        // =============================
        Pass
        {
            Name "FORWARD"
            Tags
            {
                "LightMode"="UniversalForward"
            }

            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT; // ★ 法线贴图必须
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 tangentWS : TEXCOORD2;
                float3 bitangentWS : TEXCOORD3;
                float3 viewDirWS : TEXCOORD4;
                float3 lightDirWS : TEXCOORD5;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _NormalStrength;
                float4 _ShadowColor;
                float _ShadowThreshold;
                float _ShadowSmoothness;
                float4 _HighlightColor;
                float _HighlightSize;
                float _HighlightSmoothness;
                float _HighlightIntensity;
                float4 _FresnelColor;
                float _FresnelIntensity;
                float _FresnelPower;
                float _Outline;
                float4 _OutlineColor;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(v.positionOS);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);

                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = TransformObjectToWorldDir(v.tangentOS.xyz);
                o.bitangentWS = cross(o.normalWS, o.tangentWS) * v.tangentOS.w;

                float3 worldPos = TransformObjectToWorld(v.positionOS).xyz;
                o.viewDirWS = GetWorldSpaceViewDir(worldPos);

                Light mainLight = GetMainLight();
                o.lightDirWS = mainLight.direction;

                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                // =============================
                // 法线贴图计算（核心新增）
                // =============================
                float3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                normalTS.xy *= _NormalStrength;

                float3x3 TBN = float3x3(
                    normalize(i.tangentWS),
                    normalize(i.bitangentWS),
                    normalize(i.normalWS)
                );

                float3 N = normalize(mul(normalTS, TBN));

                float3 L = normalize(i.lightDirWS);
                float3 V = normalize(i.viewDirWS);

                float4 baseCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color;

                // =============================
                // Toon 阴影
                // =============================
                float NdotL = dot(N, L);
                float shadowFactor = smoothstep(
                    _ShadowThreshold - _ShadowSmoothness,
                    _ShadowThreshold + _ShadowSmoothness,
                    NdotL
                );

                float3 lighting = lerp(_ShadowColor.rgb, GetMainLight().color, shadowFactor);

                // =============================
                // 高光（HDR）
                // =============================
                float3 H = normalize(L + V);
                float NdotH = dot(N, H);
                float highlight = smoothstep(
                    1.0 - _HighlightSize - _HighlightSmoothness,
                    1.0 - _HighlightSize + _HighlightSmoothness,
                    NdotH
                ) * _HighlightIntensity;

                lighting += _HighlightColor.rgb * highlight;

                // =============================
                // 菲涅尔（HDR + 强度）
                // =============================
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                lighting += _FresnelColor.rgb * fresnel * _FresnelIntensity;

                // =============================
                // 输出
                // =============================
                return float4(baseCol.rgb * lighting, baseCol.a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}