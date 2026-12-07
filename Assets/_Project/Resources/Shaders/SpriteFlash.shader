// 스프라이트 + 흰색 채우기(Phaser setTintFill) — _Flash 0~1 = 원래 색 ↔ _FlashColor. 정점 색(SpriteRenderer.color)은 곱한다.
// URP 2D 렌더러는 LightMode 태그가 없는 패스를 SRPDefaultUnlit로 그린다 (불빛 영향 없음 = 웹과 같음).
Shader "Game/SpriteFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Flash ("Flash", Range(0, 1)) = 0
        _FlashColor ("Flash Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Flash;
            fixed4 _FlashColor;
            struct a2v { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                fixed3 rgb = lerp(t.rgb * i.color.rgb, _FlashColor.rgb, _Flash);
                return fixed4(rgb, t.a * i.color.a);
            }
            ENDCG
        }
    }
}
