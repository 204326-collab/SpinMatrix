using ImageLabApp.Core;
using OpenCvSharp;

namespace ImageLabApp.CvOps;

public enum FreqFilterFamily { Ideal, Gaussiano, Butterworth }

public sealed record FourierResult(GrayImage Spectrum, GrayImage Mask, GrayImage Filtered);

public static class Fourier
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static FourierResult Apply(GrayImage gray, FreqFilterFamily family, bool highPass, double d0, int order)
    {
        using var src = MatConvert.ToMat(gray);
        using var f32 = new Mat();
        src.ConvertTo(f32, MatType.CV_32F);

        using var zeros = new Mat(f32.Size(), MatType.CV_32F, Scalar.All(0));
        using var complex = new Mat();
        Cv2.Merge(new[] { f32, zeros }, complex);
        Cv2.Dft(complex, complex, DftFlags.ComplexOutput);

        var spectrum = SpectrumImage(complex);

        int rows = f32.Rows, cols = f32.Cols;
        using var mask = BuildMask(rows, cols, family, highPass, d0, order);

        Mat[] planes = Cv2.Split(complex);
        try
        {
            Cv2.Multiply(planes[0], mask, planes[0]);
            Cv2.Multiply(planes[1], mask, planes[1]);
            using var filteredComplex = new Mat();
            Cv2.Merge(planes, filteredComplex);
            Cv2.Idft(filteredComplex, filteredComplex, DftFlags.Scale);

            Mat[] outPlanes = Cv2.Split(filteredComplex);
            try
            {
                using var out8 = new Mat();
                outPlanes[0].ConvertTo(out8, MatType.CV_8UC1);
                var filtered = MatConvert.ToGrayImage(out8);
                var maskImg = MaskImage(mask);
                return new FourierResult(spectrum, maskImg, filtered);
            }
            finally { foreach (var p in outPlanes) p.Dispose(); }
        }
        finally { foreach (var p in planes) p.Dispose(); }
    }

    public static GrayImage SpectrumOnly(GrayImage gray)
    {
        using var src = MatConvert.ToMat(gray);
        using var f32 = new Mat();
        src.ConvertTo(f32, MatType.CV_32F);
        using var zeros = new Mat(f32.Size(), MatType.CV_32F, Scalar.All(0));
        using var complex = new Mat();
        Cv2.Merge(new[] { f32, zeros }, complex);
        Cv2.Dft(complex, complex, DftFlags.ComplexOutput);
        return SpectrumImage(complex);
    }

    private static GrayImage SpectrumImage(Mat complex)
    {
        Mat[] planes = Cv2.Split(complex);
        try
        {
            using var mag = new Mat();
            Cv2.Magnitude(planes[0], planes[1], mag);
            Cv2.Add(mag, new Scalar(1), mag);
            Cv2.Log(mag, mag);

            using var cropped = new Mat(mag, new Rect(0, 0, mag.Cols & -2, mag.Rows & -2));
            using var shifted = cropped.Clone();
            FftShift(shifted);

            using var norm = new Mat();
            Cv2.Normalize(shifted, norm, 0, 255, NormTypes.MinMax);
            using var out8 = new Mat();
            norm.ConvertTo(out8, MatType.CV_8UC1);
            return MatConvert.ToGrayImage(out8);
        }
        finally { foreach (var p in planes) p.Dispose(); }
    }

    private static void FftShift(Mat m)
    {
        int cx = m.Cols / 2, cy = m.Rows / 2;
        using var q0 = new Mat(m, new Rect(0, 0, cx, cy));
        using var q1 = new Mat(m, new Rect(cx, 0, cx, cy));
        using var q2 = new Mat(m, new Rect(0, cy, cx, cy));
        using var q3 = new Mat(m, new Rect(cx, cy, cx, cy));
        using var tmp = new Mat();
        q0.CopyTo(tmp); q3.CopyTo(q0); tmp.CopyTo(q3);
        q1.CopyTo(tmp); q2.CopyTo(q1); tmp.CopyTo(q2);
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private static Mat BuildMask(int rows, int cols, FreqFilterFamily family, bool highPass, double d0, int order)
    {
        var mask = new Mat(rows, cols, MatType.CV_32F);
        for (int u = 0; u < rows; u++)
        {

            double du = u <= rows / 2 ? u : u - rows;
            for (int v = 0; v < cols; v++)
            {
                double dv = v <= cols / 2 ? v : v - cols;
                double d = Math.Sqrt(du * du + dv * dv);
                double lp = family switch
                {
                    FreqFilterFamily.Ideal => d <= d0 ? 1.0 : 0.0,
                    FreqFilterFamily.Gaussiano => Math.Exp(-(d * d) / (2 * d0 * d0)),
                    FreqFilterFamily.Butterworth => 1.0 / (1.0 + Math.Pow(d / Math.Max(d0, 1e-6), 2.0 * order)),
                    _ => 1.0
                };
                mask.Set(u, v, (float)(highPass ? 1.0 - lp : lp));
            }
        }
        return mask;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    private static GrayImage MaskImage(Mat mask)
    {

        using var scaled = new Mat();
        mask.ConvertTo(scaled, MatType.CV_8UC1, 255.0);
        using var cropped = new Mat(scaled, new Rect(0, 0, scaled.Cols & -2, scaled.Rows & -2));
        using var shifted = cropped.Clone();
        FftShiftByte(shifted);
        return MatConvert.ToGrayImage(shifted);
    }

    private static void FftShiftByte(Mat m)
    {
        int cx = m.Cols / 2, cy = m.Rows / 2;
        using var q0 = new Mat(m, new Rect(0, 0, cx, cy));
        using var q1 = new Mat(m, new Rect(cx, 0, cx, cy));
        using var q2 = new Mat(m, new Rect(0, cy, cx, cy));
        using var q3 = new Mat(m, new Rect(cx, cy, cx, cy));
        using var tmp = new Mat();
        q0.CopyTo(tmp); q3.CopyTo(q0); tmp.CopyTo(q3);
        q1.CopyTo(tmp); q2.CopyTo(q1); tmp.CopyTo(q2);
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
