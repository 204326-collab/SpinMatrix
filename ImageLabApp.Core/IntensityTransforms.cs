namespace ImageLabApp.Core;

/// <summary>
/// Transformaciones de intensidad punto a punto (Unidad 2), vía tablas LUT.
/// </summary>
public static class IntensityTransforms
{
    public static GrayImage ApplyLut(GrayImage src, byte[] lut)
    {
        var dst = new GrayImage(src.Width, src.Height);
        for (int i = 0; i < src.Pixels.Length; i++)
            dst.Pixels[i] = lut[src.Pixels[i]];
        return dst;
    }

    /// <summary>Brillo: g = f + β.</summary>
    public static byte[] BrightnessLut(double beta)
    {
        var lut = new byte[256];
        for (int v = 0; v < 256; v++)
            lut[v] = (byte)Math.Clamp((int)Math.Round(v + beta), 0, 255);
        return lut;
    }

    /// <summary>Contraste: g = α(f − c) + c, con centro c (por defecto 128).</summary>
    public static byte[] ContrastLut(double alpha, double center = 128)
    {
        var lut = new byte[256];
        for (int v = 0; v < 256; v++)
            lut[v] = (byte)Math.Clamp((int)Math.Round(alpha * (v - center) + center), 0, 255);
        return lut;
    }

    /// <summary>Gamma: g = 255·(f/255)^γ.</summary>
    public static byte[] GammaLut(double gamma)
    {
        var lut = new byte[256];
        for (int v = 0; v < 256; v++)
            lut[v] = (byte)Math.Clamp((int)Math.Round(255.0 * Math.Pow(v / 255.0, gamma)), 0, 255);
        return lut;
    }

    /// <summary>Composición de LUTs en orden: resultado = lutN(...lut2(lut1(v))).</summary>
    public static byte[] ComposeLuts(params byte[][] luts)
    {
        var result = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            byte val = (byte)v;
            foreach (var lut in luts)
                val = lut[val];
            result[v] = val;
        }
        return result;
    }

    public static GrayImage Brightness(GrayImage src, double beta) => ApplyLut(src, BrightnessLut(beta));
    public static GrayImage Contrast(GrayImage src, double alpha, double center = 128) => ApplyLut(src, ContrastLut(alpha, center));
    public static GrayImage Gamma(GrayImage src, double gamma) => ApplyLut(src, GammaLut(gamma));

    /// <summary>Estiramiento min-max al rango [0,255] (equivalente a imadjust).</summary>
    public static GrayImage StretchMinMax(GrayImage src)
    {
        byte min = 255, max = 0;
        foreach (byte v in src.Pixels)
        {
            if (v < min) min = v;
            if (v > max) max = v;
        }
        if (max <= min) return src.Clone();
        var lut = new byte[256];
        for (int v = 0; v < 256; v++)
            lut[v] = (byte)Math.Clamp((int)Math.Round(255.0 * (v - min) / (max - min)), 0, 255);
        return ApplyLut(src, lut);
    }

    /// <summary>Ecualización de histograma usando la CDF (equivalente a histeq).</summary>
    public static GrayImage Equalize(GrayImage src)
    {
        var hist = Histogram.Compute(src);
        var lut = Histogram.EqualizationLut(hist, src.Pixels.Length);
        return ApplyLut(src, lut);
    }
}
