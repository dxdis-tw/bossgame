Shader "BossGame/Arena heat wake"
{
    Properties { [PerRendererData] _MainTex ("Backdrop", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; float2 world : TEXCOORD3; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            float4 _Segments[24], _Ages[24];
            float2 _WorldToUV;
            float _WakeTime;
            int _WakeCount;
            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * unity_SpriteColor;
                o.world = TransformObjectToWorld(input.positionOS).xy;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 offset = 0;
                [loop] for (int n = 0; n < _WakeCount; n++)
                {
                    float4 s = _Segments[n], a = _Ages[n];
                    float2 rel = i.world - s.xy, normal = float2(-s.w, s.z);
                    float behind = -dot(rel, s.zw);
                    float age = (a.x + behind / max(.01, a.z)) / a.y;
                    float side = dot(rel, normal);
                    if (behind < 0 || behind > a.w || age >= 1 || abs(side) > .4) continue;
                    float wave = dot(i.world, s.zw) * 4.6 - _WakeTime * 8;
                    float y = (side - .035 * sin(wave)) / (.085 + .12 * age);
                    float envelope = sin(3.14159 * age) * (1-age) * exp(-y*y) * smoothstep(0,.12,a.w-behind);
                    offset += (.085 * normal * sin(wave + y * 1.8) + .042 * s.zw * cos(.8*wave-y)) * envelope;
                }
                i.uv += clamp(offset,-.115,.115)*_WorldToUV;
                return CommonUnlitFragment(i,i.color);
            }
            ENDHLSL
        }
    }
}
