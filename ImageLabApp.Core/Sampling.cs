namespace ImageLabApp.Core;

public static class Sampling
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static GrayImage Downsample(GrayImage src, int n)
    {
        if (n <= 1) return src.Clone();
        var dst = new GrayImage(src.Width, src.Height);
        for (int y = 0; y < src.Height; y++)
        {
            int sy = y / n * n;
            for (int x = 0; x < src.Width; x++)
                dst[x, y] = src[x / n * n, sy];
        }
        return dst;
    }

    public static GrayImage Quantize(GrayImage src, int bits)
    {
        bits = Math.Clamp(bits, 1, 8);
        if (bits == 8) return src.Clone();
        int levels = 1 << bits;
        double step = 256.0 / levels;
        var lut = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            int q = Math.Min((int)(v / step), levels - 1);
            lut[v] = (byte)Math.Round(q * 255.0 / (levels - 1));
        }
        var dst = new GrayImage(src.Width, src.Height);
        for (int i = 0; i < src.Pixels.Length; i++)
            dst.Pixels[i] = lut[src.Pixels[i]];
        return dst;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
