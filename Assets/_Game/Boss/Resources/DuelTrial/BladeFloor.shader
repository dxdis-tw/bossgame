Shader "Boss/DuelBladeFloor" {
Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} _Floor ("Floor", Float) = -1000 _Reflection ("Steel reflection", Vector) = (0,0,0,0) }
SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct In {float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
 struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float height:TEXCOORD1; fixed4 color:COLOR;};
 sampler2D _MainTex; float _Floor; float4 _Reflection;
 Out vert(In v) {Out o; o.pos=UnityObjectToClipPos(v.pos); o.height=mul(unity_ObjectToWorld,v.pos).y; o.uv=v.uv; o.color=v.color; return o;}
 fixed4 frag(Out i):SV_Target {clip(i.height-_Floor);
     fixed4 steel = tex2D(_MainTex,i.uv)*i.color;
     float band = 1 - smoothstep(.012,.085,abs(i.uv.y-_Reflection.x));
     steel.rgb += float3(.44,.48,.50)*band*_Reflection.y*smoothstep(.02,.4,steel.a);
     return steel;}
 ENDCG
 }
}
}
