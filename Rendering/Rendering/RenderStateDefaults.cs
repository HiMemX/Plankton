// OpenTK 4 / OpenGL 4.x. Call with the intended OpenGL context current.
using OpenTK.Graphics.OpenGL4;

namespace Plankton.Rendering;

public static class RenderStateDefaults
{
    // Call before every draw. Pass true for a draw from the sorted
    // transparent list, false for a draw from the non-transparent list.
    public static void Apply(Shader shader, bool transparent)
    {
        GL.Enable(EnableCap.DepthTest);
        GL.DepthMask(!transparent);
        GL.DepthFunc(DepthFunction.Lequal);

        GL.Enable(EnableCap.Blend);
        GL.BlendEquation(BlendEquationMode.FuncAdd);
        GL.BlendFunc(
            transparent ? BlendingFactor.SrcAlpha : BlendingFactor.One,
            transparent ? BlendingFactor.OneMinusSrcAlpha : BlendingFactor.Zero);

        GL.Enable(EnableCap.CullFace);
        GL.CullFace(CullFaceMode.Back);

        GL.ColorMask(true, true, true, !transparent);
        GL.Enable(EnableCap.Dither);

        shader.SetInt("alphaTestEnabled", transparent ? 1 : 0);
        shader.SetInt("alphaCompare", 6);
        shader.SetFloat("alphaReference", 1f / 255f);
    }
}
