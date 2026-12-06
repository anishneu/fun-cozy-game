// The people's sprites in a scene whose light tints the whole picture (the lobby's warm lamp, its blue
// night): drawn like a normal sprite, then multiplied by the global _CozyCharLight (rgb), which takes
// the tint's hue back off them so they keep the colors that were picked for them. While nothing has
// set it (w = 0) they draw exactly as a normal sprite.
Shader "CozyGame/CharacterSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _CozyCharLight;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv) * i.color;
                float3 k = _CozyCharLight.w > 0.5 ? _CozyCharLight.rgb : float3(1, 1, 1);
                c.rgb *= c.a * k;
                return c;
            }
            ENDCG
        }
    }
}
