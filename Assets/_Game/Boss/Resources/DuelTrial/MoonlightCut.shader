Shader "Boss/MoonlightCut"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted moonlight", 2D) = "black" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _BlendFrame ("Next frame UV offset and blend", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One One
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnitySprites.cginc"
            float4 _BlendFrame;
            half4 frag(v2f i) : SV_Target
            {
                half3 a = tex2D(_MainTex, i.texcoord).rgb;
                half3 b = tex2D(_MainTex, i.texcoord + _BlendFrame.xy).rgb;
                half3 moon = lerp(a, b, _BlendFrame.z);
                return half4(moon * i.color.rgb * i.color.a, 0);
            }
            ENDCG
        }
    }
}
