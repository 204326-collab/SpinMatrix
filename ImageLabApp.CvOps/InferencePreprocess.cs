using ImageLabApp.Core;
using OpenCvSharp;

namespace ImageLabApp.CvOps;

/// <summary>
/// Pipeline de preprocesamiento FIJA para inferencia (Fase 2).
/// Definida una sola vez y usada siempre igual (debe coincidir con la usada al
/// entrenar el modelo):
///   1. Conversión a escala de grises.
///   2. CLAHE (clip 2.0, tiles 8×8) para normalizar iluminación.
///   3. Resize a 640×640.
///   4. Reconversión a 3 canales (YOLO espera entrada BGR de 3 canales).
///   5. Codificación JPEG calidad 95.
/// La normalización a [0,1] la hace internamente ultralytics en el microservicio.
/// </summary>
public static class InferencePreprocess
{
    public const int TargetSize = 640;

    public static byte[] RunToJpeg(ColorImage frame)
    {
        using var bgr3 = RunToMat(frame);
        Cv2.ImEncode(".jpg", bgr3, out byte[] buf, new ImageEncodingParam(ImwriteFlags.JpegQuality, 95));
        return buf;
    }

    /// <summary>La misma pipeline, devuelta como imagen para previsualizar en la UI.</summary>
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
}
