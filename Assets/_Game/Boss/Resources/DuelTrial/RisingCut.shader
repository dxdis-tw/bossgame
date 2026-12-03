Shader "Boss/RisingCut"
{
 Properties
 {
    _Backdrop ("Arena backdrop",2D)="black"{}
    _SceneTint ("Scene tint",Color)=(1,1,1,1)
    _SceneUV ("World to UV",Vector)=(0,0,0,0)
    _Stroke ("Length, direction, parried",Vector)=(1,1,0,0)
    _HasBackdrop ("Backdrop bound",Float)=0
    _Age ("Time",Float)=0
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
   struct Varying {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float2 world:TEXCOORD1;};
   sampler2D _Backdrop;
   float4 _SceneTint, _SceneUV, _Stroke;
   float _Age, _HasBackdrop;
   Varying vert(Input i) {Varying o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.world=mul(unity_ObjectToWorld,i.vertex).xy;return o;}
   float noise1(float x) {float n=floor(x);return lerp(frac(sin(n*46.2+12)*3489.3),frac(sin((n+1)*46.2+12)*3489.3),frac(x));}
   float4 frag(Varying i):SV_Target
   {
     float len=_Stroke.x, dist=i.uv.x*(len+.9), u=saturate(dist/len);
     float y=(i.uv.y-.5)*2.6;
     float aa=max(.006,fwidth(y)*.74);
     if(_Stroke.w>.5)
     {
       float2 at=float2(dist-len,y);
       float age=saturate(_Age/.29);
       float chips=0;
       [unroll] for(int k=0;k<6;k++)
       {
         float a=.38+k*2.39996;
         float2 d=float2(cos(a),sin(a));
         float x=dot(at,d)-(.028+(.41+.1*sin(k*5))*age);
         float halfL=.12*(1-age)+.012;
         float v=dot(at,float2(-d.y,d.x));
         chips=max(chips,saturate(1-abs(x)/halfL-abs(v)/(.026*(1-age)+aa*.6)));
       }
       float thread=(1-smoothstep(.012,.012+aa,abs(y-.015*sin(u*12))))*smoothstep(0,.14,u)*step(dist,len)*smoothstep(u-.18,u+.02,.55+_Age*20)*(1-smoothstep(.06,.20,_Age));
       float light=saturate(1-length(at)/(.15*(1-age)+.01))*(1-age);
       return float4(lerp(float3(.44,.36,.64),float3(1,.85,.55),saturate(chips+light)*1.6),saturate(thread+chips*2+light)*(1-age*age));
     }
     float open=smoothstep(0,.047,_Age)*(1-smoothstep(.14,.47,_Age));
     float front=smoothstep(-.03,.11,saturate(_Age/.059)*1.15-u);
     float envelope=pow(saturate(sin(u*3.14159)),.64)*front;
     float seam=envelope*(.048*(noise1(dist*3.3)-.5)+.024*(noise1(dist*9)-.5));
     float across=y-seam, side=sign(across);
     float gap=envelope*open*(.080+.052*noise1(dist*3.7));
     float lip=abs(across)-gap;
     float zone=envelope*(1-smoothstep(.14,.94,abs(across)))*open;
     float2 normal=float2(-_Stroke.z,_Stroke.y);
     float2 motion=side*(normal*.12+_Stroke.yz*.36)*zone;
     float3 stone=tex2D(_Backdrop,(i.world-motion)*_SceneUV.xy+_SceneUV.zw).rgb*_SceneTint.rgb;
     float rim=(1-smoothstep(.008,.010+aa,abs(lip)))*envelope;
     float interior=1-smoothstep(-aa,aa,lip);
     float depth=saturate(abs(across)/max(.008,gap));
     float3 purple=lerp(float3(.011,.005,.028),float3(.125,.048,.21),depth*depth);
     float3 edge=side>0?float3(.76,.72,.93):float3(.41,.28,.62);
     float3 col=lerp(lerp(stone,purple,interior),edge,rim*.90);
     float transfer=smoothstep(0,.28,zone);
     float alpha=max(transfer*_HasBackdrop,max(interior,rim)*open*envelope);
     return float4(col,alpha);
   }
   ENDCG
  }
 }
}
