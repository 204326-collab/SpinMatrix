namespace ImageLabApp.Core;

public sealed record HistogramStats(
    double Mean,
    double StdDev,
    double P5,
    double P95,
    double SaturatedLowPct,
    double SaturatedHighPct);

public static class Histogram
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static int[] Compute(GrayImage img)
    {
        var hist = new int[256];
        foreach (byte v in img.Pixels)
            hist[v]++;
        return hist;
    }

    public static HistogramStats ComputeStats(int[] hist, int totalPixels)
    {
        double mean = 0;
        for (int v = 0; v < 256; v++)
            mean += (double)v * hist[v];
        mean /= totalPixels;

        double var = 0;
        for (int v = 0; v < 256; v++)
            var += hist[v] * Math.Pow(v - mean, 2);
        var /= totalPixels;

        double p5 = Percentile(hist, totalPixels, 0.05);
        double p95 = Percentile(hist, totalPixels, 0.95);
        double satLow = 100.0 * hist[0] / totalPixels;
        double satHigh = 100.0 * hist[255] / totalPixels;

        return new HistogramStats(mean, Math.Sqrt(var), p5, p95, satLow, satHigh);
    }

    private static double Percentile(int[] hist, int total, double p)
    {
        long target = (long)(p * total);
        long acc = 0;
        for (int v = 0; v < 256; v++)
        {
            acc += hist[v];
            if (acc >= target) return v;
        }
        return 255;
    }

    public static byte[] EqualizationLut(int[] hist, int totalPixels)
    {
        var lut = new byte[256];
        long acc = 0;

        long cdfMin = 0;
        foreach (int h in hist)
        {
            if (h > 0) { cdfMin = h; break; }
        }
        long denom = Math.Max(1, totalPixels - cdfMin);
        for (int v = 0; v < 256; v++)
        {
            acc += hist[v];
            lut[v] = (byte)Math.Clamp((long)Math.Round(255.0 * (acc - cdfMin) / denom), 0, 255);
        }
        return lut;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
