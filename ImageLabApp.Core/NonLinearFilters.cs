namespace ImageLabApp.Core;

public static class NonLinearFilters
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static GrayImage Median(GrayImage src, int window) => ApplyWindow(src, window, values =>
    {
        Array.Sort(values);
        return values[values.Length / 2];
    });

    public static GrayImage Max(GrayImage src, int window) => ApplyWindow(src, window, values => values.Max());

    public static GrayImage Min(GrayImage src, int window) => ApplyWindow(src, window, values => values.Min());

    public static GrayImage Range(GrayImage src, int window) => ApplyWindow(src, window, values => (byte)(values.Max() - values.Min()));

    private static GrayImage ApplyWindow(GrayImage src, int window, Func<byte[], byte> reducer)
    {
        if (window % 2 == 0) window++;
        int r = window / 2;
        int w = src.Width, h = src.Height;
        var dst = new GrayImage(w, h);

        Parallel.For(0, h, y =>
        {
            var values = new byte[window * window];
            for (int x = 0; x < w; x++)
            {
                int i = 0;
                for (int dy = -r; dy <= r; dy++)
                {
                    int sy = Math.Clamp(y + dy, 0, h - 1);
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int sx = Math.Clamp(x + dx, 0, w - 1);
                        values[i++] = src[sx, sy];
                    }
                }
                dst[x, y] = reducer((byte[])values.Clone());
            }
        });
        return dst;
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

    public static GrayImage Bilateral(GrayImage src, int window, double sigmaSpatial, double sigmaRange)
    {
        if (window % 2 == 0) window++;
        int r = window / 2;
        int w = src.Width, h = src.Height;
        var dst = new GrayImage(w, h);

        var spatial = new double[window, window];
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
                spatial[dy + r, dx + r] = Math.Exp(-(dx * dx + dy * dy) / (2 * sigmaSpatial * sigmaSpatial));

        var range = new double[256];
        for (int d = 0; d < 256; d++)
            range[d] = Math.Exp(-(double)(d * d) / (2 * sigmaRange * sigmaRange));

        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                byte center = src[x, y];
                double sum = 0, wsum = 0;
                for (int dy = -r; dy <= r; dy++)
                {
                    int sy = Math.Clamp(y + dy, 0, h - 1);
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int sx = Math.Clamp(x + dx, 0, w - 1);
                        byte v = src[sx, sy];
                        double weight = spatial[dy + r, dx + r] * range[Math.Abs(v - center)];
                        sum += weight * v;
                        wsum += weight;
                    }
                }
                dst[x, y] = (byte)Math.Clamp((int)Math.Round(sum / wsum), 0, 255);
            }
        });
        return dst;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
