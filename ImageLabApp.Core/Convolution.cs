namespace ImageLabApp.Core;

public static class Convolution
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static GrayImage Correlate(GrayImage src, double[,] kernel, double offset = 0)
        => Apply(src, kernel, flip: false, offset);

    public static GrayImage Convolve(GrayImage src, double[,] kernel, double offset = 0)
        => Apply(src, kernel, flip: true, offset);

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private static GrayImage Apply(GrayImage src, double[,] k, bool flip, double offset)
    {
        int kh = k.GetLength(0), kw = k.GetLength(1);
        int ay = kh / 2, ax = kw / 2;
        int w = src.Width, h = src.Height;
        var dst = new GrayImage(w, h);

        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                double acc = 0;
                for (int ky = 0; ky < kh; ky++)
                {
                    int sy = Math.Clamp(y + ky - ay, 0, h - 1);
                    for (int kx = 0; kx < kw; kx++)
                    {
                        int sx = Math.Clamp(x + kx - ax, 0, w - 1);
                        double kv = flip ? k[kh - 1 - ky, kw - 1 - kx] : k[ky, kx];
                        acc += kv * src[sx, sy];
                    }
                }
                dst[x, y] = (byte)Math.Clamp((int)Math.Round(acc + offset), 0, 255);
            }
        });
        return dst;
    }

    private static double[] RawCorrelate(GrayImage src, double[,] k)
    {
        int kh = k.GetLength(0), kw = k.GetLength(1);
        int ay = kh / 2, ax = kw / 2;
        int w = src.Width, h = src.Height;
        var raw = new double[w * h];

        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                double acc = 0;
                for (int ky = 0; ky < kh; ky++)
                {
                    int sy = Math.Clamp(y + ky - ay, 0, h - 1);
                    for (int kx = 0; kx < kw; kx++)
                    {
                        int sx = Math.Clamp(x + kx - ax, 0, w - 1);
                        acc += k[ky, kx] * src[sx, sy];
                    }
                }
                raw[y * w + x] = acc;
            }
        });
        return raw;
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

    public static GrayImage GradientMagnitude(GrayImage src, double[,] gx, double[,] gy)
    {
        var rx = RawCorrelate(src, gx);
        var ry = RawCorrelate(src, gy);
        var dst = new GrayImage(src.Width, src.Height);
        for (int i = 0; i < rx.Length; i++)
            dst.Pixels[i] = (byte)Math.Clamp((int)Math.Round(Math.Sqrt(rx[i] * rx[i] + ry[i] * ry[i])), 0, 255);
        return dst;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
