Shader "BossGame/Victory illustrated cutaway"
{
    Properties
    {
        _Drawing ("Wanderer", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Drawing); SAMPLER(sampler_Drawing);
            CBUFFER_START(UnityPerMaterial)
                float4 _Aperture, _Crop;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float bars = _Aperture.x, exposure = _Aperture.y;
                float edge = min(i.uv.y, 1. - i.uv.y) - bars;
                float opening = saturate(edge / max(fwidth(edge), .0001) + .5);
                if (opening == 0.) return half4(0, 0, 0, 1);
                if (exposure <= 0.) return half4(0, 0, 0, 1. - opening);

                float2 uv = float2(i.uv.x, (i.uv.y - bars) / (1. - 2. * bars));
                half3 paint = SAMPLE_TEXTURE2D(_Drawing, sampler_Drawing, _Crop.xy + uv * _Crop.zw).rgb;
                // Dip through shadow so the live face and the painted face never overlap.
                float cover = smoothstep(0., .45, exposure);
                float reveal = smoothstep(.45, 1., exposure);
                return half4(paint * reveal * opening, lerp(1., cover, opening));
            }
            ENDHLSL
        }
    }
}
