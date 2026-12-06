Shader "Boss/MoonlightCut"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _Lunar ("Mode, intensity, time", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            float4 _Lunar;
            Pixel vert(Input v) { Pixel o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            float inkLine(float distance, float width) {
                return 1-smoothstep(width, width+max(.006,fwidth(distance)), abs(distance));
            }
            fixed4 frag(Pixel i):SV_Target
            {
                float2 p=i.uv*2-1;
                float time=_Lunar.z;
                float3 silver=float3(.85,.98,1), blue=float3(.21,.64,.87);
                float edge, body, bloom, detail;
                if (_Lunar.x < .5)
                {
                    float r=length(p);
                    float pulse=.93+.07*sin(time*5.2);
                    float disk=1-smoothstep(.143,.16,r);
                    float shadow=smoothstep(.112,.14,length(p-float2(-.047,.023)));
                    body=disk*(.18+.82*shadow);
                    float halo=inkLine(r-.26,.006)*smoothstep(-.70,.15,p.y/max(.01,r));
                    float rays=exp(-abs(p.x+.23*p.y)*92-abs(p.y)*6) + exp(-abs(p.y-.23*p.x)*105-abs(p.x)*8);
                    edge=(body*.89 + rays*.7)*pulse;
                    detail=halo*.58;
                    bloom=exp(-r*6)*.63*pulse;
                }
                else
                {
                    float y=p.y;
                    float taper=saturate(1-y*y);
                    float front=.58-1.1*y*y+.18*y;
                    float d=front-p.x;
                    float width=(.21+.07*sin(y*3.8+time*2.4))*taper;
                    float ends=smoothstep(0,.12,taper);
                    edge=inkLine(d,.011+.01*taper)*ends;
                    body=smoothstep(-.014,.012,d)*(1-smoothstep(width*.46,width+.003,d))*ends;
                    float ridge=inkLine(d-width*.68,.008)*ends;
                    float wake=inkLine(d-(.32+.10*sin(y*3.4+time*3))*taper,.006)*taper;
                    detail=ridge*.62+wake*.47;
                    bloom=exp(-abs(d)*11)*taper*.43;
                }
                float alpha=saturate(edge*.9+body*.81+detail*.67+bloom*.31)*_Lunar.y;
                float3 light=(silver*(edge*.78+detail*.52)+lerp(blue,silver,.54)*body*.84+blue*bloom)*_Lunar.y;
                return float4(light,alpha);
            }
            ENDCG
        }
    }
}
