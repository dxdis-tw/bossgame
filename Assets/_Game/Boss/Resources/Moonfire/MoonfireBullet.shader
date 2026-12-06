Shader "Boss/MoonfireBullet"
{
    // Boss 的月光火球子彈（12-07 D）：照 MoonlightCut（黑底圖＋疊加發光、相鄰兩格混合），再加上尾巴的柔邊裁切（_Reveal：從這個 u 往右淡入），讓火球從手心長出來
    Properties
    {
        [PerRendererData] _MainTex ("Painted fire", 2D) = "black" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _BlendFrame ("Next frame UV offset and blend", Vector) = (0,0,0,0)
        [PerRendererData] _Reveal ("Cut u, feather u", Vector) = (0,0.0001,0,0)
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
            float4 _Reveal;
            half4 frag(v2f i) : SV_Target
            {
                half3 a = tex2D(_MainTex, i.texcoord).rgb;
                half3 b = tex2D(_MainTex, i.texcoord + _BlendFrame.xy).rgb;
                half3 fire = lerp(a, b, _BlendFrame.z);
                half keep = saturate((i.texcoord.x - _Reveal.x) / max(_Reveal.y, 0.00001));
                return half4(fire * keep * i.color.rgb * i.color.a, 0);
            }
            ENDCG
        }
    }
}
