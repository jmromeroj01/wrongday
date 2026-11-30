Shader "Wrongday/Follaje urbano"
{
    Properties
    {
        _BaseMap ("Silueta del follaje", 2D) = "white" {}
        _BaseColor ("Hoja", Color) = (.42,.59,.22,1)
        _Punta ("Puntas", Color) = (.64,.76,.36,1)
        _Petalo ("Flores", Color) = (.94,.78,.51,1)
        _EsFlor ("Usar zona de pétalos", Float) = 0
        _Viento ("Flexión", Range(0,.04)) = .018
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Punta, _Petalo;
                float _EsFlor, _Viento;
            CBUFFER_END
            struct Entrada { float4 vertice:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Salida { float4 clipPos:SV_POSITION; float2 uv:TEXCOORD0; float3 mundo:TEXCOORD1; half bruma:TEXCOORD2; half punta:TEXCOORD3; };
            Salida Vert(Entrada v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Salida o;
                o.mundo = TransformObjectToWorld(v.vertice.xyz);
                float3 raiz = TransformObjectToWorld(float3(0,0,0));
                o.punta = saturate((o.mundo.y-raiz.y)*3.5);
                float fase = dot(raiz.xz,float2(.46,.22)) + _Time.y*1.9;
                o.mundo.xz += float2(1,.37)*_Viento*o.punta*o.punta*(sin(fase)+.24*sin(fase*2.7));
                o.clipPos = TransformWorldToHClip(o.mundo);
                o.uv = v.uv;
                o.bruma = ComputeFogFactor(o.clipPos.z);
                return o;
            }
            half4 Frag(Salida i):SV_Target
            {
                half4 muestra = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
                clip(muestra.a-.4h);
                half3 albedo = lerp(_BaseColor.rgb,_Punta.rgb,i.punta) * (.84h+.16h*saturate(muestra.g*4));
                // La textura de Holotna separa los pétalos azules de los tallos verdes.
                half petalos = smoothstep(.005h,.045h,muestra.b-muestra.g*.76h) * _EsFlor;
                albedo = lerp(albedo,_Petalo.rgb*(.76h+.24h*saturate(muestra.b*4)),petalos);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 sombra = ComputeScreenPos(TransformWorldToHClip(i.mundo));
                #else
                    float4 sombra = TransformWorldToShadowCoord(i.mundo);
                #endif
                Light sol = GetMainLight(sombra);
                // Las hojas cruzadas reciben luz por ambas caras.
                half3 luz = max(SampleSH(half3(0,1,0)),0) +
                    sol.color * sol.shadowAttenuation * saturate(sol.direction.y*.65h+.32h);
                return half4(MixFog(albedo*luz,InitializeInputDataFog(float4(i.mundo,1),i.bruma)),1);
            }
            ENDHLSL
        }
    }
}
