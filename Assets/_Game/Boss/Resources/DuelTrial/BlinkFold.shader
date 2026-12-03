Shader "Boss/BlinkFold"
{
 Properties {
   [PerRendererData] _MainTex("Sprite",2D)="white"{}
   [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1)
   [HideInInspector] _RendererColor("Tint",Color)=(1,1,1,1)
   _Anchor("Feet, direction, height",Vector)=(0,0,1,1.9)
   _Fold("Fold amount",Float)=0
   _Mark("Silhouette, departure or arrival",Float)=0
   _Age("Normalized time",Float)=0
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnitySprites.cginc"
   float4 _Anchor;
   float _Fold, _Mark, _Age;
   struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 original:TEXCOORD1;};
   float lean(float h) { return (.28*h-.065)*_Anchor.z; }
   float rand1(float x) {return frac(sin(x*37.321+8.57)*4851.34);}
   Vary vert(appdata_t i)
   {
     Vary o;
     float4 w=mul(unity_ObjectToWorld,UnityFlipSprite(i.vertex,_Flip));
     o.original=w.xy; o.uv=i.texcoord;
     if (_Mark<.5)
     {
       float h=(w.y-_Anchor.y)/_Anchor.w;
       w.x=lerp(w.x,_Anchor.x+lean(h),_Fold*.992);
       w.y+=_Fold*.047*(h-.4);
     }
     o.pos=mul(UNITY_MATRIX_VP,w); return o;
   }
   fixed4 frag(Vary i):SV_Target
   {
     float h=(i.original.y-_Anchor.y)/_Anchor.w;
     if (_Mark<.5)
     {
       float4 source=tex2D(_MainTex,i.uv);
       float lo=rand1(floor(h*25));
       float fade=smoothstep(.27,1,_Fold);
       float slivers=step(.75,lo)*fade;
       float gray=dot(source.rgb,float3(.30,.59,.11));
       float3 steel=lerp(float3(.13,.065,.21),float3(.85,.77,.95),gray);
       return float4(lerp(source.rgb,steel,fade)+float3(.16,.10,.22)*slivers,source.a*(1-slivers*.76)*(1-smoothstep(.90,1,_Fold)));
     }
     float t=_Age;
     bool arrive=_Mark>1.5;
     float energy=smoothstep(0,arrive?.12:.25,t)*(1-smoothstep(arrive?.46:.42,1,t));
     float n=saturate((h-.028)/1.04);
     float taper=pow(saturate(sin(3.14159*n)),.72);
     float wobble=(.015*sin(h*23)+.009*sin(h*59)) * taper;
     float x=i.original.x-_Anchor.x-lean(h)-wobble;
     float aa=max(.005,.72*fwidth(x));
     float width=(arrive?.069:.095)*taper*energy*(.84+.16*sin(h*17));
     float sd=abs(x)-width;
     float body=(1-smoothstep(-aa,aa,sd))*taper;
     float edge=(1-smoothstep(.005,.006+aa,abs(sd)))*taper;
     float glow=exp(-max(0,sd)*33)*taper*.22;
     float3 ink=lerp(float3(.023,.012,.042),float3(.12,.047,.18),saturate(abs(x)/max(.006,width))*.7);
     float3 glint=lerp(float3(.49,.35,.64),float3(.92,.87,.97),saturate(x*30+.5));
     // Short strips trace the direction in which the cloak folds into the slit.
     float row=floor(h*13), seed=rand1(row+3);
     float tick=abs(frac(h*13)-(.27+seed*.49))*.145;
     float motion=arrive?t:(1-t);
     float side=seed>.47 ? 1:-1;
     float lateral=x*side;
     float cx=.07+(.12+.40*seed)*motion;
     float lengthX=(.035+.17*seed)*energy;
     float shard=saturate(1-abs(lateral-cx)/max(.01,lengthX)-tick/(.009+aa))*taper*step(.28,seed);
     float alpha=saturate(body+edge+glow+shard)*energy;
     float3 color=lerp(ink,glint,saturate(edge+.21*glow+shard));
     return float4(color,alpha);
   }
   ENDCG
  }
 }
}
