namespace ImageLabApp.Core;

/// <summary>
/// Imagen en escala de grises, 8 bits por píxel, almacenada fila por fila (row-major).
/// </summary>
public sealed class GrayImage
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }

    public GrayImage(int width, int height, byte[]? pixels = null)
    {
        if (width <= 0 || height <= 0) throw new ArgumentException("Dimensiones inválidas.");
        Width = width;
        Height = height;
        Pixels = pixels ?? new byte[width * height];
        if (Pixels.Length != width * height)
            throw new ArgumentException("El buffer no coincide con las dimensiones.");
    }

    public byte this[int x, int y]
    {
        get => Pixels[y * Width + x];
        set => Pixels[y * Width + x] = value;
    }

    public GrayImage Clone() => new(Width, Height, (byte[])Pixels.Clone());
}

/// <summary>
/// Imagen a color de 3 canales en orden B,G,R (compatible con Bgr24 de WPF y con OpenCV).
/// </summary>
public sealed class ColorImage
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; } // longitud = Width * Height * 3

    public ColorImage(int width, int height, byte[]? pixels = null)
    {
        if (width <= 0 || height <= 0) throw new ArgumentException("Dimensiones inválidas.");
        Width = width;
        Height = height;
        Pixels = pixels ?? new byte[width * height * 3];
        if (Pixels.Length != width * height * 3)
            throw new ArgumentException("El buffer no coincide con las dimensiones.");
    }

    public (byte B, byte G, byte R) GetPixel(int x, int y)
    {
        int i = (y * Width + x) * 3;
        return (Pixels[i], Pixels[i + 1], Pixels[i + 2]);
    }

    public ColorImage Clone() => new(Width, Height, (byte[])Pixels.Clone());
}
