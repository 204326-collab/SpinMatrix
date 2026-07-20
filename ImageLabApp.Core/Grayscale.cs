namespace ImageLabApp.Core;

/// <summary>
/// Conversión manual a escala de grises (Unidad 1): Gris = 0.299R + 0.587G + 0.114B.
/// Implementada desde cero, sin funciones de librería.
/// </summary>
public static class Grayscale
{
    public static GrayImage ToGray(ColorImage src)
    {
        var dst = new GrayImage(src.Width, src.Height);
        byte[] p = src.Pixels;
        byte[] g = dst.Pixels;
        for (int i = 0, j = 0; j < g.Length; i += 3, j++)
        {
            byte b = p[i];
            byte gr = p[i + 1];
            byte r = p[i + 2];
            g[j] = (byte)Math.Clamp((int)Math.Round(0.299 * r + 0.587 * gr + 0.114 * b), 0, 255);
        }
        return dst;
    }
}
