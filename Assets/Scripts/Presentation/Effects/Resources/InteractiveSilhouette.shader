Shader "ReadIt/UI/Interactive Silhouette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _WidthPixels ("Width in screen pixels", Float) = 3
        _PulseSeconds ("Seconds per pulse", Float) = 1.4
        _OutlineColor ("Outline color", Color) = (0.909804, 0.874510, 0.772549, 1)
        _SpriteBounds ("Sprite UV bounds", Vector) = (0,0,1,1)
        [HideInInspector] _StencilComp ("Stencil comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil write mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil read mask", Float) = 255
        [HideInInspector] _ColorMask ("Color mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp]
            ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                fixed4 color : COLOR;
            };
            sampler2D _MainTex;
            fixed4 _OutlineColor;
            float4 _SpriteBounds, _ClipRect;
            float _WidthPixels, _PulseSeconds;

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.localPosition = v.vertex.xy;
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            half spriteAlpha(float2 uv)
            {
                float2 inside = step(_SpriteBounds.xy, uv) * step(uv, _SpriteBounds.zw);
                return tex2D(_MainTex, uv).a * inside.x * inside.y;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                fixed4 sprite = tex2D(_MainTex, i.uv);
                float2 dx = ddx(i.uv) * _WidthPixels;
                float2 dy = ddy(i.uv) * _WidthPixels;
                half lowest = min(spriteAlpha(i.uv + dx), spriteAlpha(i.uv - dx));
                lowest = min(lowest, min(spriteAlpha(i.uv + dy), spriteAlpha(i.uv - dy)));
                float2 diagA = (dx + dy) * 0.7071;
                float2 diagB = (dx - dy) * 0.7071;
                lowest = min(lowest, min(spriteAlpha(i.uv + diagA), spriteAlpha(i.uv - diagA)));
                lowest = min(lowest, min(spriteAlpha(i.uv + diagB), spriteAlpha(i.uv - diagB)));
                half edge = saturate(sprite.a - lowest);
                half pulse = 0.65 + 0.35 * cos(_Time.y * 6.283185 / max(_PulseSeconds, 0.2));
                fixed4 result = sprite * i.color;
                result.rgb = lerp(result.rgb, _OutlineColor.rgb, edge * pulse);
                #ifdef UNITY_UI_CLIP_RECT
                result.a *= UnityGet2DClipping(i.localPosition, _ClipRect);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
