using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace xNet.Helper
{
    /// <summary>
    /// 图像处理工具
    /// </summary>
    public static class ImageHelper
    {
        /// <summary>
        /// 捕获屏幕区域
        /// </summary>
        public static byte[] CaptureScreen(Rectangle area)
        {
            using var bitmap = new Bitmap(area.Width, area.Height);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.CopyFromScreen(area.Location, Point.Empty, area.Size);
            }
            return bitmap.ToBytes();
        }

        /// <summary>
        /// 图像转字节数组
        /// </summary>
        public static byte[] ToBytes(this Image image, ImageFormat format = null)
        {
            using var stream = new MemoryStream();
            image.Save(stream, format ?? ImageFormat.Png);
            return stream.ToArray();
        }
    }
}