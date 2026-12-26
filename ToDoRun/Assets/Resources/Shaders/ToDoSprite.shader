// Спрайт мира: насыщенность цвета зависит от дофамина.
// _ToDoSat: 0 = серо-бурый выцветший мир, 1 = исходные цвета, >1 = кислотный перенасыщенный.
Shader "ToDoRun/Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _ToDoSat;
            float4 _ToDoLowTint;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                float l = dot(c.rgb, float3(0.299, 0.587, 0.114));
                float3 grey = l * _ToDoLowTint.rgb;
                float3 col = lerp(grey, c.rgb, saturate(_ToDoSat));
                col = l + (col - l) * max(1.0, _ToDoSat);
                return fixed4(saturate(col), c.a);
            }
            ENDCG
        }
    }
}
