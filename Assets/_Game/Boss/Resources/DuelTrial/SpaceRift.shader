Shader "Boss/SpaceRift" {
Properties {
    _Backdrop ("Arena painting", 2D) = "black" {}
    _SceneUV ("World to backdrop UV", Vector) = (0,0,0,0)
    _SceneTint ("Backdrop tint", Color) = (1,1,1,1)
    _Shape ("Front, width, intensity, time", Vector) = (0,0,0,0)
    _Details ("Length, rupture, backdrop, blade trail", Vector) = (1,0,0,0)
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
 struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
 struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; };
 float4 _Shape, _Details, _SceneUV, _SceneTint;
 sampler2D _Backdrop;
 Varying vert(Input i) {Varying o; o.pos=UnityObjectToClipPos(i.vertex); o.uv=i.uv; o.world=mul(unity_ObjectToWorld,i.vertex).xy;return o;}
 float hash(float x) {return frac(sin(x*127.1+17.31)*43758.54);}
 float ridge(float x) {float k=floor(x);return lerp(hash(k),hash(k+1),frac(x));}
 float thinStroke(float d,float width,float aa) {return 1-smoothstep(width,width+aa,abs(d));}
 float4 frag(Varying i):SV_Target {
    float u=i.uv.x, v=i.uv.y;
    if (_Details.w>.5) {
        // u is the age of a sampled blade segment and v runs from hilt to tip.
        float ageFade=pow(saturate(1-u),.8);
        float rim=thinStroke(v-.956,.015,.022);
        float engraving=thinStroke(v-.75,.008,.018)*.45;
        float fill=smoothstep(.32,.94,v)*(.64+.26*sin(v*9));
        float body=ageFade*fill;
        return float4(body*float3(.17,.045,.24)+ageFade*(rim+engraving)*float3(.82,.79,1), body*.55+rim*ageFade*.35);
    }
    float progress=_Shape.x;
    float present=1-smoothstep(progress-.004,progress+.003,u);
    if (present<=0 || _Shape.z<=.001) discard;
    float pos=u*_Details.x;
    float endcap=pow(saturate(sin(3.14159*saturate(u/max(progress,.01)))),.72);
    float y=(v-.5)*2.2;
    float angular=ridge(pos*1.62)-.5;
    float center=endcap*(.30*(u-.46)+.21*angular+.068*(ridge(pos*5.1)-.5));
    center+=endcap*.056*sign(angular)*smoothstep(.05,.27,abs(angular));
    float side=sign(y-center);
    float profile=.59+.58*ridge(pos*1.85 + (side>0 ? 0:7))+.21*ridge(pos*6.5);
    float halfWidth=endcap*_Shape.y*profile;
    float gap=abs(y-center)-halfWidth;
    float aa=max(.009,fwidth(y)*.8);
    float inner=1-smoothstep(-aa,aa,gap);
    float rim=thinStroke(gap,.014+_Details.y*.008,aa);
    float fringe=exp(-max(0,gap)*30)*smoothstep(-aa,aa,gap)*endcap;
    float lip=(1-smoothstep(0,.15*endcap+.004,gap))*smoothstep(-aa,aa,gap)*endcap;
    float t=_Shape.w;
    // The two exposed lips show opposite offsets of the actual painted columns.
    float2 shift=float2(side*.18,-side*.41)*endcap*min(1,_Shape.y*3.2);
    float2 scene=(i.world+shift)*_SceneUV.xy+_SceneUV.zw;
    float3 stone=tex2D(_Backdrop,scene).rgb*_SceneTint.rgb;
    float depth=saturate(abs(y-center)/max(.009,halfWidth));
    float3 voidColor=lerp(float3(.004,.003,.017),float3(.13,.022,.17),depth*depth);
    float vein=abs(y-center+halfWidth*.40*sin(9*u+t*2.9)+halfWidth*.24*(ridge(pos*11+t*.55)-.5));
    voidColor+=float3(.30,.15,.50)*thinStroke(vein,.002,aa*.7)*(.3+.7*ridge(pos*9+.1))*endcap;
    float3 edgeColor=lerp(float3(.29,.77,1.0),float3(1.0,.35,.51),step(0,side));
    edgeColor=lerp(edgeColor,float3(1,.19,.28),_Details.y*.40);
    float3 hot=lerp(edgeColor,float3(1,.91,.97),.48+_Details.y*.13);
    // Shards of the rim separate at acute angles instead of expanding as a circular blast.
    float cell=floor(pos*3.7+side*2);
    float seed=hash(cell+side*12);
    float sx=frac(pos*3.7+side*2)-.5;
    float shardY=(.065+seed*.25)*endcap*min(1,_Shape.y*4);
    float shard=thinStroke(gap-shardY-sx*(.18+seed*.28),.014*(1-abs(sx)*2),aa*.67)
               *saturate(1-abs(sx)*3.4)*step(.40,seed)*endcap*min(1,_Shape.y*5);
    // Each angular chip carries a separate displaced fragment of the arena painting.
    float slabCell=floor(pos*2.15 + side*.24);
    float variation=hash(slabCell+side*19);
    float across=frac(pos*2.15+side*.24)-.5;
    float energy=saturate(_Shape.y*3.1);
    float drift=(.09+variation*.32)*endcap*energy;
    float diagonal=across*(.10+.32*variation);
    float top=drift+diagonal;
    float thickness=(.034+.10*variation)*saturate(1-abs(across+.08)*2.5)*energy*endcap;
    float sd=max(abs(across+.045)-.40,abs(gap-top)-thickness);
    float chip=(1-smoothstep(0,aa,sd))*step(.34,variation)*energy;
    float chipRim=thinStroke(gap-top-thickness,.008,aa*.60)*chip;
    float2 tileShift=float2(side*(.24+variation*.39),-side*(.32+variation*.36))*energy;
    float3 tile=tex2D(_Backdrop,(i.world+tileShift)*_SceneUV.xy+_SceneUV.zw).rgb*_SceneTint.rgb;
    float3 chipColor=lerp(edgeColor*.27,tile,_Details.z*.83)+edgeColor*.085;
    float alpha=saturate(inner+rim+lip*.91+fringe*.32+shard*.9+chip*.94);
    float3 rgb=voidColor*inner + lerp(edgeColor*.23,stone,_Details.z*.78)*lip
                +hot*rim +edgeColor*(fringe*.30+shard*.95);
    rgb=lerp(rgb,chipColor,chip*.92)+hot*chipRim*.70;
    return float4(rgb,alpha)*(_Shape.z*present);
 }
 ENDCG
 }
}
}
