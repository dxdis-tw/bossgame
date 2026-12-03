Shader "Boss/SilverThread"
{
 Properties
 {
    [PerRendererData] _MainTex("Arena painting",2D)="white"{}
    _StoneTint("Paint tint",Color)=(1,1,1,1)
    _WorldUV("UV per world unit",Vector)=(.04,.07,0,0)
    _Arena("Extent",Vector)=(-13,13,0,0)
    _Cue("Time, lock, release, facing",Vector)=(0,.83,1.48,1)
    _Marks("Casting fingers, target",Vector)=(0,0,1,0)
    _Foreground("Silver and particles",Float)=0
    _Return("Parry position, age, active",Vector)=(0,0,0,0)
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
   struct Input {float4 p:POSITION;float2 uv:TEXCOORD0;};
   struct Vary {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float2 w:TEXCOORD1;};
   sampler2D _MainTex;
   float4 _StoneTint,_WorldUV,_Arena,_Cue,_Marks,_Return;
   float _Foreground;
   Vary vert(Input i){Vary o;o.p=UnityObjectToClipPos(i.p);o.w=mul(unity_ObjectToWorld,i.p).xy;o.uv=i.uv;return o;}
   float hash(float x){return frac(sin(x*37.37+11.4)*4267.67);}
   float ridge(float x){return lerp(hash(floor(x)),hash(floor(x)+1),frac(x));}
   float hair(float d,float w,float aa){return 1-smoothstep(w,w+aa,abs(d));}
   float2 rot(float2 p,float a){float c=cos(a),s=sin(a);return float2(c*p.x+s*p.y,-s*p.x+c*p.y);}
   float pier(float x)
   {
      // Five piers at the ends of the four arches in BattleArcade.
      float u=(x-_Arena.x)/max(.01,_Arena.y-_Arena.x);
      float span=abs(frac((u-.50)/.225+.5)-.5);
      return 1-smoothstep(.125,.20,span);
   }
   float4 frag(Vary i):SV_Target
   {
      float t=_Cue.x,lock=_Cue.y,snap=_Cue.z, dir=_Cue.w;
      float x=i.w.x,h=i.w.y-_Marks.w,aa=max(.006,fwidth(i.w.y)*.66);
      if (_Return.w>.5)
      {
         float age=saturate(_Return.z/.34);
         float2 p=i.w-_Return.xy;
         float sparks=0;
         [unroll] for(int j=0;j<9;j++)
         {
             float2 q=rot(p,j*2.399+.3);
             float radius=age*(.54+.58*hash(j+13));
             sparks=max(sparks,saturate(1-abs(q.x-radius)/(.11+.13*(1-age))-abs(q.y)/(.022+aa))*(1-age));
         }
         float along=-dir*p.x;
         float reverse=hair(p.y-.018*sin(p.x*6),.018,aa)*smoothstep(-.2,.1,along)*
             exp(-abs(along-age*6)*1.6)*(1-age);
         return float4(lerp(float3(.93,.58,.23),float3(1,.98,.86),sparks),saturate(2*sparks+reverse));
      }
      float age=t-snap;
      float distanceToHand=abs(x-_Marks.x);
      float wave=age-.0018*distanceToHand;
      float part=smoothstep(.018,.122,wave)*(1-smoothstep(.40,.90,wave));
      float impulse=exp(-max(0,wave-.125)*10)*sin(max(0,wave-.125)*29)*.085;
      float displacement=part*(1.14+impulse);
      float upper=pier(x-dir*displacement);
      float lowerPier=pier(x+dir*.24*displacement);
      float support=h>=0?upper:lowerPier;
      float rag=(ridge(x*1.87)-.5)*.072+(ridge(x*6.3)-.5)*.025;
      float gap=part*(.020+support*(.194+.061*ridge(x*.72)));
      float sd=abs(h-rag*part*(.30+.70*support))-gap;
      float fadeOut=1-smoothstep(.66,.99,age);
      float gather=smoothstep(.03,lock,t);
      float side=(h>=rag*part)?1:-1;
      if (_Foreground<.5)
      {
         float rawAlpha=smoothstep(0,.25,t)*fadeOut;
         float lower=1-smoothstep(.36,2.0,abs(h));
         float2 offset=float2(dir*(side>0?displacement:-.24*displacement*lower),
              side*(side>0?gap+.065*part:gap*lower));
         // Fade the sampled shift near the painting boundary to keep the edge inside its UVs.
         offset.x*=smoothstep(0,1.0,min(x-_Arena.x,_Arena.y-x));
         float3 stone=tex2D(_MainTex,saturate(i.uv-offset*_WorldUV.xy)).rgb*_StoneTint.rgb;
         float lum=dot(stone,float3(.24,.64,.12));
         float shade=smoothstep(.16,lock,t)*.40*(1-smoothstep(.025,.5,age));
         stone=lerp(stone,lerp(stone*.48,lum*float3(.49,.54,.60),.42),shade/.62);
         float interior=(1-smoothstep(-aa,aa,sd))*saturate(part*12);
         float depth=saturate(abs(h-rag*part)/max(.018,gap));
         float3 cut=lerp(float3(.012,.009,.029),float3(.133,.080,.18),depth*depth);
         // Freshly exposed stone planes catch a different light on each side.
         float face=smoothstep(.44+.18*ridge(x*5.4),.85,depth)*support;
         float chisel=.65+.26*ridge(x*10.6)+.12*ridge(x*31.4+h*8);
         float3 faceColor=side>0?float3(.26,.21,.17):float3(.43,.34,.24);
         cut=lerp(cut,faceColor*chisel,face);
         float grain=hair(h+.045*ridge(x*3)+.018*sin(x*11),.004,aa)
                 *smoothstep(.54,.82,ridge(x*2.5));
         cut+=grain*float3(.36,.30,.49);
         float stoneLip=hair(sd-.024,.013,aa)*part;
         float shadow=exp(-max(0,sd)*6.7)*part*.27;
         return float4(lerp(stone*(1-shadow),cut,interior)+stoneLip*lerp(float3(.12,.09,.18),float3(.58,.47,.34),support),rawAlpha);
      }
      float trace=0, filings=0;
      // Filings drift on separate paths, snap into the locked height, then freeze.
      [unroll] for(int k=0;k<4;k++)
      {
          float cell=floor(x*1.35+float(k)*.63),seed=hash(cell+50*k);
          float slide=1-gather;
          float local=(frac(x*1.35+float(k)*.63)-(.21+.56*seed))*.74;
          float y0=(k%2==0?1:-1)*(.16+1.05*hash(cell+19*k))*slide;
          float py=h-y0;
          float lean=local*(.62-seed)*slide;
          float streak=saturate(1-abs(local)/(.028+.087*seed+.055*gather)-abs(py-lean)/(.009+.010*seed+aa));
          filings+=streak*(.33+.61*seed)*smoothstep(.01,.21,t)*step(.12,seed);
      }
      float reveal=smoothstep(-.9,.3,22*gather-distanceToHand);
      float strand=hair(h,.012+.006*gather,aa)*reveal*gather;
      float halo=exp(-abs(h)*32)*.17*reveal*gather;
      float lockFlash=exp(-max(0,t-lock)*14)*step(lock,t);
      float pinDistance=abs(x-_Marks.z);
      float catchLight=exp(-pinDistance*14-abs(h)*38)*lockFlash;
      float guide=(strand+halo+filings+catchLight)*(1-step(0,age));
      float2 palm=i.w-_Marks.xy;
      float pin=exp(-abs(palm.x)*8-abs(palm.y)*37)+exp(-abs(palm.x)*38-abs(palm.y)*11);
      pin*=smoothstep(0,.15,t)*(1-smoothstep(-.005,.08,age));
      float impact=step(0,wave)*exp(-max(0,wave)*11);
      float filament=hair(h,.020+.035*impact,aa)*impact;
      float flare=exp(-abs(h)*(16+14*(1-impact)))*impact;
      float rim=hair(sd,.011,aa)*part*(.14+.68*support);
      float glints=hair(sd-.047,.005,aa)*part*support*smoothstep(.41,.78,ridge(x*4.4));
      // Flecks separate from the freshly exposed lips and settle as the arcade returns.
      float debris=0;
      [unroll] for(int j=0;j<3;j++)
      {
          float cell=floor(x*1.68+j*.37);
          float seed=hash(cell+j*27);
          float u=(frac(x*1.68+j*.37)-.5)*.595;
          float a=max(0,wave);
          float sy=(j==1?-1:1)*(.072+(1.9+1.9*seed)*a)-3.55*a*a;
          float2 q=rot(float2(u,h-sy),seed*1.7+.42+a*2);
          float chip=saturate(1-abs(q.x)/(.07+.13*seed)-abs(q.y)/(.035+aa))*max(upper,lowerPier);
          debris=max(debris,chip*step(.27,seed)*smoothstep(.016,.10,wave)*(1-smoothstep(.32,.80,wave)));
      }
      float cold=saturate(guide+pin*.85+filament+.78*flare+rim+glints+debris);
      float3 silver=lerp(float3(.64,.76,.90),float3(.99,.99,1),saturate(pin+lockFlash*.55+impact+strand*.30));
      silver=lerp(silver,float3(.86,.76,.64),saturate(rim*.70+glints));
      silver=lerp(silver,float3(.74,.61,.42),debris*.88);
      return float4(silver,cold*fadeOut);
   }
   ENDCG
  }
 }
}
