// Agir agir akan, parlak, dalgali cikolata.
Shader "Candy/Chocolate River"
{
    Properties
    {
        _DarkColor ("Dark Chocolate", Color) = (0.27, 0.12, 0.06, 1)
        _LightColor ("Milk Chocolate", Color) = (0.58, 0.31, 0.16, 1)
        _Speed ("Flow Speed", Float) = 0.5
        _Waves ("Wave Strength", Float) = 0.35
        _Shine ("Shine", Range(0, 2)) = 0.7
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DarkColor;
                half4 _LightColor;
                float _Speed;
                float _Waves;
                half _Shine;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // Birbirini buken dalgalar: karistirilan cikolata gibi girdaplar yapar.
            float Height(float2 p)
            {
                float t = _Time.y * _Speed;
                p.x -= t * 0.8;
                for (int i = 0; i < 3; i++)
                {
                    p += 0.55 * sin(p.yx * 1.7 + float2(t, -t * 0.8) + i * 1.9);
                }
                return sin(p.x * 1.3) * cos(p.y * 1.6) * 0.5 + 0.5;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float h = Height(p);
                float hx = Height(p + float2(0.06, 0));
                float hz = Height(p + float2(0, 0.06));
                float top = saturate(input.normalWS.y);
                float3 wave = float3(h - hx, 0, h - hz) / 0.06 * _Waves * top;
                float3 normal = normalize(input.normalWS + wave);

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half diffuse = saturate(dot(normal, light.direction)) * light.shadowAttenuation;
                half shine = pow(saturate(dot(normal, normalize(light.direction + view))), 60) * light.shadowAttenuation;
                // Gokyuzunden gelen yumusak parlama, golgede de gorunur.
                half sky = pow(saturate(dot(normal, normalize(view + float3(0.35, 0.5, 0.2)))), 24) * 0.25;

                half3 base = lerp(_DarkColor.rgb, _LightColor.rgb, smoothstep(0.15, 0.95, h));
                half3 color = base * (SampleSH(normal) + light.color * diffuse * 0.8);
                color += (shine * light.color + sky) * _Shine * half3(1, 0.88, 0.75);
                color = MixFog(color, input.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DarkColor;
                half4 _LightColor;
                float _Speed;
                float _Waves;
                half _Shine;
            CBUFFER_END

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DarkColor;
                half4 _LightColor;
                float _Speed;
                float _Waves;
                half _Shine;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
