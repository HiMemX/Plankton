#version 400 core
#include "common.glsl"

flat out int FlagsOut;
out vec2 UV1;
out vec2 UV2;
out vec2 UV3;
out vec4 Color;
out vec3 Normal;

out vec2 lightkitUV;
flat out int lightkitidx;
out vec4 lightKitLighting;
out float viewDepth;
out vec2 environmentUV;

uniform int Flags;
uniform int ShaderOpsFlags;
// GX material texture matrices are two rows of four floats.
// Upload row vectors with dot(row, vec4(s, t, 1, 1)) semantics as described in the report.
uniform bool useGxUvTransforms = false;
uniform vec4 gxUv0Rows[2];
uniform vec4 gxUv1Rows[2];


//layout (location = 5) in int aFlags; // 8: use Normals, 4: use Colors, 2: has Diffuse, 1: has Lightmap

bool GetBit(int num, int bit){
    return 1 == ((num >> bit) & 1);
}

void main()
{
    UV1 = aUV1;
    UV2 = aUV2;
    UV3 = aUV3;
    if (useGxUvTransforms && (ShaderOpsFlags & 0x2000) != 0) {
        vec4 st = vec4(aUV1, 1.0, 1.0);
        UV1 = vec2(dot(gxUv0Rows[0], st), dot(gxUv0Rows[1], st));
    }
    if (useGxUvTransforms && (ShaderOpsFlags & 0x4000) != 0) {
        vec4 st = vec4(aUV2, 1.0, 1.0);
        UV2 = vec2(dot(gxUv1Rows[0], st), dot(gxUv1Rows[1], st));
    }
    Color = vec4(0,0,0,1);
    lightkitUV = vec2(0.5);
    lightKitLighting = vec4(0.0, 0.0, 0.0, 1.0);
    Normal = normalize(transpose(inverse(mat3(aInstanceMat))) * aNormal);
    FlagsOut = Flags;

    bool useVertexColor = (0x40 & ShaderOpsFlags) != 0;
    bool useLightKit = (0x100 & ShaderOpsFlags) != 0;

    

    if (useVertexColor){
        Color = vec4(1);
        if (GetBit(Flags, 5)){ // Actually has vertex colors supplied
            Color = aColor;    
        }
    }

    lightkitidx = (useLightKit && lightkitIndex >= 0 && lightkitIndex < 12)
        ? lightkitIndex : -1;
    if (lightkitidx >= 0) {
        lightkit kit = lightkits[lightkitidx];
        lightkitUV = 0.4375 * vec2(dot(Normal, kit.light1), dot(Normal, kit.light2))
                   + vec2(0.53125);

        float align3 = max(0.0, dot(Normal, kit.light3));
        float align4 = max(0.0, dot(Normal, kit.light4));
        // LightKit passes use black for the GX channel 0 ambient register.
        vec3 ambient = useVertexColor ? Color.rgb : vec3(0.0);
        vec3 raster = ambient + 0.5 * (kit.color3 * align3 + kit.color4 * align4);
        lightKitLighting = vec4(clamp(raster, 0.0, 1.0), Color.a);
    }

    vec4 viewPosition = view * (aInstanceMat * vec4(aPosition, 1.0f));

    viewDepth = max(-viewPosition.z, 0.0);

    
    vec3 N =
        normalize(mat3(view) * Normal);

    environmentUV =
        vec2(
             N.x * 0.5 + 0.5,
             N.y * 0.5 + 0.5
        );

    gl_Position =  project * viewPosition;

}
