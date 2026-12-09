Shader "BossGame/Victory illustrated cutaway"
{
    Properties
    {
        _Drawing ("Wanderer", 2D) = "white" {}
        _Arcade ("Painted arcade", 2D) = "black" {}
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
            TEXTURE2D(_Arcade); SAMPLER(sampler_Arcade);
            CBUFFER_START(UnityPerMaterial)
                float4 _Shot, _Crop;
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
                float aspect = _Shot.x, open = _Shot.y, travel = _Shot.z, dir = _Shot.w;
                float x = (i.uv.x - .5) * aspect;
                float mid = .5 + clamp(x, -1., 1.) * .069 * dir;
                float edge = .284 * open - abs(i.uv.y - mid);
                float pixel = max(fwidth(edge), .0001);
                clip(edge + pixel * .5);
                float alpha = saturate(edge / pixel + .5) * smoothstep(0., .055, open);
                float eased = travel * travel * (3. - 2. * travel);
                float drift = eased - .5;
                float2 local = float2((i.uv.x - _Crop.w) * aspect, i.uv.y - .5);
                float2 artUV = _Crop.xy + local * _Crop.z * (1. - .07 * eased)
                    + float2(.07 * dir, -.016) * drift;
                bool footwork = dir < 0.;
                float soleHeight = artUV.y - .023;
                if (footwork)
                    artUV.y -= .045 * (1. - smoothstep(.06, .45, travel)) + .012 * smoothstep(.74, 1., travel);
                half4 art = SAMPLE_TEXTURE2D(_Drawing, sampler_Drawing, saturate(artUV));
                art.a *= step(0., min(min(artUV.x, artUV.y), min(1.-artUV.x, 1.-artUV.y)));
                // Sample the painting at the insert's magnification. The boot lands on its stone coping.
                float2 archUV = float2(.365 + x * .088 - .003 * dir * drift,
                    footwork ? .279 + soleHeight * .105 : .48 + (i.uv.y - .5) * .095);
                half3 arch = SAMPLE_TEXTURE2D(_Arcade, sampler_Arcade, saturate(archUV)).rgb;
                if (footwork)
                {
                    float2 fromSole = float2((artUV.x - .50) / .095, soleHeight / .014);
                    arch *= 1. - .32 * exp(-dot(fromSole, fromSole)) * smoothstep(.04, .45, travel);
                }
                half3 color = lerp(arch * half3(.43, .48, .52), art.rgb, art.a);
                // A narrow ink gutter and brass rule frame the moving opening.
                float rule = 1. - smoothstep(.0006, .0006 + pixel, abs(edge - .0055));
                color *= lerp(.20, 1., smoothstep(.007, .012, edge));
                color = lerp(color, half3(.51, .35, .17), rule * .78);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
