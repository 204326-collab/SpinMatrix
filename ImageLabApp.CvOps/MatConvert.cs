using System.Runtime.InteropServices;
using ImageLabApp.Core;
using OpenCvSharp;

namespace ImageLabApp.CvOps;

/// <summary>Conversión entre los tipos de imagen propios y Mat de OpenCV.</summary>
public static class MatConvert
{
    public static Mat ToMat(GrayImage img)
    {
        var m = new Mat(img.Height, img.Width, MatType.CV_8UC1);
        Marshal.Copy(img.Pixels, 0, m.Data, img.Pixels.Length);
        return m;
    }

    public static Mat ToMat(ColorImage img)
    {
        var m = new Mat(img.Height, img.Width, MatType.CV_8UC3);
        Marshal.Copy(img.Pixels, 0, m.Data, img.Pixels.Length);
        return m;
    }

    public static GrayImage ToGrayImage(Mat m)
    {
        if (m.Type() != MatType.CV_8UC1)
            throw new ArgumentException("Se esperaba un Mat CV_8UC1.");
        Mat src = m.IsContinuous() ? m : m.Clone();
        try
        {
            var img = new GrayImage(src.Width, src.Height);
            Marshal.Copy(src.Data, img.Pixels, 0, img.Pixels.Length);
            return img;
        }
        finally
        {
            if (!ReferenceEquals(src, m)) src.Dispose();
        }
    }

    public static ColorImage ToColorImage(Mat m)
    {
        if (m.Type() != MatType.CV_8UC3)
            throw new ArgumentException("Se esperaba un Mat CV_8UC3.");
        Mat src = m.IsContinuous() ? m : m.Clone();
        try
        {
            var img = new ColorImage(src.Width, src.Height);
            Marshal.Copy(src.Data, img.Pixels, 0, img.Pixels.Length);
            return img;
        }
        finally
        {
            if (!ReferenceEquals(src, m)) src.Dispose();
        }
    }
}
