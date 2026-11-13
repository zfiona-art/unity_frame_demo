// Made with Amplify Shader Editor v1.9.3.2
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "Vfx/Effect"
{
    Properties
    {
        [HideInInspector] _EmissionColor("Emission Color", Color) = (1,1,1,1)
        [HideInInspector] _AlphaCutoff("Alpha Cutoff ", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.BlendMode)]_BlendMode("混合模式", Float) = 0
        [Enum(front,1,back,2,off,0)]_Cullmode("剔除模式", Int) = 0
        _Texture("主帖图", 2D) = "white" {}
        [Enum(off,0,on,1)]_UVoffset_customdate("UV偏移粒子控制", Int) = 0
        _Mask("遮罩贴图", 2D) = "white" {}
        [HDR]_TextureColor("主帖图颜色", Color) = (1,1,1,1)
        _speed_X("主帖图偏移速度X", Float) = 0
        _speed_Y("主帖图偏移速度Y", Float) = 0
        _UVwaveNoise("UV扰动噪声图", 2D) = "white" {}
        _WaveMask("扰动遮罩图", 2D) = "white" {}
        [Enum(off,0,on,1)]_UVwave_customdate("UV扰动粒子控制", Int) = 0
        _UVwave_power("扰动强度", Range( 0 , 1)) = 0
        _UVwave_X("UV扰动速度X", Float) = 0
        _UVwave_Y("UV扰动速度Y", Float) = 0
        _Texture_dissolve("溶解噪声图", 2D) = "white" {}
        [Enum(off,0,on,1)]_Disslove_customdate("溶解粒子控制", Int) = 0
        _Dissolve("溶解度", Range( -0.1 , 1.1)) = 0
        _Dissloveline("溶解边线宽度", Range( 0 , 1)) = 0
        [HDR]_DisslovelineColor("溶解边线颜色", Color) = (1,1,1,0)
        [HideInInspector] _texcoord( "", 2D ) = "white" {}


        //_TessPhongStrength( "Tess Phong Strength", Range( 0, 1 ) ) = 0.5
        //_TessValue( "Tess Max Tessellation", Range( 1, 32 ) ) = 16
        //_TessMin( "Tess Min Distance", Float ) = 10
        //_TessMax( "Tess Max Distance", Float ) = 25
        //_TessEdgeLength ( "Tess Edge length", Range( 2, 50 ) ) = 16
        //_TessMaxDisp( "Tess Max Displacement", Float ) = 25

        [HideInInspector][ToggleOff] _ReceiveShadows("Receive Shadows", Float) = 1.0
    }

    SubShader
    {
        LOD 0



        Tags
        {
            "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"
        }

        Cull [_Cullmode]
        AlphaToMask Off



        HLSLINCLUDE
        #pragma target 4.5
        #pragma prefer_hlslcc gles
        // ensure rendering platforms toggle list is visible

        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Filtering.hlsl"

        #ifndef ASE_TESS_FUNCS
        #define ASE_TESS_FUNCS

        float4 FixedTess(float tessValue)
        {
            return tessValue;
        }

        float CalcDistanceTessFactor(float4 vertex, float minDist, float maxDist, float tess, float4x4 o2w,
            float3 cameraPos)
        {
            float3 wpos = mul(o2w, vertex).xyz;
            float dist = distance(wpos, cameraPos);
            float f = clamp(1.0 - (dist - minDist) / (maxDist - minDist), 0.01, 1.0) * tess;
            return f;
        }

        float4 CalcTriEdgeTessFactors(float3 triVertexFactors)
        {
            float4 tess;
            tess.x = 0.5 * (triVertexFactors.y + triVertexFactors.z);
            tess.y = 0.5 * (triVertexFactors.x + triVertexFactors.z);
            tess.z = 0.5 * (triVertexFactors.x + triVertexFactors.y);
            tess.w = (triVertexFactors.x + triVertexFactors.y + triVertexFactors.z) / 3.0f;
            return tess;
        }

        float CalcEdgeTessFactor(float3 wpos0, float3 wpos1, float edgeLen, float3 cameraPos, float4 scParams)
        {
            float dist = distance(0.5 * (wpos0 + wpos1), cameraPos);
            float len = distance(wpos0, wpos1);
            float f = max(len * scParams.y / (edgeLen * dist), 1.0);
            return f;
        }

        float DistanceFromPlane(float3 pos, float4 plane)
        {
            float d = dot(float4(pos, 1.0f), plane);
            return d;
        }

        bool WorldViewFrustumCull(float3 wpos0, float3 wpos1, float3 wpos2, float cullEps, float4 planes[6])
        {
            float4 planeTest;
            planeTest.x = ((DistanceFromPlane(wpos0, planes[0]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos1, planes[0]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos2, planes[0]) > -cullEps) ? 1.0f : 0.0f);
            planeTest.y = ((DistanceFromPlane(wpos0, planes[1]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos1, planes[1]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos2, planes[1]) > -cullEps) ? 1.0f : 0.0f);
            planeTest.z = ((DistanceFromPlane(wpos0, planes[2]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos1, planes[2]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos2, planes[2]) > -cullEps) ? 1.0f : 0.0f);
            planeTest.w = ((DistanceFromPlane(wpos0, planes[3]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos1, planes[3]) > -cullEps) ? 1.0f : 0.0f) +
                ((DistanceFromPlane(wpos2, planes[3]) > -cullEps) ? 1.0f : 0.0f);
            return !all(planeTest);
        }

        float4 DistanceBasedTess(float4 v0, float4 v1, float4 v2, float tess, float minDist, float maxDist,
                               float4x4 o2w, float3 cameraPos)
        {
            float3 f;
            f.x = CalcDistanceTessFactor(v0, minDist, maxDist, tess, o2w, cameraPos);
            f.y = CalcDistanceTessFactor(v1, minDist, maxDist, tess, o2w, cameraPos);
            f.z = CalcDistanceTessFactor(v2, minDist, maxDist, tess, o2w, cameraPos);

            return CalcTriEdgeTessFactors(f);
        }

        float4 EdgeLengthBasedTess(float4 v0, float4 v1, float4 v2, float edgeLength, float4x4 o2w, float3 cameraPos,
                     float4 scParams)
        {
            float3 pos0 = mul(o2w, v0).xyz;
            float3 pos1 = mul(o2w, v1).xyz;
            float3 pos2 = mul(o2w, v2).xyz;
            float4 tess;
            tess.x = CalcEdgeTessFactor(pos1, pos2, edgeLength, cameraPos, scParams);
            tess.y = CalcEdgeTessFactor(pos2, pos0, edgeLength, cameraPos, scParams);
            tess.z = CalcEdgeTessFactor(pos0, pos1, edgeLength, cameraPos, scParams);
            tess.w = (tess.x + tess.y + tess.z) / 3.0f;
            return tess;
        }

        float4 EdgeLengthBasedTessCull(float4 v0, float4 v1, float4 v2, float edgeLength, float maxDisplacement,
                                float4x4 o2w, float3 cameraPos, float4 scParams, float4 planes[6])
        {
            float3 pos0 = mul(o2w, v0).xyz;
            float3 pos1 = mul(o2w, v1).xyz;
            float3 pos2 = mul(o2w, v2).xyz;
            float4 tess;

            if (WorldViewFrustumCull(pos0, pos1, pos2, maxDisplacement, planes))
            {
                tess = 0.0f;
            }
            else
            {
                tess.x = CalcEdgeTessFactor(pos1, pos2, edgeLength, cameraPos, scParams);
                tess.y = CalcEdgeTessFactor(pos2, pos0, edgeLength, cameraPos, scParams);
                tess.z = CalcEdgeTessFactor(pos0, pos1, edgeLength, cameraPos, scParams);
                tess.w = (tess.x + tess.y + tess.z) / 3.0f;
            }
            return tess;
        }
        #endif //ASE_TESS_FUNCS
        ENDHLSL


        Pass
        {

            Name "Forward"
            Tags
            {
                "LightMode"="UniversalForward"
            }

            Blend SrcAlpha [_BlendMode], One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Offset 0 , 0
            ColorMask RGBA



            HLSLPROGRAM
            #define _SURFACE_TYPE_TRANSPARENT 1
            #pragma multi_compile_instancing
            #define ASE_SRP_VERSION 101001


            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF

            #pragma multi_compile _ DOTS_INSTANCING_ON

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl"

            #define ASE_NEEDS_FRAG_COLOR


            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 ase_normal : NORMAL;
                half4 ase_color : COLOR;
                float4 ase_texcoord : TEXCOORD0;
                float4 ase_texcoord2 : TEXCOORD2;
                float4 ase_texcoord1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                #if defined(ASE_NEEDS_FRAG_WORLD_POSITION)
					float3 worldPos : TEXCOORD0;
                #endif
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR) && defined(ASE_NEEDS_FRAG_SHADOWCOORDS)
					float4 shadowCoord : TEXCOORD1;
                #endif
                #ifdef ASE_FOG
					float fogFactor : TEXCOORD2;
                #endif
                float4 ase_color : COLOR;
                float4 ase_texcoord3 : TEXCOORD3;
                float4 ase_texcoord4 : TEXCOORD4;
                float4 ase_texcoord5 : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _UVwaveNoise_ST;
                half4 _Texture_dissolve_ST;
                half4 _WaveMask_ST;
                half4 _DisslovelineColor;
                half4 _Texture_ST;
                half4 _Mask_ST;
                half4 _TextureColor;
                half _speed_X;
                half _UVwave_X;
                half _UVwave_Y;
                int _UVoffset_customdate;
                half _UVwave_power;
                int _UVwave_customdate;
                half _Dissolve;
                int _Disslove_customdate;
                int _Cullmode;
                half _Dissloveline;
                half _speed_Y;
                half _BlendMode;
                #ifdef ASE_TESSELLATION
				float _TessPhongStrength;
				float _TessValue;
				float _TessMin;
				float _TessMax;
				float _TessEdgeLength;
				float _TessMaxDisp;
                #endif
            CBUFFER_END

            sampler2D _Texture;
            sampler2D _UVwaveNoise;
            sampler2D _WaveMask;
            sampler2D _Texture_dissolve;
            sampler2D _Mask;


            VertexOutput VertexFunction(VertexInput v)
            {
                VertexOutput o = (VertexOutput)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                half2 appendResult25 = (half2(_speed_X, _speed_Y));
                half2 uv_Texture = v.ase_texcoord.xy * _Texture_ST.xy + _Texture_ST.zw;
                half2 panner10 = (1.0 * _Time.y * appendResult25 + uv_Texture);
                half2 vertexToFrag33 = panner10;
                o.ase_texcoord4.xy = vertexToFrag33;
                half2 appendResult28 = (half2(_UVwave_X, _UVwave_Y));
                half2 uv_UVwaveNoise = v.ase_texcoord.xy * _UVwaveNoise_ST.xy + _UVwaveNoise_ST.zw;
                half2 panner17 = (1.0 * _Time.y * appendResult28 + uv_UVwaveNoise);
                half2 vertexToFrag32 = panner17;
                o.ase_texcoord4.zw = vertexToFrag32;

                o.ase_color = v.ase_color;
                o.ase_texcoord3.xy = v.ase_texcoord.xy;
                o.ase_texcoord3.zw = v.ase_texcoord2.xy;
                o.ase_texcoord5.xy = v.ase_texcoord1.xy;

                //setting value to unused interpolator channels and avoid initialization warnings
                o.ase_texcoord5.zw = 0;

                #ifdef ASE_ABSOLUTE_VERTEX_POS
					float3 defaultVertexValue = v.vertex.xyz;
                #else
                float3 defaultVertexValue = float3(0, 0, 0);
                #endif

                float3 vertexValue = defaultVertexValue;

                #ifdef ASE_ABSOLUTE_VERTEX_POS
					v.vertex.xyz = vertexValue;
                #else
                v.vertex.xyz += vertexValue;
                #endif

                v.ase_normal = v.ase_normal;

                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);
                float4 positionCS = TransformWorldToHClip(positionWS);

                #if defined(ASE_NEEDS_FRAG_WORLD_POSITION)
					o.worldPos = positionWS;
                #endif

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR) && defined(ASE_NEEDS_FRAG_SHADOWCOORDS)
					VertexPositionInputs vertexInput = (VertexPositionInputs)0;
					vertexInput.positionWS = positionWS;
					vertexInput.positionCS = positionCS;
					o.shadowCoord = GetShadowCoord( vertexInput );
                #endif

                #ifdef ASE_FOG
					o.fogFactor = ComputeFogFactor( positionCS.z );
                #endif

                o.clipPos = positionCS;

                return o;
            }

            #if defined(ASE_TESSELLATION)
			struct VertexControl
			{
				float4 vertex : INTERNALTESSPOS;
				float3 ase_normal : NORMAL;
				half4 ase_color : COLOR;
				float4 ase_texcoord : TEXCOORD0;
				float4 ase_texcoord2 : TEXCOORD2;
				float4 ase_texcoord1 : TEXCOORD1;

				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct TessellationFactors
			{
				float edge[3] : SV_TessFactor;
				float inside : SV_InsideTessFactor;
			};

			VertexControl vert ( VertexInput v )
			{
				VertexControl o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_TRANSFER_INSTANCE_ID(v, o);
				o.vertex = v.vertex;
				o.ase_normal = v.ase_normal;
				o.ase_color = v.ase_color;
				o.ase_texcoord = v.ase_texcoord;
				o.ase_texcoord2 = v.ase_texcoord2;
				o.ase_texcoord1 = v.ase_texcoord1;
				return o;
			}

			TessellationFactors TessellationFunction (InputPatch<VertexControl,3> v)
			{
				TessellationFactors o;
				float4 tf = 1;
				float tessValue = _TessValue; float tessMin = _TessMin; float tessMax = _TessMax;
				float edgeLength = _TessEdgeLength; float tessMaxDisp = _TessMaxDisp;
            #if defined(ASE_FIXED_TESSELLATION)
				tf = FixedTess( tessValue );
            #elif defined(ASE_DISTANCE_TESSELLATION)
				tf = DistanceBasedTess(v[0].vertex, v[1].vertex, v[2].vertex, tessValue, tessMin, tessMax, GetObjectToWorldMatrix(), _WorldSpaceCameraPos );
            #elif defined(ASE_LENGTH_TESSELLATION)
				tf = EdgeLengthBasedTess(v[0].vertex, v[1].vertex, v[2].vertex, edgeLength, GetObjectToWorldMatrix(), _WorldSpaceCameraPos, _ScreenParams );
            #elif defined(ASE_LENGTH_CULL_TESSELLATION)
				tf = EdgeLengthBasedTessCull(v[0].vertex, v[1].vertex, v[2].vertex, edgeLength, tessMaxDisp, GetObjectToWorldMatrix(), _WorldSpaceCameraPos, _ScreenParams, unity_CameraWorldClipPlanes );
            #endif
				o.edge[0] = tf.x; o.edge[1] = tf.y; o.edge[2] = tf.z; o.inside = tf.w;
				return o;
			}

			[domain("tri")]
			[partitioning("fractional_odd")]
			[outputtopology("triangle_cw")]
			[patchconstantfunc("TessellationFunction")]
			[outputcontrolpoints(3)]
			VertexControl HullFunction(InputPatch<VertexControl, 3> patch, uint id : SV_OutputControlPointID)
			{
				return patch[id];
			}

			[domain("tri")]
			VertexOutput DomainFunction(TessellationFactors factors, OutputPatch<VertexControl, 3> patch, float3 bary : SV_DomainLocation)
			{
				VertexInput o = (VertexInput) 0;
				o.vertex = patch[0].vertex * bary.x + patch[1].vertex * bary.y + patch[2].vertex * bary.z;
				o.ase_normal = patch[0].ase_normal * bary.x + patch[1].ase_normal * bary.y + patch[2].ase_normal * bary.z;
				o.ase_color = patch[0].ase_color * bary.x + patch[1].ase_color * bary.y + patch[2].ase_color * bary.z;
				o.ase_texcoord = patch[0].ase_texcoord * bary.x + patch[1].ase_texcoord * bary.y + patch[2].ase_texcoord * bary.z;
				o.ase_texcoord2 = patch[0].ase_texcoord2 * bary.x + patch[1].ase_texcoord2 * bary.y + patch[2].ase_texcoord2 * bary.z;
				o.ase_texcoord1 = patch[0].ase_texcoord1 * bary.x + patch[1].ase_texcoord1 * bary.y + patch[2].ase_texcoord1 * bary.z;
            #if defined(ASE_PHONG_TESSELLATION)
				float3 pp[3];
				for (int i = 0; i < 3; ++i)
					pp[i] = o.vertex.xyz - patch[i].ase_normal * (dot(o.vertex.xyz, patch[i].ase_normal) - dot(patch[i].vertex.xyz, patch[i].ase_normal));
				float phongStrength = _TessPhongStrength;
				o.vertex.xyz = phongStrength * (pp[0]*bary.x + pp[1]*bary.y + pp[2]*bary.z) + (1.0f-phongStrength) * o.vertex.xyz;
            #endif
				UNITY_TRANSFER_INSTANCE_ID(patch[0], o);
				return VertexFunction(o);
			}
            #else
            VertexOutput vert(VertexInput v)
            {
                return VertexFunction(v);
            }
            #endif

            half4 frag(VertexOutput IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                #if defined(ASE_NEEDS_FRAG_WORLD_POSITION)
					float3 WorldPosition = IN.worldPos;
                #endif

                float4 ShadowCoords = float4(0, 0, 0, 0);

                #if defined(ASE_NEEDS_FRAG_SHADOWCOORDS)
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
						ShadowCoords = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
						ShadowCoords = TransformWorldToShadowCoord( WorldPosition );
                #endif
                #endif

                half2 texCoord108 = IN.ase_texcoord3.zw * float2(1, 1) + float2(0, 0);
                half UV2_W_mainTex96 = texCoord108.x;
                half2 temp_cast_0 = (UV2_W_mainTex96).xx;
                half2 lerpResult91 = lerp(half2(0, 0), temp_cast_0, (float)_UVoffset_customdate);
                half2 texCoord104 = IN.ase_texcoord3.xy * float2(0, 0) + lerpResult91;
                half2 vertexToFrag33 = IN.ase_texcoord4.xy;
                half2 vertexToFrag32 = IN.ase_texcoord4.zw;
                half2 texCoord34 = IN.ase_texcoord5.xy * float2(7.08, 1) + float2(0, 0);
                half UV2_U_wave72 = texCoord34.x;
                half lerpResult35 = lerp(_UVwave_power, UV2_U_wave72, (float)_UVwave_customdate);
                float2 uv_WaveMask = IN.ase_texcoord3.xy * _WaveMask_ST.xy + _WaveMask_ST.zw;
                half4 tex2DNode7 = tex2D(
                    _Texture,
                    (texCoord104 + vertexToFrag33 + ((tex2D(_UVwaveNoise, vertexToFrag32).r + -0.5) * lerpResult35 *
                        tex2D(_WaveMask, uv_WaveMask).r)));
                half UV2_V_dissolve74 = texCoord34.y;
                half lerpResult37 = lerp(_Dissolve, UV2_V_dissolve74, (float)_Disslove_customdate);
                float2 uv_Texture_dissolve = IN.ase_texcoord3.xy * _Texture_dissolve_ST.xy + _Texture_dissolve_ST.zw;
                half4 tex2DNode18 = tex2D(_Texture_dissolve, uv_Texture_dissolve);
                half temp_output_20_0 = step(lerpResult37, tex2DNode18.r);

                float2 uv_Mask = IN.ase_texcoord3.xy * _Mask_ST.xy + _Mask_ST.zw;

                float3 BakedAlbedo = 0;
                float3 BakedEmission = 0;
                float3 Color = ((_TextureColor * IN.ase_color * tex2DNode7) + ((temp_output_20_0 - step(
                    (lerpResult37 + _Dissloveline), tex2DNode18.r)) * _DisslovelineColor)).rgb;
                float Alpha = (IN.ase_color.a * tex2DNode7.a * tex2D(_Mask, uv_Mask).r * temp_output_20_0);
                float AlphaClipThreshold = 0.5;
                float AlphaClipThresholdShadow = 0.5;

                #ifdef _ALPHATEST_ON
					clip( Alpha - AlphaClipThreshold );
                #endif

                #ifdef LOD_FADE_CROSSFADE
					LODDitheringTransition( IN.clipPos.xyz, unity_LODFade.x );
                #endif

                #ifdef ASE_FOG
					Color = MixFog( Color, IN.fogFactor );
                #endif

                return half4(Color, Alpha);
            }
            ENDHLSL
        }


        Pass
        {

            Name "DepthOnly"
            Tags
            {
                "LightMode"="DepthOnly"
            }

            ZWrite On
            ColorMask 0
            AlphaToMask Off

            HLSLPROGRAM
            #define _SURFACE_TYPE_TRANSPARENT 1
            #pragma multi_compile_instancing
            #define ASE_SRP_VERSION 101001


            #pragma multi_compile _ DOTS_INSTANCING_ON

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl"


            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 ase_normal : NORMAL;
                half4 ase_color : COLOR;
                float4 ase_texcoord : TEXCOORD0;
                float4 ase_texcoord2 : TEXCOORD2;
                float4 ase_texcoord1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VertexOutput
            {
                float4 clipPos : SV_POSITION;
                #if defined(ASE_NEEDS_FRAG_WORLD_POSITION)
				float3 worldPos : TEXCOORD0;
                #endif
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR) && defined(ASE_NEEDS_FRAG_SHADOWCOORDS)
				float4 shadowCoord : TEXCOORD1;
                #endif
                float4 ase_color : COLOR;
                float4 ase_texcoord2 : TEXCOORD2;
                float4 ase_texcoord3 : TEXCOORD3;
                float4 ase_texcoord4 : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _UVwaveNoise_ST;
                half4 _Texture_dissolve_ST;
                half4 _WaveMask_ST;
                half4 _DisslovelineColor;
                half4 _Texture_ST;
                half4 _Mask_ST;
                half4 _TextureColor;
                half _speed_X;
                half _UVwave_X;
                half _UVwave_Y;
                int _UVoffset_customdate;
                half _UVwave_power;
                int _UVwave_customdate;
                half _Dissolve;
                int _Disslove_customdate;
                int _Cullmode;
                half _Dissloveline;
                half _speed_Y;
                half _BlendMode;
                #ifdef ASE_TESSELLATION
				float _TessPhongStrength;
				float _TessValue;
				float _TessMin;
				float _TessMax;
				float _TessEdgeLength;
				float _TessMaxDisp;
                #endif
            CBUFFER_END

            sampler2D _Texture;
            sampler2D _UVwaveNoise;
            sampler2D _WaveMask;
            sampler2D _Mask;
            sampler2D _Texture_dissolve;


            VertexOutput VertexFunction(VertexInput v)
            {
                VertexOutput o = (VertexOutput)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                half2 appendResult25 = (half2(_speed_X, _speed_Y));
                half2 uv_Texture = v.ase_texcoord.xy * _Texture_ST.xy + _Texture_ST.zw;
                half2 panner10 = (1.0 * _Time.y * appendResult25 + uv_Texture);
                half2 vertexToFrag33 = panner10;
                o.ase_texcoord3.xy = vertexToFrag33;
                half2 appendResult28 = (half2(_UVwave_X, _UVwave_Y));
                half2 uv_UVwaveNoise = v.ase_texcoord.xy * _UVwaveNoise_ST.xy + _UVwaveNoise_ST.zw;
                half2 panner17 = (1.0 * _Time.y * appendResult28 + uv_UVwaveNoise);
                half2 vertexToFrag32 = panner17;
                o.ase_texcoord3.zw = vertexToFrag32;

                o.ase_color = v.ase_color;
                o.ase_texcoord2.xy = v.ase_texcoord.xy;
                o.ase_texcoord2.zw = v.ase_texcoord2.xy;
                o.ase_texcoord4.xy = v.ase_texcoord1.xy;

                //setting value to unused interpolator channels and avoid initialization warnings
                o.ase_texcoord4.zw = 0;

                #ifdef ASE_ABSOLUTE_VERTEX_POS
					float3 defaultVertexValue = v.vertex.xyz;
                #else
                float3 defaultVertexValue = float3(0, 0, 0);
                #endif

                float3 vertexValue = defaultVertexValue;

                #ifdef ASE_ABSOLUTE_VERTEX_POS
					v.vertex.xyz = vertexValue;
                #else
                v.vertex.xyz += vertexValue;
                #endif

                v.ase_normal = v.ase_normal;

                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);

                #if defined(ASE_NEEDS_FRAG_WORLD_POSITION)
					o.worldPos = positionWS;
                #endif

                o.clipPos = TransformWorldToHClip(positionWS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR) && defined(ASE_NEEDS_FRAG_SHADOWCOORDS)
					VertexPositionInputs vertexInput = (VertexPositionInputs)0;
					vertexInput.positionWS = positionWS;
					vertexInput.positionCS = o.clipPos;
					o.shadowCoord = GetShadowCoord( vertexInput );
                #endif

                return o;
            }

            #if defined(ASE_TESSELLATION)
			struct VertexControl
			{
				float4 vertex : INTERNALTESSPOS;
				float3 ase_normal : NORMAL;
				half4 ase_color : COLOR;
				float4 ase_texcoord : TEXCOORD0;
				float4 ase_texcoord2 : TEXCOORD2;
				float4 ase_texcoord1 : TEXCOORD1;

				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct TessellationFactors
			{
				float edge[3] : SV_TessFactor;
				float inside : SV_InsideTessFactor;
			};

			VertexControl vert ( VertexInput v )
			{
				VertexControl o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_TRANSFER_INSTANCE_ID(v, o);
				o.vertex = v.vertex;
				o.ase_normal = v.ase_normal;
				o.ase_color = v.ase_color;
				o.ase_texcoord = v.ase_texcoord;
				o.ase_texcoord2 = v.ase_texcoord2;
				o.ase_texcoord1 = v.ase_texcoord1;
				return o;
			}

			TessellationFactors TessellationFunction (InputPatch<VertexControl,3> v)
			{
				TessellationFactors o;
				float4 tf = 1;
				float tessValue = _TessValue; float tessMin = _TessMin; float tessMax = _TessMax;
				float edgeLength = _TessEdgeLength; float tessMaxDisp = _TessMaxDisp;
            #if defined(ASE_FIXED_TESSELLATION)
				tf = FixedTess( tessValue );
            #elif defined(ASE_DISTANCE_TESSELLATION)
				tf = DistanceBasedTess(v[0].vertex, v[1].vertex, v[2].vertex, tessValue, tessMin, tessMax, GetObjectToWorldMatrix(), _WorldSpaceCameraPos );
            #elif defined(ASE_LENGTH_TESSELLATION)
				tf = EdgeLengthBasedTess(v[0].vertex, v[1].vertex, v[2].vertex, edgeLength, GetObjectToWorldMatrix(), _WorldSpaceCameraPos, _ScreenParams );
            #elif defined(ASE_LENGTH_CULL_TESSELLATION)
				tf = EdgeLengthBasedTessCull(v[0].vertex, v[1].vertex, v[2].vertex, edgeLength, tessMaxDisp, GetObjectToWorldMatrix(), _WorldSpaceCameraPos, _ScreenParams, unity_CameraWorldClipPlanes );
            #endif
				o.edge[0] = tf.x; o.edge[1] = tf.y; o.edge[2] = tf.z; o.inside = tf.w;
				return o;
			}

			[domain("tri")]
			[partitioning("fractional_odd")]
			[outputtopology("triangle_cw")]
			[patchconstantfunc("TessellationFunction")]
			[outputcontrolpoints(3)]
			VertexControl HullFunction(InputPatch<VertexControl, 3> patch, uint id : SV_OutputControlPointID)
			{
				return patch[id];
			}

			[domain("tri")]
			VertexOutput DomainFunction(TessellationFactors factors, OutputPatch<VertexControl, 3> patch, float3 bary : SV_DomainLocation)
			{
				VertexInput o = (VertexInput) 0;
				o.vertex = patch[0].vertex * bary.x + patch[1].vertex * bary.y + patch[2].vertex * bary.z;
				o.ase_normal = patch[0].ase_normal * bary.x + patch[1].ase_normal * bary.y + patch[2].ase_normal * bary.z;
				o.ase_color = patch[0].ase_color * bary.x + patch[1].ase_color * bary.y + patch[2].ase_color * bary.z;
				o.ase_texcoord = patch[0].ase_texcoord * bary.x + patch[1].ase_texcoord * bary.y + patch[2].ase_texcoord * bary.z;
				o.ase_texcoord2 = patch[0].ase_texcoord2 * bary.x + patch[1].ase_texcoord2 * bary.y + patch[2].ase_texcoord2 * bary.z;
				o.ase_texcoord1 = patch[0].ase_texcoord1 * bary.x + patch[1].ase_texcoord1 * bary.y + patch[2].ase_texcoord1 * bary.z;
            #if defined(ASE_PHONG_TESSELLATION)
				float3 pp[3];
				for (int i = 0; i < 3; ++i)
					pp[i] = o.vertex.xyz - patch[i].ase_normal * (dot(o.vertex.xyz, patch[i].ase_normal) - dot(patch[i].vertex.xyz, patch[i].ase_normal));
				float phongStrength = _TessPhongStrength;
				o.vertex.xyz = phongStrength * (pp[0]*bary.x + pp[1]*bary.y + pp[2]*bary.z) + (1.0f-phongStrength) * o.vertex.xyz;
            #endif
				UNITY_TRANSFER_INSTANCE_ID(patch[0], o);
				return VertexFunction(o);
			}
            #else
            VertexOutput vert(VertexInput v)
            {
                return VertexFunction(v);
            }
            #endif

            half4 frag(VertexOutput IN) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                #if defined(ASE_NEEDS_FRAG_WORLD_POSITION)
				float3 WorldPosition = IN.worldPos;
                #endif

                float4 ShadowCoords = float4(0, 0, 0, 0);

                #if defined(ASE_NEEDS_FRAG_SHADOWCOORDS)
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
						ShadowCoords = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
						ShadowCoords = TransformWorldToShadowCoord( WorldPosition );
                #endif
                #endif

                half2 texCoord108 = IN.ase_texcoord2.zw * float2(1, 1) + float2(0, 0);
                half UV2_W_mainTex96 = texCoord108.x;
                half2 temp_cast_0 = (UV2_W_mainTex96).xx;
                half2 lerpResult91 = lerp(half2(0, 0), temp_cast_0, (float)_UVoffset_customdate);
                half2 texCoord104 = IN.ase_texcoord2.xy * float2(0, 0) + lerpResult91;
                half2 vertexToFrag33 = IN.ase_texcoord3.xy;
                half2 vertexToFrag32 = IN.ase_texcoord3.zw;
                half2 texCoord34 = IN.ase_texcoord4.xy * float2(7.08, 1) + float2(0, 0);
                half UV2_U_wave72 = texCoord34.x;
                half lerpResult35 = lerp(_UVwave_power, UV2_U_wave72, (float)_UVwave_customdate);
                float2 uv_WaveMask = IN.ase_texcoord2.xy * _WaveMask_ST.xy + _WaveMask_ST.zw;
                half4 tex2DNode7 = tex2D(
                    _Texture,
                    (texCoord104 + vertexToFrag33 + ((tex2D(_UVwaveNoise, vertexToFrag32).r + -0.5) * lerpResult35 *
                        tex2D(_WaveMask, uv_WaveMask).r)));
                float2 uv_Mask = IN.ase_texcoord2.xy * _Mask_ST.xy + _Mask_ST.zw;
                half UV2_V_dissolve74 = texCoord34.y;
                half lerpResult37 = lerp(_Dissolve, UV2_V_dissolve74, (float)_Disslove_customdate);
                float2 uv_Texture_dissolve = IN.ase_texcoord2.xy * _Texture_dissolve_ST.xy + _Texture_dissolve_ST.zw;
                half4 tex2DNode18 = tex2D(_Texture_dissolve, uv_Texture_dissolve);
                half temp_output_20_0 = step(lerpResult37, tex2DNode18.r);


                float Alpha = (IN.ase_color.a * tex2DNode7.a * tex2D(_Mask, uv_Mask).r * temp_output_20_0);
                float AlphaClipThreshold = 0.5;

                #ifdef _ALPHATEST_ON
					clip(Alpha - AlphaClipThreshold);
                #endif

                #ifdef LOD_FADE_CROSSFADE
					LODDitheringTransition( IN.clipPos.xyz, unity_LODFade.x );
                #endif
                return 0;
            }
            ENDHLSL
        }


    }

    CustomEditor "UnityEditor.ShaderGraph.PBRMasterGUI"
    Fallback "Hidden/InternalErrorShader"

}
/*ASEBEGIN
Version=19302
Node;AmplifyShaderEditor.CommentaryNode;46;-2861.845,84.97191;Inherit;False;1372.315;659.8505;Comment;11;14;12;32;40;17;28;15;27;26;84;89;UV扰动;1,1,1,1;0;0
Node;AmplifyShaderEditor.RangedFloatNode;26;-2826.951,301.3178;Half;False;Property;_UVwave_X;UV扰动速度X;12;0;Create;False;0;0;0;False;0;False;0;-0.71;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;27;-2825.819,382.8929;Half;False;Property;_UVwave_Y;UV扰动速度Y;13;0;Create;False;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;76;-2366.432,1126.325;Inherit;False;513.0769;272.2449;Comment;4;34;72;74;96;自定义数据流;1,1,1,1;0;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;15;-2753.225,134.9721;Inherit;False;0;12;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.DynamicAppendNode;28;-2655.867,306.9827;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.PannerNode;17;-2505.733,266.4661;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;108;-2348.492,1290.999;Inherit;False;2;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.TextureCoordinatesNode;34;-2346.732,1164.768;Inherit;False;1;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;7.08,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.CommentaryNode;45;-2596.567,-351.2371;Inherit;False;937.2659;416.3784;Comment;6;22;23;25;8;10;33;UV流动;1,1,1,1;0;0
Node;AmplifyShaderEditor.CommentaryNode;90;-2346.53,-800.0811;Inherit;False;710.1876;398.3754;贴图偏移自定义数据流开关;5;104;95;93;91;105;;0,0.6639881,1,1;0;0
Node;AmplifyShaderEditor.CommentaryNode;40;-2649.085,421.8832;Inherit;False;556.1876;306.7402;扰动自定义数据流开关;4;35;13;54;71;;0,0.6639881,1,1;0;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;72;-2085.351,1157.144;Half;False;UV2_U_wave;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.VertexToFragmentNode;32;-2289.165,300.3897;Inherit;False;False;False;1;0;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;96;-2088.216,1321.176;Half;False;UV2_W_mainTex;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;22;-2546.567,-132.4342;Half;False;Property;_speed_X;主帖图偏移速度X;6;0;Create;False;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;23;-2545.434,-50.85864;Half;False;Property;_speed_Y;主帖图偏移速度Y;7;0;Create;False;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;42;-1263.671,560.1911;Inherit;False;1676.75;1025.078;Comment;9;133;67;61;20;130;57;18;58;41;溶解效果;1,1,1,1;0;0
Node;AmplifyShaderEditor.GetLocalVarNode;71;-2544.791,548.2896;Inherit;False;72;UV2_U_wave;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;95;-2316.57,-573.2089;Inherit;False;96;UV2_W_mainTex;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;8;-2449.844,-301.2371;Inherit;False;0;7;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector2Node;105;-2306.619,-714.0803;Inherit;False;Constant;_Vector0;Vector 0;22;0;Create;True;0;0;0;False;0;False;0,0;0,0;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.IntNode;54;-2564.687,623.543;Inherit;False;Property;_UVwave_customdate;UV扰动粒子控制;10;1;[Enum];Create;False;0;2;off;0;on;1;0;True;0;False;0;1;False;0;1;INT;0
Node;AmplifyShaderEditor.IntNode;93;-2312.821,-480.7606;Inherit;False;Property;_UVoffset_customdate;UV偏移粒子控制;3;1;[Enum];Create;False;0;2;off;0;on;1;0;True;0;False;0;1;False;0;1;INT;0
Node;AmplifyShaderEditor.DynamicAppendNode;25;-2375.484,-126.7692;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SamplerNode;12;-2072.064,268.8121;Inherit;True;Property;_UVwaveNoise;UV扰动噪声图;8;0;Create;False;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;13;-2576.428,474.9042;Half;False;Property;_UVwave_power;扰动强度;11;0;Create;False;0;0;0;False;0;False;0;0;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;41;-1248.049,659.5641;Inherit;False;558.4835;362.0867;溶解自定义数据流开关;4;37;19;53;75;;0,0.8328998,1,1;0;0
Node;AmplifyShaderEditor.LerpOp;91;-2037.963,-600.3653;Inherit;False;3;0;FLOAT2;0,0;False;1;FLOAT2;1,0;False;2;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleAddOpNode;84;-1755.393,314.8645;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;-0.5;False;1;FLOAT;0
Node;AmplifyShaderEditor.LerpOp;35;-2274.898,500.9687;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;1;False;2;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.PannerNode;10;-2127.645,-163.137;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;74;-2092.945,1232.06;Half;False;UV2_V_dissolve;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;89;-1976.521,536.0344;Inherit;True;Property;_WaveMask;扰动遮罩图;9;0;Create;False;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.VertexToFragmentNode;33;-1896.043,-135.026;Inherit;False;False;False;1;0;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;104;-1846.048,-653.6874;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;14;-1622.211,379.5603;Inherit;False;3;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;75;-1172.32,785.3261;Inherit;False;74;UV2_V_dissolve;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.IntNode;53;-1163.763,879.1243;Inherit;False;Property;_Disslove_customdate;溶解粒子控制;15;1;[Enum];Create;False;0;2;off;0;on;1;0;True;0;False;0;1;False;0;1;INT;0
Node;AmplifyShaderEditor.RangedFloatNode;19;-1194.769,710.4052;Half;False;Property;_Dissolve;溶解度;16;0;Create;False;0;0;0;False;0;False;0;0;-0.1;1.1;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;11;-1128.764,-152.7652;Inherit;False;3;3;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.LerpOp;37;-861.1572,738.235;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;1;False;2;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;18;-1054.585,1119.235;Inherit;True;Property;_Texture_dissolve;溶解噪声图;14;0;Create;False;0;0;0;False;0;False;-1;None;d75335fbdc85e074fb99c5d8e586bb2d;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.CommentaryNode;78;-2703.692,1097.042;Inherit;False;225;339.3591;剔除与混合模式;2;50;135;;1,1,1,1;0;0
Node;AmplifyShaderEditor.VertexColorNode;3;-851.6774,-380.2099;Inherit;False;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.StepOpNode;20;-554.7681,767.0541;Inherit;True;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;7;-921.5809,-196.3556;Inherit;True;Property;_Texture;主帖图;2;0;Create;False;0;0;0;False;0;False;-1;None;2c6536772776dd84f872779990273bfc;True;0;False;white;LockedToTexture2D;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SamplerNode;87;-595.3173,105.2688;Inherit;True;Property;_Mask;遮罩贴图;4;0;Create;False;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;2;-284.2249,-347.8328;Inherit;True;3;3;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;2;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;67;177.6506,799.6939;Inherit;True;2;2;0;FLOAT;0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;133;-153.5116,847.4399;Inherit;True;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;57;-732.3939,1283.428;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.StepOpNode;130;-486.8143,1058.727;Inherit;True;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;29;-56.94729,-55.84567;Inherit;True;4;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;134;397.0745,-305.0054;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.IntNode;50;-2653.693,1147.042;Inherit;False;Property;_Cullmode;剔除模式;1;1;[Enum];Create;False;0;3;front;1;back;2;off;0;0;True;0;False;0;0;False;0;1;INT;0
Node;AmplifyShaderEditor.ColorNode;4;-861.1439,-571.5479;Half;False;Property;_TextureColor;主帖图颜色;5;1;[HDR];Create;False;0;0;0;False;0;False;1,1,1,1;1,1,1,1;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;58;-1075.926,1424.199;Inherit;False;Property;_Dissloveline;溶解边线宽度;17;0;Create;False;0;0;0;False;0;False;0;0;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.ColorNode;61;-113.4444,1062.385;Inherit;False;Property;_DisslovelineColor;溶解边线颜色;18;1;[HDR];Create;False;0;0;0;False;0;False;1,1,1,0;1,1,1,0;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;135;-2668.833,1246.759;Inherit;False;Property;_BlendMode;混合模式;0;1;[Enum];Create;False;0;0;1;UnityEngine.Rendering.BlendMode;True;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.TemplateMultiPassMasterNode;126;793.2826,-41.46789;Float;False;False;-1;2;UnityEditor.ShaderGraph.PBRMasterGUI;0;1;New Amplify Shader;2992e84f91cbeb14eab234972e07ea9d;True;ShadowCaster;0;2;ShadowCaster;0;False;False;False;False;False;False;False;False;False;False;False;False;True;0;False;;False;True;0;False;;False;False;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;False;False;False;True;3;RenderPipeline=UniversalPipeline;RenderType=Opaque=RenderType;Queue=Geometry=Queue=0;True;3;True;12;all;0;False;False;False;False;False;False;False;False;False;False;False;False;True;0;False;;False;False;False;True;False;False;False;False;0;False;;False;False;False;False;False;False;False;False;False;True;1;False;;True;3;False;;False;True;1;LightMode=ShadowCaster;False;False;0;Hidden/InternalErrorShader;0;0;Standard;0;False;0
Node;AmplifyShaderEditor.TemplateMultiPassMasterNode;127;793.2826,-41.46789;Float;False;False;-1;2;UnityEditor.ShaderGraph.PBRMasterGUI;0;1;New Amplify Shader;2992e84f91cbeb14eab234972e07ea9d;True;DepthOnly;0;3;DepthOnly;0;False;False;False;False;False;False;False;False;False;False;False;False;True;0;False;;False;True;0;False;;False;False;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;False;False;False;True;3;RenderPipeline=UniversalPipeline;RenderType=Opaque=RenderType;Queue=Geometry=Queue=0;True;3;True;12;all;0;False;False;False;False;False;False;False;False;False;False;False;False;True;0;False;;False;False;False;True;False;False;False;False;0;False;;False;False;False;False;False;False;False;False;False;True;1;False;;False;False;True;1;LightMode=DepthOnly;False;False;0;Hidden/InternalErrorShader;0;0;Standard;0;False;0
Node;AmplifyShaderEditor.TemplateMultiPassMasterNode;128;793.2826,-41.46789;Float;False;False;-1;2;UnityEditor.ShaderGraph.PBRMasterGUI;0;1;New Amplify Shader;2992e84f91cbeb14eab234972e07ea9d;True;Meta;0;4;Meta;0;False;False;False;False;False;False;False;False;False;False;False;False;True;0;False;;False;True;0;False;;False;False;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;False;False;False;True;3;RenderPipeline=UniversalPipeline;RenderType=Opaque=RenderType;Queue=Geometry=Queue=0;True;3;True;12;all;0;False;False;False;False;False;False;False;False;False;False;False;False;False;False;True;2;False;;False;False;False;False;False;False;False;False;False;False;False;False;False;False;True;1;LightMode=Meta;False;False;0;Hidden/InternalErrorShader;0;0;Standard;0;False;0
Node;AmplifyShaderEditor.TemplateMultiPassMasterNode;125;1010.103,-222.712;Half;False;True;-1;2;UnityEditor.ShaderGraph.PBRMasterGUI;0;13;Vfx/Effect;2992e84f91cbeb14eab234972e07ea9d;True;Forward;0;1;Forward;8;False;False;False;False;False;False;False;False;False;False;False;False;True;0;False;;True;True;0;True;_Cullmode;False;False;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;False;False;False;True;3;RenderPipeline=UniversalPipeline;RenderType=Transparent=RenderType;Queue=Transparent=Queue=0;True;3;True;12;all;0;True;True;2;5;False;_Src;10;True;_BlendMode;1;1;False;;10;False;;False;False;False;False;False;False;False;False;False;False;False;False;False;True;True;True;True;True;True;0;False;;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;True;2;False;;True;3;False;;True;True;0;False;;0;False;;True;1;LightMode=UniversalForward;False;False;0;Hidden/InternalErrorShader;0;0;Standard;20;Surface;1;638727146338816219;  Blend;0;638728510855812401;Two Sided;1;0;Cast Shadows;0;638726312526485219;  Use Shadow Threshold;0;0;GPU Instancing;1;638727685663798205;LOD CrossFade;0;0;Built-in Fog;0;638727686455122705;Meta Pass;0;638727685560913223;Extra Pre Pass;0;638727686056201376;Tessellation;0;638727686329751955;  Phong;0;0;  Strength;0.5,False,;0;  Type;0;0;  Tess;16,False,;0;  Min;10,False,;0;  Max;25,False,;0;  Edge Length;16,False,;0;  Max Displacement;25,False,;0;Vertex Position,InvertActionOnDeselection;1;0;0;5;False;True;False;True;False;False;;False;0
Node;AmplifyShaderEditor.TemplateMultiPassMasterNode;124;949.2826,0.5321083;Float;False;False;-1;2;UnityEditor.ShaderGraph.PBRMasterGUI;0;13;New Amplify Shader;2992e84f91cbeb14eab234972e07ea9d;True;ExtraPrePass;0;0;ExtraPrePass;5;False;False;False;False;False;False;False;False;False;False;False;False;True;0;False;;False;True;0;False;;False;False;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;False;False;False;True;3;RenderPipeline=UniversalPipeline;RenderType=Opaque=RenderType;Queue=Geometry=Queue=0;True;3;True;12;all;0;False;True;1;1;False;;0;False;;0;1;False;;0;False;;False;False;False;False;False;False;False;False;False;False;False;False;True;0;False;;False;True;True;True;True;True;0;False;;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;True;1;False;;True;3;False;;True;True;0;False;;0;False;;True;0;False;False;0;Hidden/InternalErrorShader;0;0;Standard;0;False;0
WireConnection;28;0;26;0
WireConnection;28;1;27;0
WireConnection;17;0;15;0
WireConnection;17;2;28;0
WireConnection;72;0;34;1
WireConnection;32;0;17;0
WireConnection;96;0;108;1
WireConnection;25;0;22;0
WireConnection;25;1;23;0
WireConnection;12;1;32;0
WireConnection;91;0;105;0
WireConnection;91;1;95;0
WireConnection;91;2;93;0
WireConnection;84;0;12;1
WireConnection;35;0;13;0
WireConnection;35;1;71;0
WireConnection;35;2;54;0
WireConnection;10;0;8;0
WireConnection;10;2;25;0
WireConnection;74;0;34;2
WireConnection;33;0;10;0
WireConnection;104;1;91;0
WireConnection;14;0;84;0
WireConnection;14;1;35;0
WireConnection;14;2;89;1
WireConnection;11;0;104;0
WireConnection;11;1;33;0
WireConnection;11;2;14;0
WireConnection;37;0;19;0
WireConnection;37;1;75;0
WireConnection;37;2;53;0
WireConnection;20;0;37;0
WireConnection;20;1;18;1
WireConnection;7;1;11;0
WireConnection;2;0;4;0
WireConnection;2;1;3;0
WireConnection;2;2;7;0
WireConnection;67;0;133;0
WireConnection;67;1;61;0
WireConnection;133;0;20;0
WireConnection;133;1;130;0
WireConnection;57;0;37;0
WireConnection;57;1;58;0
WireConnection;130;0;57;0
WireConnection;130;1;18;1
WireConnection;29;0;3;4
WireConnection;29;1;7;4
WireConnection;29;2;87;1
WireConnection;29;3;20;0
WireConnection;134;0;2;0
WireConnection;134;1;67;0
WireConnection;125;2;134;0
WireConnection;125;3;29;0
ASEEND*/
//CHKSM=706C32230B75A0EE3653D562ECCDB15B2F8D1DAF