Shader "Sprites/Leg Splatter"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _EdgeStrength ("Edge Strength", Range(0,1)) = 0
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "PreviewType"="Sprite" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #include "UnitySprites.cginc"

            float4 _MainTex_TexelSize;
            half _EdgeStrength;

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                fixed4 color = tex2D(_MainTex, uv) * i.color;
                // Trace one source pixel inside the blood, including on tightly packed sprites.
                float2 stepUV = _MainTex_TexelSize.xy;
                half adjacent = min(tex2D(_MainTex, uv + float2(stepUV.x, 0)).a,
                                    tex2D(_MainTex, uv - float2(stepUV.x, 0)).a);
                adjacent = min(adjacent, min(tex2D(_MainTex, uv + float2(0, stepUV.y)).a,
                                             tex2D(_MainTex, uv - float2(0, stepUV.y)).a));
                color.rgb = lerp(color.rgb, fixed3(1, 0.82, 0.05), (1 - adjacent) * _EdgeStrength);
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
