Shader "UI/PlayerVisionOverlay"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _DistanceTex ("Distance Texture", 2D) = "white" {}
        _Center ("Light Center", Vector) = (0.5, 0.5, 0, 0)
        _Radius ("Light Radius", Float) = 0.2
        _Softness ("Edge Softness", Float) = 0.03
        _Opacity ("Darkness", Range(0,1)) = 0.90
        _Aspect ("Aspect", Float) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            sampler2D _DistanceTex;
            float4 _Center;
            float _Radius;
            float _Softness;
            float _Opacity;
            float _Aspect;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 delta = i.uv - _Center.xy;
                delta.x *= _Aspect;
                float distanceFromPlayer = length(delta);

                float angle = atan2(delta.y, delta.x); // [-PI, PI]
                float u = (angle + 3.14159265359) / 6.28318530718;

                float allowedFraction = tex2D(_DistanceTex, float2(u, 0.5)).r;
                float allowedRadius = allowedFraction * _Radius;

                float edge = smoothstep(allowedRadius - _Softness, allowedRadius + _Softness, distanceFromPlayer);
                fixed alpha = edge * _Opacity * i.color.a;
                return fixed4(0, 0, 0, alpha);
            }
            ENDCG
        }
    }
}