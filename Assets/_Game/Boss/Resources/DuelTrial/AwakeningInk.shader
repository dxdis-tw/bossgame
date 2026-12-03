Shader "Boss/AwakeningInk" {
    Properties {
        [PerRendererData] _MainTex ("Painted glove", 2D) = "white" {}
        _Patch ("Atlas region", Vector) = (0,0,1,1)
        _Heat ("Ember intensity", Range(0,1)) = 0
        _Age ("Ignition time", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha One
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            float4 _Patch;
            float _Heat, _Age;
            Varying vert(Input v) {
                Varying o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            fixed4 frag(Varying i) : SV_Target {
                float2 palm = (i.uv - _Patch.xy) * _Patch.zw;
                fixed4 glove = tex2D(_MainTex, i.uv);
                // Preserve the painted gaps between the fingers as the leather catches the light.
                float2 toPalm = (palm - float2(.53,.53)) * float2(.91,1.06);
                float reflected = exp(-19 * dot(toPalm,toPalm)) * glove.a * (.24 + 1.25 * glove.r);
                float2 toEmber = palm - float2(.61 + .025*sin(16*_Age), .58 + .07*sin(7*_Age));
                float radius = dot(toEmber,toEmber);
                float glow = exp(-42 * radius);
                float coal = exp(-480 * radius);
                float3 light = float3(.78,.095,.055) * reflected
                             + float3(.37,.018,.010) * glow + float3(.85,.25,.095) * coal;
                return fixed4(light, _Heat);
            }
            ENDCG
        }
    }
}
