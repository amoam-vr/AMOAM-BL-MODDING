Shader "Custom/Distort Effect"
{
    Properties
    {   
        _MainTex ("Texture", 2D) = "white" {}
        _Speed ("Speed", range(0, 10)) = 0.5
        _Strength ("Strength", range(0, 1)) = .3
        [Enum(By Vertex, 0, By Normal, 1)]
        _Mode ("Randomize", int) = 0
        _X ("Distort X", range(-10, 10)) = 0
        _Y ("Distort Y", range(-10, 10)) = 0
        _Z ("Distort Z", range(-10, 10)) = 0
        [Toggle] _DirOnly ("Direction Only", int) = 0
        [Toggle] _Unsynced ("Unsynchronize Vertices", int) = 0
        [Toggle] _Smooth ("Smooth Distortion", int) = 0
        [Toggle] _Directional ("Directional Distortion", int) = 0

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
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 normal : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Speed;
            int _Active;
            float _Strength;
            float _X;
            float _Y;
            float _Z;
            int _Mode;
            int _DirOnly;
            int _Unsynced;
            int _Smooth;
            int _Directional;

            float rand (float3 xyz) {
                return frac(sin(dot(xyz, float3(10, 10, 10) * 10)));
            }

            v2f vert (meshdata v)
            {
                v2f o;
                o.normal = v.normal;
                float random;
                float sync = 1;
                int smooth = 1;
                if (_Mode == 0) {
                    random = rand(v.vertex.xyz);
                } else {
                    random = rand(v.normal.xyz);
                }
                if (_Unsynced) {
                    sync = random.x;
                } 
                if (_Smooth) {
                    smooth = 2;
                }

                float3 direction;
                float3 vec = float3(_X, _Y, _Z);

                if (dot(normalize(v.normal), vec) > 0) {
                    direction = vec;
                } else if (_DirOnly) {
                    direction = 0;
                } else {
                    direction = normalize(v.normal);
                }

                o.vertex = UnityObjectToClipPos(v.vertex + direction * abs((0.5 * _Smooth + sin(_Time.y * _Speed * sync) / smooth) * random * _Strength));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                return col;
            }
            ENDCG
        }
    }
}
