Shader "Wrongday/Horizonte"
{
    Properties
    {
        _Dia ("Panorámica diurna", 2D) = "white" {}
        _Noche ("Panorámica nocturna", 2D) = "black" {}
        _LuzDia ("Luz diurna", Range(0,1)) = 1
        _Crepusculo ("Crepúsculo", Range(0,1)) = 0
        _Bruma ("Bruma", Color) = (.65,.76,.84,1)
        _DireccionSol ("Dirección solar", Vector) = (.5,.7,.5,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Dia, _Noche;
            float _LuzDia, _Crepusculo;
            float4 _Bruma, _DireccionSol;
            struct Entrada { float4 vertex : POSITION; };
            struct Salida { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            Salida vert(Entrada v)
            {
                Salida o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            float4 frag(Salida i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float2 uv = float2(.5 - atan2(dir.z, dir.x) / (2 * UNITY_PI),
                                   .5 + asin(clamp(dir.y,-1,1)) / UNITY_PI);
                float3 dia = tex2D(_Dia, uv).rgb;
                float3 noche = tex2D(_Noche, uv).rgb;
                float3 sol = normalize(_DireccionSol.xyz);
                float alineacion = saturate(dot(dir, sol));
                float calidez = _Crepusculo * (.22 + .78 * pow(alineacion, 3));
                float3 cielo = lerp(noche * .72, dia * lerp(float3(1,1,1), float3(1.12,.62,.45), calidez), _LuzDia);
                float horizonte = 1 - smoothstep(-.08,.19, dir.y);
                cielo = lerp(cielo, _Bruma.rgb, horizonte * .76);
                float visible = smoothstep(-.012,.015,sol.y);
                float3 colorSol = lerp(float3(1,.94,.79), float3(1,.48,.18), _Crepusculo);
                float radio = length(dir - sol);
                float pixel = max(fwidth(radio), .0003);
                float disco = 1 - smoothstep(.00465 - pixel, .00465 + pixel, radio);
                cielo += visible * colorSol * (3 * disco + .13 * exp(-radio * 21));
                return float4(cielo,1);
            }
            ENDHLSL
        }
    }
}
