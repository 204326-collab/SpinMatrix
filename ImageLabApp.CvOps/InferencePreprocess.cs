using ImageLabApp.Core;
using OpenCvSharp;

namespace ImageLabApp.CvOps;

public static class InferencePreprocess
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    public const int TargetSize = 640;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static byte[] RunToJpeg(ColorImage frame)
    {
        using var bgr3 = RunToMat(frame);
        Cv2.ImEncode(".jpg", bgr3, out byte[] buf, new ImageEncodingParam(ImwriteFlags.JpegQuality, 95));
        return buf;
    }

    public static ColorImage Preview(ColorImage frame)
    {
        using var bgr3 = RunToMat(frame);
        return MatConvert.ToColorImage(bgr3);
    }

    private static Mat RunToMat(ColorImage frame)
    {
        using var bgr = MatConvert.ToMat(frame);
        using var gray = new Mat();
        Cv2.CvtColor(bgr, gray, ColorConversionCodes.BGR2GRAY);
        using var clahe = Cv2.CreateCLAHE(2.0, new Size(8, 8));
        using var eq = new Mat();
        clahe.Apply(gray, eq);
        using var resized = new Mat();
        Cv2.Resize(eq, resized, new Size(TargetSize, TargetSize));
        var bgr3 = new Mat();
        Cv2.CvtColor(resized, bgr3, ColorConversionCodes.GRAY2BGR);
        return bgr3;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
