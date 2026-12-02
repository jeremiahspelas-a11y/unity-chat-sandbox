// URP port of the farm's procedural source surface (was a Built-in pipeline surface shader, which renders
// magenta under URP). Same name and properties so DetailedFarmBuild is unchanged. Passes: UniversalForward
// (PBR + lightmaps/probes + shadows + fog), ShadowCaster, DepthOnly, DepthNormals, Meta (so the Progressive
// Lightmapper sees albedo/emission when baking GI).
Shader "Orlane/SourceSurface" {
    Properties {
        _ImportedPBR("Imported material enabled", Float) = 0
        _BaseMap("Imported color", 2D) = "white" {}
        _RoughnessMap("Imported roughness", 2D) = "white" {}
        _NormalMap("Imported normal", 2D) = "bump" {}
        _DetailTex("Shared material detail (RGB albedo, A roughness)", 2D) = "white" {}
        _Style("Surface style", Float) = 1
        _Glossiness("Smoothness", Range(0,1)) = .12
    }
    SubShader {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 300
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _DetailTex_ST;
            float4 _BaseMap_ST;
            float _Style;
            float _Glossiness;
            float _ImportedPBR;
        CBUFFER_END
        TEXTURE2D(_DetailTex); SAMPLER(sampler_DetailTex);
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_RoughnessMap); SAMPLER(sampler_RoughnessMap);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

        float OrlaneHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float OrlaneNoise(float2 p) {
            float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            return lerp(lerp(OrlaneHash(i), OrlaneHash(i + float2(1, 0)), f.x), lerp(OrlaneHash(i + float2(0, 1)), OrlaneHash(i + 1), f.x), f.y);
        }

        // Identical pattern + imported-PBR logic to the original Built-in surface shader (main 3736b07).
        void OrlaneSurface(float3 worldPos, float3 worldNormal, float4 tint, float2 uv,
                           out float3 albedo, out float metallic, out float smoothness, out float3 emission, out float occlusion, out float3 normalTS) {
            float3 n = abs(worldNormal), p = worldPos;
            float2 q = n.y > max(n.x, n.z) ? p.xz : (n.x > n.z ? p.zy : p.xy);
            float v = 1; metallic = 0; emission = 0;
            if (_Style < 1.5) { float board = floor(q.x * 5.5); float seam = smoothstep(.012, .045, frac(q.x * 5.5)); float grain = OrlaneNoise(float2(q.x * 83, q.y * 4)) + OrlaneNoise(float2(q.x * 154, q.y * 8)); v = (.88 + .14 * OrlaneHash(float2(board, 0)) + .09 * (grain - 1)) * (.67 + .33 * seam); }
            else if (_Style < 2.5) { float row = floor(q.y * 4.8); float2 s = float2(q.x * 3.1 + fmod(row, 2) * .5, q.y * 4.8); float e = min(frac(s.x), frac(s.y)); v = (.76 + .24 * OrlaneHash(floor(s))) * (.5 + .5 * smoothstep(.008, .07, e)) * (.86 + .20 * OrlaneNoise(q * 58)); }
            else if (_Style < 3.5) { float row = floor(q.y * 4); float2 s = float2(q.x * 2.9 + fmod(row, 2) * .5, q.y * 4); float2 f = frac(s); float e = min(min(f.x, 1 - f.x), min(f.y, 1 - f.y)); v = lerp(.42, .78 + .25 * OrlaneHash(floor(s)), smoothstep(.025, .085, e)) * (.84 + .25 * OrlaneNoise(q * 67)); }
            else if (_Style < 4.5) { v = .86 + .10 * sin(q.x * 180) * sin(q.y * 180) + .10 * OrlaneNoise(q * 23); }
            else if (_Style < 5.5) { v = .75 + .18 * OrlaneNoise(q * 80); metallic = .55; }
            else if (_Style < 6.5) { v = .66 + .18 * OrlaneNoise(q * 3); emission = tint.rgb * .11; }
            else if (_Style < 7.5) { v = .64 + .36 * OrlaneNoise(float2(q.x * 105, q.y * 9)); }
            else if (_Style < 8.5) { v = .93 + .07 * OrlaneNoise(q * 8); }
            else if (_Style < 9.5) { v = .95 + .05 * OrlaneNoise(q * 5); }
            else { v = .4 + .10 * OrlaneNoise(q * 15); }
            float4 detail = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, q * .75);
            albedo = max(.002, tint.rgb * v * detail.rgb);
            occlusion = lerp(.45, 1, saturate(tint.a));
            smoothness = min(_Glossiness, 1 - detail.a);
            normalTS = float3(0, 0, 1);
            if (_ImportedPBR > .5) {
                float3 baseCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                albedo = baseCol * lerp(1, tint.rgb, (_Style > 7.5 && _Style < 9.5) ? .12 : .72);
                smoothness = 1 - SAMPLE_TEXTURE2D(_RoughnessMap, sampler_RoughnessMap, uv).r;
                normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv));
                if (_Style > 1.5 && _Style < 2.5) {
                    // Wooden shingles: original roof-aligned UVs, staggered courses and real timber grain (main f7a7bf3).
                    float row = floor(uv.y * 6.5);
                    float2 sh = float2(uv.x * 5.2 + fmod(row, 2) * .5, uv.y * 6.5);
                    float2 f = frac(sh); float seam = min(min(f.x, 1 - f.x), f.y);
                    float variation = .82 + .25 * OrlaneHash(floor(sh));
                    float edge = lerp(.56, 1, smoothstep(.008, .055, seam));
                    float woodGrain = dot(baseCol, float3(.2126, .7152, .0722));
                    albedo = lerp(float3(.19, .115, .075), float3(.43, .29, .17), woodGrain) * variation * edge;
                    normalTS = normalize(float3(normalTS.xy * .35, normalTS.z)); smoothness = min(.13, smoothness);
                }
                if (_Style > 10.5) {
                    float grain = dot(baseCol, float3(.2126, .7152, .0722));
                    albedo = lerp(float3(.19, .115, .075), float3(.43, .29, .17), grain);
                    normalTS = normalize(float3(normalTS.xy * .35, normalTS.z)); smoothness = min(.13, smoothness);
                }
                if (_Style > 3.5 && _Style < 4.5) {
                    albedo = baseCol * lerp(.45, tint.rgb * 1.8, .85);
                    normalTS = normalize(float3(normalTS.xy * .45, normalTS.z)); smoothness = min(.08, smoothness);
                }
                if (_Style > 8.5 && _Style < 9.5) {
                    float mineral = saturate(dot(baseCol, float3(.2126, .7152, .0722)));
                    albedo = lerp(float3(.65, .61, .54), float3(.88, .85, .77), mineral);
                    normalTS = normalize(float3(normalTS.xy * .28, normalTS.z));
                    occlusion = lerp(.82, 1, saturate(tint.a)); smoothness = min(.10, smoothness);
                }
            }
        }
        ENDHLSL

        Pass {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float4 color : COLOR; float2 uv : TEXCOORD0; float2 lightmapUV : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 color : TEXCOORD2;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 3);
                half fogFactor : TEXCOORD4;
                float4 tangentWS : TEXCOORD5; float2 uv : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v) {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS; o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color; o.uv = v.uv;
                o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                OUTPUT_LIGHTMAP_UV(v.lightmapUV, unity_LightmapST, o.staticLightmapUV);
                OUTPUT_SH(o.normalWS, o.vertexSH);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target {
                UNITY_SETUP_INSTANCE_ID(i);
                // Cull Off + mixed source winding: face the normal toward the viewer (SV_IsFrontFace is unreliable on
                // WebGL's flipped render targets and produced black roofs).
                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 n = normalize(i.normalWS); n = dot(n, viewDir) < 0 ? -n : n;
                float3 albedo, emission, normalTS; float metallic, smoothness, occlusion;
                OrlaneSurface(i.positionWS, n, i.color, i.uv, albedo, metallic, smoothness, emission, occlusion, normalTS);
                if (_ImportedPBR > .5) {
                    float3 t = normalize(i.tangentWS.xyz); float3 b = cross(n, t) * (i.tangentWS.w > 0 ? 1 : -1);
                    n = normalize(TransformTangentToWorld(normalTS, half3x3(t, b, n)));
                }

                InputData input = (InputData)0;
                input.positionWS = i.positionWS; input.normalWS = n;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fogFactor;
                input.bakedGI = SAMPLE_GI(i.staticLightmapUV, i.vertexSH, n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = SAMPLE_SHADOWMASK(i.staticLightmapUV);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo; s.metallic = metallic; s.smoothness = smoothness; s.occlusion = occlusion;
                s.emission = emission; s.alpha = 1; s.normalTS = float3(0, 0, 1);
                half4 c = UniversalFragmentPBR(input, s);
                c.rgb = MixFog(c.rgb, i.fogFactor);
                return c;
            }
            ENDHLSL
        }

        Pass {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vert(Attributes v) : SV_POSITION {
                float3 ws = TransformObjectToWorld(v.positionOS.xyz), nw = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - ws);
            #else
                float3 dir = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nw, dir));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return cs;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }

        Pass {
            Name "Meta"
            Tags { "LightMode"="Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature EDITOR_VISUALIZATION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 color : TEXCOORD2; float2 uv : TEXCOORD3; };
            Varyings vert(Attributes v) {
                Varyings o; o.uv = v.uv0;
                o.positionCS = UnityMetaVertexPosition(v.positionOS.xyz, v.uv1, v.uv2);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target {
                float3 albedo, emission, normalTS; float metallic, smoothness, occlusion;
                OrlaneSurface(i.positionWS, normalize(i.normalWS), i.color, i.uv, albedo, metallic, smoothness, emission, occlusion, normalTS);
                MetaInput m = (MetaInput)0;
                m.Albedo = albedo; m.Emission = emission;
                return UnityMetaFragment(m);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
