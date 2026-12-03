Shader "Boss/Archfall" {
 Properties {
    [PerRendererData] _MainTex ("Sprite",2D)="white" {}
    _Mode ("Surface",Float)=0
    _Beat ("Reveal, release, impact age, opacity",Vector)=(0,0,0,0)
    _BladeUV ("Sword atlas region",Vector)=(0,0,1,1)
    _Floor ("Arena floor",Float)=-1000
 }
 SubShader {
    Tags {"Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True"}
    Cull Off ZWrite Off Blend One OneMinusSrcAlpha
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
        struct Varying {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float wy:TEXCOORD1;};
        sampler2D _MainTex;float4 _Beat,_BladeUV,_MainTex_TexelSize;float _Mode,_Floor;
        Varying vert(Input i){Varying o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.wy=mul(unity_ObjectToWorld,i.vertex).y;return o;}
        float stroke(float d,float w,float aa){return 1-smoothstep(w,w+aa,abs(d));}
        float hash1(float a){return frac(sin(a*127.17+1.37)*42758.5);}
        float4 frag(Varying i):SV_Target {
            float2 uv=i.uv;
            float reveal=_Beat.x, fall=_Beat.y, age=_Beat.z, opacity=_Beat.w;
            float3 copper=float3(.92,.35,.12), ivory=float3(1,.88,.62), ruby=float3(.77,.028,.054);
            if(_Mode<.5) {
                // Light travels from the keystone down the two carved inner edges.
                float2 p=float2((uv.x-.5)*2.14,(uv.y-.04)*1.08);
                float r=length(p);float a=atan2(abs(p.x),max(.0001,p.y))/1.570796;
                float shown=(1-smoothstep(reveal-.04,reveal+.01,a))*smoothstep(-.01,.01,p.y);
                float aa=max(.004,fwidth(r)*.65);
                float inner=stroke(r-1,.011,aa);
                float outer=stroke(r-1.043,.006,aa)*(.32+.52*smoothstep(.1,.3,frac(a*11+.15)));
                float glow=exp(-abs(r-1)*35)*.34;
                float key=saturate(1-(abs(p.x)*8+abs(p.y-1.005)*17));
                float force=shown*opacity;
                return float4((copper*(outer+glow)+ivory*(inner*.82+key))*force,saturate(inner+outer+key+glow*.25)*force);
            }
            if(_Mode<1.5) {
                clip(i.wy-_Floor);
                fixed4 art=tex2D(_MainTex,uv);
                float2 blade=(uv-_BladeUV.xy)*_BladeUV.zw;
                float materialize=smoothstep(0,.085,reveal*1.12-(1-blade.y));
                float edge=saturate(art.a-tex2D(_MainTex,uv-float2(_MainTex_TexelSize.x*2,0)).a);
                float lum=dot(art.rgb,float3(.25,.60,.15));
                float scan=exp(-abs(reveal-(1-blade.y))*26)*(1-smoothstep(.92,1,reveal));
                float hot=exp(-abs(blade.y-(1-fall))*10)*fall*(1-fall)*3;
                float3 metal=art.rgb*.51+lerp(float3(.15,.042,.09),ivory,saturate(lum*1.7))*(.45+.40*lum);
                metal+=edge*lerp(float3(.78,.27,.23),float3(.82,.90,1),fall)+ivory*(scan+hot)*.80;
                float fleck=hash1(floor(blade.y*35)+floor(blade.x*9)*1.6);
                float dissolve=1-smoothstep(.26+.24*fleck,.49+.24*fleck,age);
                float alpha=art.a*materialize*opacity*dissolve;
                return float4(metal*alpha,alpha);
            }
            if(_Mode<2.5) {
                float x=(uv.x-.5)*2, y=(uv.y-.36)*2;
                float aa=max(.012,fwidth(y)*.6);
                // Long low brackets frame the actual contact lane on the stone.
                float pin=stroke(y,.075,aa)*saturate(1-abs(x));
                float chevron=stroke(abs(x)-(.67-.36*abs(y)),.033,.025)*saturate(1-abs(y)*1.8);
                float center=exp(-abs(x)*8-abs(y)*5);
                float hit=saturate(1-age/.32)*step(.0001,age);
                float impact=stroke(y-(.06+.79*(1-abs(x)))*hit,.032,aa)*hit*saturate(1-abs(x));
                float a=opacity*reveal;
                return float4((ruby*(pin+chevron+center*.45)+ivory*(center*(.32+fall)+impact))*a,saturate(pin+chevron+center+impact)*a);
            }
            if(_Mode>3.5) {
                // Stone spatters fan from the socket. Each piece tumbles and falls back under gravity.
                float2 q=float2((uv.x-.5)*1.72,(uv.y-.09)*.78);
                float t=saturate(age/.405);
                float dust=exp(-abs(q.y-.031)*37)*exp(-pow(abs(q.x)/(.08+.55*t),2))
                          *(1-smoothstep(.04,.75,t));
                float3 rgb=float3(.53,.37,.24)*dust*.40;
                float alpha=dust*.26;
                [unroll] for(int j=0;j<6;j++) {
                    float seed=hash1(j*1.91+reveal*7);
                    float side=fmod(j,2.0)<.5 ? -1.0 : 1.0;
                    float2 pos=float2(side*(.25+.52*seed)*t,
                        (.16+.38*hash1(j+reveal*21))*4*t*(1-t));
                    float turn=side*(.55+t*(1.7+seed*2.5));
                    float sn=sin(turn), cs=cos(turn);
                    float2 d=q-pos;
                    d=float2(cs*d.x+sn*d.y,-sn*d.x+cs*d.y);
                    float edge=abs(d.x)/(.030+.018*seed)+abs(d.y)/(.050+.046*seed);
                    float chip=(1-smoothstep(.67,1.18,edge))*smoothstep(0,.06,t);
                    float3 tint=lerp(float3(.32,.25,.20),ivory,saturate(.40-d.x*14+t*(-.36)));
                    rgb=lerp(rgb,tint,chip);alpha=max(alpha,chip);
                }
                return float4(rgb*opacity,saturate(alpha)*opacity);
            }
            float x=(uv.x-.5)*2;
            float tail=pow(1-uv.y,1.3)*smoothstep(0,.1,uv.y);
            float central=exp(-x*x*52);
            float slivers=stroke(abs(x)-(.21+.34*uv.y),.025,.032)*(1-uv.y)*.8;
            float force=tail*fall*opacity;
            return float4((copper*central*.52+ivory*slivers+ruby*exp(-x*x*7)*.3)*force,
                saturate(central*.37+slivers)*force);
        }
        ENDCG
    }
 }
}
