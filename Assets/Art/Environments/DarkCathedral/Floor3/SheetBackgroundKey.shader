Shader "DungeonCleaner/SheetBackgroundKey"
{
    Properties { [PerRendererData] _MainTex ("Sheet", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) _LumaCut ("Background luminance", Range(0,1)) = 0.11 _ChromaBoost ("Color separation", Range(0,2)) = 0.8 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color; float _LumaCut; float _ChromaBoost;
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=TRANSFORM_TEX(v.uv,_MainTex); o.color=v.color*_Color; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=tex2D(_MainTex,i.uv)*i.color;
                float hi=max(c.r,max(c.g,c.b)), lo=min(c.r,min(c.g,c.b));
                float chroma=hi-lo;
                float luma=dot(c.rgb,float3(0.2126,0.7152,0.0722));
                float subject=luma + chroma*_ChromaBoost;
                c.a *= smoothstep(_LumaCut,_LumaCut+0.12,subject);
                return c;
            }
            ENDCG
        }
    }
}