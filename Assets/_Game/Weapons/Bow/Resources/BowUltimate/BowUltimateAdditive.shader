Shader "BossGame/BowUltimateAdditive"
{
    // 弓的大招的「發光」（A，12-07）：顏色往畫面上加（相加混合），越疊越亮；黑色 = 看不見。
    // 照 D 的 Boss/Resources/DuelTrial/MoonlightCut.shader 寫（這個專案的 URP 2D 已經證實可以用）。
    // 畫上去的亮度 = 圖的 RGB × 圖的透明度 × SpriteRenderer 的顏色 × 顏色的透明度：
    //   - Codex 畫的黑底的圖（法陣、爆炸）：黑色加上去不變 = 看不見
    //   - 白色＋透明度的圖（柔光、星芒、光束）：透明的地方不加
    // 放在 Resources 裡：BowUltimateFx 用 Resources.Load 讀，出 Build 也會帶著。
    // 每張圖一個材質（BowUltimateFx.LightMaterialFor），不要讓不同的圖共用材質（見 CLAUDE.md「踩過的坑」：連在一起畫會拿錯圖）
    Properties
    {
        [PerRendererData] _MainTex ("Light", 2D) = "black" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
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
            half4 frag(v2f i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.texcoord);
                return half4(t.rgb * t.a * i.color.rgb * i.color.a, 0);
            }
            ENDCG
        }
    }
}
