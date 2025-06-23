/* ***********************************************
 * Author		:  kovin
 * Email		:  kovin@gmail.com
 * Weibo        :  @大胖子蜀黍
 * Site         :  http://www.fangsi.net
 * ***********************************************/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

namespace Md5Crack
{
    /// <summary>
    ///     图像比较.用于找出两副图片之间的差异位置
    /// </summary>
    public class ImageComparer
    {
        /// <summary>
        ///     按5*5大小进行分块比较两个图像.
        /// </summary>
        /// <param name="bmp1"></param>
        /// <param name="bmp2"></param>
        /// <returns></returns>
        public static List<Rectangle> Compare(Bitmap bmp1, Bitmap bmp2)
        {
            //var bmp11 = ImageClass.ToGray(bmp1);
            //var bmp12 = ImageClass.ToGray(bmp2);
            return Compare(bmp1, bmp2, new Size(5, 5));
        }

        /// <summary>
        ///     比较两个图像
        /// </summary>
        /// <param name="bmp1"></param>
        /// <param name="bmp2"></param>
        /// <param name="block"></param>
        /// <returns></returns>
        public static List<Rectangle> Compare(Bitmap bmp1, Bitmap bmp2, Size block)
        {
            var rects = new List<Rectangle>();
            var pf = PixelFormat.Format24bppRgb; //5+1+a+s+p+x

            var bd1 = bmp1.LockBits(new Rectangle(0, 0, bmp1.Width, bmp1.Height), ImageLockMode.ReadOnly, pf);
            var bd2 = bmp2.LockBits(new Rectangle(0, 0, bmp2.Width, bmp2.Height), ImageLockMode.ReadOnly, pf);

            try
            {
                unsafe
                {
                    int w = 0, h = 0;

                    while (h < bd1.Height && h < bd2.Height)
                    {
                        var p1 = (byte*) bd1.Scan0 + h * bd1.Stride;
                        var p2 = (byte*) bd2.Scan0 + h * bd2.Stride;

                        w = 0;
                        while (w < bd1.Width && w < bd2.Width)
                        {
                            //按块大小进行扫描
                            for (var i = 0; i < block.Width; i++)
                            {
                                var wi = w + i;
                                if (wi >= bd1.Width || wi >= bd2.Width) break;

                                for (var j = 0; j < block.Height; j++)
                                {
                                    var hj = h + j;
                                    if (hj >= bd1.Height || hj >= bd2.Height) break;

                                    var pc1 = (ICColor*) (p1 + wi * 3 + bd1.Stride * j);
                                    var pc2 = (ICColor*) (p2 + wi * 3 + bd2.Stride * j);

                                    if (pc1->R == pc2->R && pc1->G == pc2->G && pc1->B == pc2->B) continue;
                                    //当前块有某个象素点颜色值不相同.也就是有差异.

                                    var bw = Math.Min(block.Width, bd1.Width - w);
                                    var bh = Math.Min(block.Height, bd1.Height - h);
                                    rects.Add(new Rectangle(w, h, bw, bh));

                                    goto E;
                                }
                            }
                            E:
                            w += block.Width;
                        }

                        h += block.Height;
                    }
                }
            }
            finally
            {
                bmp1.UnlockBits(bd1);
                bmp2.UnlockBits(bd2);
            }

            return rects;
        }

        /// <summary>
        ///     图像颜色
        /// </summary>
        [StructLayout(LayoutKind.Explicit)]
        private struct ICColor
        {
            [FieldOffset(0)] public readonly byte B;
            [FieldOffset(1)] public readonly byte G;
            [FieldOffset(2)] public readonly byte R;
        }


        private static List<Rectangle> XiangLian(List<Rectangle> starts, ref List<Rectangle> rects)
        {
            starts = starts.Intersect(starts).ToList();
            var retLst = new List<Rectangle>();
            foreach (var pos in starts)
            {
                var pos1 = rects.Where(rectangle => System.Math.Abs(rectangle.X - pos.X) <= 5 && System.Math.Abs(rectangle.Y - pos.Y) <= 5).ToList();
                retLst.AddRange(pos1);
                rects = rects.Except(pos1).ToList();
            }
            return retLst.Intersect(retLst).ToList(); ;
        }

        private static List<Rectangle> KuaiJi(ref List<Rectangle> rects)
        {
            if (rects.Count == 0) { return new List<Rectangle>(); }
            var fast = rects[0];//第一个点  
            var retLst = new List<Rectangle> { fast };
            while (true)
            {
                var pos1 = XiangLian(retLst, ref rects).ToList();
                if (pos1.Count > 0)
                {
                    retLst.AddRange(pos1);
                }
                else
                {
                    break;
                }
            }
            rects = rects.Except(retLst).ToList();
            return retLst;
        }

        private static Rectangle GetAvg(List<Rectangle> rects)
        {
            var avgxs = rects.Select(s => s.X).ToList();
            var avgX = avgxs.Sum() / avgxs.Count;
            var avgys = rects.Select(s => s.Y).ToList();
            var avgY = avgys.Sum() / avgys.Count;
            return new Rectangle(avgX, avgY, 5, 5);
        }

        //找出不同的两个图形的中心点
        public static  List<Rectangle>  ImageCrack(Image rimg)
        {
            var soce = new List<Bitmap>
            {
                new Bitmap(Image.FromFile("1.jpg")),
                new Bitmap(Image.FromFile("2.jpg")),
                new Bitmap(Image.FromFile("3.jpg"))
            };
             
            var img2 = new Bitmap(rimg);
            List<Rectangle> rectsList = new List<Rectangle>();
            var watch = new Stopwatch();
            watch.Start(); //开始计算时间
            foreach (var img in soce)
            {
                rectsList = ImageComparer.Compare(img, img2); //找出差异
                if (rectsList.Count <= 600) break;
            }
            watch.Stop(); //停止时间

            if (rectsList.Count >= 2600)
            {
                return null;
            }
            var retLst =new List<Rectangle>();
            if (rectsList.Count > 0)
            {
                var po1 = KuaiJi(ref rectsList);
                if (po1.Count != 0)
                {
                   
                    retLst.Add(GetAvg(po1) );
                }
            };
            if (rectsList.Count > 0)
            {
                var pos2 = KuaiJi(ref rectsList);
                retLst.Add(GetAvg(pos2));
            }; 
            return retLst;
        }
    }
}