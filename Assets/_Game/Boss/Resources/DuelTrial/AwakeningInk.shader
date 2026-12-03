Shader "Boss/AwakeningInk" {
    Properties {
        [PerRendererData] _MainTex ("Ink atlas", 2D) = "white" {}
        _Mode ("Layer", Float) = 0
        _Section ("Rose-window quadrant", Float) = 0
        _Reveal ("Reveal", Range(0,1)) = 1
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varying { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float _Mode, _Section, _Reveal;
            Varying vert(Input v) {
                Varying o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            fixed4 frag(Varying i) : SV_Target {
                float2 p = frac(i.uv * 2) * 2 - 1;
                float angle = frac(atan2(p.x, p.y) / 6.2831853 + 1);
                float progress = 0;
                if (_Mode < 0.5) {
                    clip(.49 - abs(floor(angle * 4) - _Section));
                    progress = min(angle, 1-angle) * 2;
                } else if (_Mode < 1.5) {
                    progress = abs(p.x);
                } else if (_Mode < 2.5) {
                    progress = (.5 - p.y * .5);
                }
                fixed4 ink = tex2D(_MainTex,i.uv) * i.color;
                ink.a *= smoothstep(-.055,.055,_Reveal * 1.12 - .06 - progress);
                return ink;
            }
            ENDCG
        }
    }
}
