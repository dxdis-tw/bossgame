Shader "Boss/DuelThunderDraw" {
    Properties {
        [PerRendererData] _MainTex ("Arc masks", 2D) = "white" {}
        _Front ("Blade progress", Float) = 0
        _Fade ("Tail opacity", Float) = 1
        _ReturnCut ("Return cut", Float) = 0
        _Particle ("Spark", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            float _Front, _Fade, _ReturnCut, _Particle;
            Varying vert(Input v) {
                Varying o; o.pos = UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o;
            }
            fixed4 frag(Varying i):SV_Target {
                fixed4 texel = tex2D(_MainTex,i.uv);
                if (_Particle > .5) {
                    float a = texel.a * i.color.a;
                    return float4(i.color.rgb * a, a * .72);
                }
                float behind = _Front - i.uv.x;
                float front = smoothstep(-.002,.037,behind);
                float freshness = 1-smoothstep(.08,.84,behind);
                float core = texel.r * (.70 + freshness*.30) * _Fade;
                float forks = texel.g * (.70 + freshness*.30) * _Fade * _Fade;
                float halo = texel.b * _Fade * (.63 + freshness*.37);
                float3 branchColor = lerp(float3(1,.59,.12),float3(.36,.68,1),.15+_ReturnCut*.75);
                float3 rgb = float3(1,.97,.79)*core + branchColor*forks*.90 + float3(.98,.35,.027)*halo*.82;
                float alpha = saturate(core*.92 + forks*.69 + halo*.30);
                return float4(rgb*front, alpha*front);
            }
            ENDCG
        }
    }
}
