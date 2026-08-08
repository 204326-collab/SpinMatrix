using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImageLabApp.Core;

namespace ImageLabApp.UI.Helpers;

public static class BitmapConvert
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static BitmapImage FromJpeg(byte[] data)
    {
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.CacheOption = BitmapCacheOption.OnLoad;
        bi.StreamSource = new MemoryStream(data);
        bi.EndInit();
        bi.Freeze();
        return bi;
    }

    public static ColorImage ToColorImage(BitmapSource src)
    {
        BitmapSource conv = src;
        if (src.Format != PixelFormats.Bgr24)
        {
            var fcb = new FormatConvertedBitmap(src, PixelFormats.Bgr24, null, 0);
            fcb.Freeze();
            conv = fcb;
        }
        var img = new ColorImage(conv.PixelWidth, conv.PixelHeight);
        conv.CopyPixels(img.Pixels, conv.PixelWidth * 3, 0);
        return img;
    }

    public static BitmapSource FromGray(GrayImage img)
    {
        var bs = BitmapSource.Create(img.Width, img.Height, 96, 96, PixelFormats.Gray8, null, img.Pixels, img.Width);
        bs.Freeze();
        return bs;
    }

    public static BitmapSource FromColor(ColorImage img)
    {
        var bs = BitmapSource.Create(img.Width, img.Height, 96, 96, PixelFormats.Bgr24, null, img.Pixels, img.Width * 3);
        bs.Freeze();
        return bs;
    }

    public static BitmapSource RenderHistogram(int[] hist, int height = 120)
    {
        const int width = 256;
        var px = new byte[width * height * 3];

        for (int i = 0; i < px.Length; i += 3)
        {
            px[i] = 0x1A; px[i + 1] = 0x1A; px[i + 2] = 0x1A;
        }
        int max = hist.Max();
        if (max == 0) max = 1;
        for (int x = 0; x < width; x++)
        {
            int barH = (int)Math.Round((double)hist[x] * (height - 2) / max);
            for (int y = height - barH; y < height; y++)
            {
                int i = (y * width + x) * 3;
                px[i] = 0x96; px[i + 1] = 0x96; px[i + 2] = 0x00;
            }
        }
        var bs = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr24, null, px, width * 3);
        bs.Freeze();
        return bs;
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

    public static void Save(BitmapSource image, string path)
    {
        BitmapEncoder encoder = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => new JpegBitmapEncoder { QualityLevel = 95 },
            _ => new PngBitmapEncoder()
        };
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var fs = File.Create(path);
        encoder.Save(fs);
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
