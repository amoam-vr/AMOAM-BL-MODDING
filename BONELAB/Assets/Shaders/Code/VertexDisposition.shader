Shader "Custom/Vertex Disposition"
{
    Properties
    {   
        _MainTex ("Texture", 2D) = "white" {}
        _OffsetX ("Vertex X Offset", range(-10.0, 10.0)) = 0
        _OffsetY ("Vertex Y Offset", range(-10.0, 10.0)) = 0
        _OffsetZ ("Vertex Z Offset", range(-10.0, 10.0)) = 0
        _SizeX ("SizeX", range(-10.0, 10.0)) = 1
        _SizeY ("SizeY", range(-10.0, 10.0)) = 1
        _SizeZ ("SizeZ", range(-10.0, 10.0)) = 1
    }
    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct meshdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _OffsetX;
            float _OffsetY;
            float _OffsetZ;
            float _SizeX;
            float _SizeY;
            float _SizeZ;

            v2f vert (meshdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos((v.vertex * float4(_SizeX, _SizeY, _SizeZ, 0)) + (float4(_OffsetX, _OffsetY, _OffsetZ, 0)));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // sample the texture
                fixed4 col = tex2D(_MainTex, i.uv);
                return col;
            }
            ENDCG
        }
    }
}
