using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using OpenTK.GLControl;
using OpenTK.Graphics.OpenGL4;
using BitmapFormat = System.Drawing.Imaging.PixelFormat;
using PixelFormat = OpenTK.Graphics.OpenGL4.PixelFormat;

namespace Plankton.Rendering
{
    public static class GLControlExtensions
    {
        public static bool SavePNG(
            this GLControl control,
            string filePath = null,
            bool frontBuffer = false)
        {
            control.MakeCurrent();

            int width = control.ClientSize.Width;
            int height = control.ClientSize.Height;

            if (width <= 0 || height <= 0)
                return false;

            using var bitmap = new Bitmap(
                width,
                height,
                BitmapFormat.Format32bppArgb);

            // Preserve OpenGL state.
            GL.GetInteger(
                GetPName.ReadFramebufferBinding,
                out int previousFBO);

            GL.GetInteger(
                GetPName.PixelPackBufferBinding,
                out int previousPBO);

            GL.GetInteger(
                GetPName.PackAlignment,
                out int previousAlignment);

            GL.GetInteger(
                GetPName.PackRowLength,
                out int previousRowLength);

            GL.GetInteger(
                GetPName.PackSkipPixels,
                out int previousSkipPixels);

            GL.GetInteger(
                GetPName.PackSkipRows,
                out int previousSkipRows);

            // Bind the control's default framebuffer.
            GL.BindFramebuffer(
                FramebufferTarget.ReadFramebuffer, 0);

            GL.GetInteger(
                GetPName.ReadBuffer,
                out int previousReadBuffer);

            try
            {
                GL.ReadBuffer(frontBuffer
                    ? ReadBufferMode.Front
                    : ReadBufferMode.Back);

                GL.BindBuffer(BufferTarget.PixelPackBuffer, 0);

                GL.PixelStore(PixelStoreParameter.PackAlignment, 4);
                GL.PixelStore(PixelStoreParameter.PackRowLength, 0);
                GL.PixelStore(PixelStoreParameter.PackSkipPixels, 0);
                GL.PixelStore(PixelStoreParameter.PackSkipRows, 0);

                BitmapData data = bitmap.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.WriteOnly,
                    BitmapFormat.Format32bppArgb);

                try
                {
                    GL.ReadPixels(
                        0, 0,
                        width, height,
                        PixelFormat.Bgra,
                        PixelType.UnsignedByte,
                        data.Scan0);
                }
                finally
                {
                    bitmap.UnlockBits(data);
                }
            }
            finally
            {
                // Restore OpenGL state.
                GL.ReadBuffer((ReadBufferMode)previousReadBuffer);

                GL.BindFramebuffer(
                    FramebufferTarget.ReadFramebuffer,
                    previousFBO);

                GL.BindBuffer(
                    BufferTarget.PixelPackBuffer,
                    previousPBO);

                GL.PixelStore(
                    PixelStoreParameter.PackAlignment,
                    previousAlignment);

                GL.PixelStore(
                    PixelStoreParameter.PackRowLength,
                    previousRowLength);

                GL.PixelStore(
                    PixelStoreParameter.PackSkipPixels,
                    previousSkipPixels);

                GL.PixelStore(
                    PixelStoreParameter.PackSkipRows,
                    previousSkipRows);
            }

            // Flip the image vertically.
            bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);

            // Open a save dialog if no path was provided.
            if (string.IsNullOrWhiteSpace(filePath))
            {
                using var dialog = new SaveFileDialog
                {
                    Title = "Save Screenshot",
                    Filter = "PNG Image (*.png)|*.png",
                    DefaultExt = "png",
                    AddExtension = true,
                    OverwritePrompt = true,
                    FileName = "Screenshot.png"
                };

                if (dialog.ShowDialog(control) != DialogResult.OK)
                    return false;

                filePath = dialog.FileName;
            }

            bitmap.Save(filePath, ImageFormat.Png);

            return true;
        }
    }
}