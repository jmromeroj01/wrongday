Shader "Wrong Day/Rotulo con profundidad"
{
    Properties { _MainTex ("Fuente", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            struct Entrada { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            Varyings Vert(Entrada entrada)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(entrada.vertex);
                o.uv=entrada.uv;
                o.color=entrada.color;
                return o;
            }
            fixed4 Frag(Varyings i):SV_Target { return fixed4(i.color.rgb, i.color.a*tex2D(_MainTex,i.uv).a); }
            ENDCG
        }
    }
}
