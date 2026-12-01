using Raven;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

#pragma warning disable CA1416 // Validate platform compatibility
// Will only be a Windows program (for now)

namespace MoonPhaseApp
{
    public static class WindowIcon
    {
        public static void Set(uint window, string iconPath)
        {
            using var img = Image.FromFile(iconPath);
            using var icon = new Icon(iconPath, img.Width, img.Height);
            using var bitmap = icon.ToBitmap();

            var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);

            using var converted = bitmap.Clone(
                rect,
                PixelFormat.Format32bppArgb
            );

            var data = converted.LockBits(
                rect,
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb
            );

            try
            {
                int length = bitmap.Width * bitmap.Height * 4;
                byte[] bgra = new byte[length];
                byte[] rgba = new byte[length];

                Marshal.Copy(data.Scan0, bgra, 0, length);

                for (int i = 0; i < length; i += 4)
                {
                    rgba[i] = bgra[i + 2];
                    rgba[i + 1] = bgra[i + 1];
                    rgba[i + 2] = bgra[i];
                    rgba[i + 3] = bgra[i + 3];
                }

                R.Rwindow_set_icon(window, rgba, bitmap.Width, bitmap.Height);
            }
            finally
            {
                converted.UnlockBits(data);
            }
        }
    }
}
