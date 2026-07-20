using ImageLabApp.Core;
using OpenCvSharp;

namespace ImageLabApp.CvOps;

public enum ThresholdMethod { Otsu, Adaptativo }
public enum MorphOperation { Ninguna, Erosion, Dilatacion, Apertura, Cierre }
public enum StructShape { Rectangulo, Elipse, Cruz }

/// <summary>Mediciones de un objeto detectado (Unidad 4).</summary>
public sealed record ObjectMeasurement(
    int Label,
    int Area,
    double CentroidX,
    double CentroidY,
    double Perimeter,
    double Circularity,
    int BBoxX, int BBoxY, int BBoxW, int BBoxH);

public sealed record SegmentationMeasureResult(ColorImage Overlay, List<ObjectMeasurement> Objects);

/// <summary>
/// Umbralización, morfología, etiquetado y medición (Unidad 4) con OpenCvSharp.
/// </summary>
public static class Segmentation
{
    /// <summary>Umbralización Otsu o adaptativa. Devuelve el binario y el umbral de Otsu usado (o -1 si adaptativo).</summary>
    public static (GrayImage Binary, double OtsuThreshold) Threshold(
        GrayImage gray, ThresholdMethod method, int adaptiveBlockSize = 21, double adaptiveC = 5, bool invert = false)
    {
        using var src = MatConvert.ToMat(gray);
        using var dst = new Mat();
        double otsu = -1;
        if (method == ThresholdMethod.Otsu)
        {
            var type = invert ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
            otsu = Cv2.Threshold(src, dst, 0, 255, type | ThresholdTypes.Otsu);
        }
        else
        {
            if (adaptiveBlockSize % 2 == 0) adaptiveBlockSize++;
            adaptiveBlockSize = Math.Max(3, adaptiveBlockSize);
            var type = invert ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
            Cv2.AdaptiveThreshold(src, dst, 255, AdaptiveThresholdTypes.GaussianC, type, adaptiveBlockSize, adaptiveC);
        }
        return (MatConvert.ToGrayImage(dst), otsu);
    }

    public static GrayImage Morphology(GrayImage binary, MorphOperation op, StructShape shape, int size)
    {
        if (op == MorphOperation.Ninguna) return binary.Clone();
        if (size % 2 == 0) size++;
        size = Math.Max(3, size);
        var cvShape = shape switch
        {
            StructShape.Elipse => MorphShapes.Ellipse,
            StructShape.Cruz => MorphShapes.Cross,
            _ => MorphShapes.Rect
        };
        using var kernel = Cv2.GetStructuringElement(cvShape, new Size(size, size));
        using var src = MatConvert.ToMat(binary);
        using var dst = new Mat();
        var cvOp = op switch
        {
            MorphOperation.Erosion => MorphTypes.Erode,
            MorphOperation.Dilatacion => MorphTypes.Dilate,
            MorphOperation.Apertura => MorphTypes.Open,
            _ => MorphTypes.Close
        };
        Cv2.MorphologyEx(src, dst, cvOp, kernel);
        return MatConvert.ToGrayImage(dst);
    }

    /// <summary>Relleno de huecos (equivalente a imfill): flood fill del fondo desde (0,0), invertir y unir.</summary>
    public static GrayImage FillHoles(GrayImage binary)
    {
        using var src = MatConvert.ToMat(binary);
        using var flood = src.Clone();
        using var mask = new Mat(src.Rows + 2, src.Cols + 2, MatType.CV_8UC1, Scalar.All(0));
        Cv2.FloodFill(flood, mask, new Point(0, 0), Scalar.All(255));
        Cv2.BitwiseNot(flood, flood);
        using var dst = new Mat();
        Cv2.BitwiseOr(src, flood, dst);
        return MatConvert.ToGrayImage(dst);
    }

    /// <summary>Eliminación de componentes con área menor a minArea (equivalente a bwareaopen).</summary>
    public static GrayImage RemoveSmall(GrayImage binary, int minArea, int connectivity = 8)
    {
        if (minArea <= 0) return binary.Clone();
        using var src = MatConvert.ToMat(binary);
        using var labels = new Mat();
        using var stats = new Mat();
        using var centroids = new Mat();
        var conn = connectivity == 4 ? PixelConnectivity.Connectivity4 : PixelConnectivity.Connectivity8;
        int count = Cv2.ConnectedComponentsWithStats(src, labels, stats, centroids, conn);
        var keep = new bool[count];
        for (int i = 1; i < count; i++)
            keep[i] = stats.At<int>(i, (int)ConnectedComponentsTypes.Area) >= minArea;

        var dst = new GrayImage(binary.Width, binary.Height);
        for (int y = 0; y < binary.Height; y++)
        {
            for (int x = 0; x < binary.Width; x++)
            {
                int lbl = labels.At<int>(y, x);
                dst[x, y] = (byte)(lbl > 0 && keep[lbl] ? 255 : 0);
            }
        }
        return dst;
    }

    /// <summary>
    /// Etiquetado de componentes conectados + mediciones por objeto:
    /// área/centroide/bbox con ConnectedComponentsWithStats, perímetro con contornos
    /// (ArcLength) y circularidad C = 4πA/P².
    /// </summary>
    public static SegmentationMeasureResult Measure(GrayImage binary, int connectivity)
    {
        using var src = MatConvert.ToMat(binary);
        using var labels = new Mat();
        using var stats = new Mat();
        using var centroids = new Mat();
        var conn = connectivity == 4 ? PixelConnectivity.Connectivity4 : PixelConnectivity.Connectivity8;
        int count = Cv2.ConnectedComponentsWithStats(src, labels, stats, centroids, conn);

        // Perímetro por objeto: contornos externos, asociados a su etiqueta.
        var perimeters = new double[count];
        Cv2.FindContours(src, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxNone);
        foreach (var contour in contours)
        {
            if (contour.Length == 0) continue;
            var p0 = contour[0];
            int lbl = labels.At<int>(p0.Y, p0.X);
            if (lbl > 0 && lbl < count)
                perimeters[lbl] += Cv2.ArcLength(contour, closed: true);
        }

        var objects = new List<ObjectMeasurement>();
        for (int i = 1; i < count; i++)
        {
            int area = stats.At<int>(i, (int)ConnectedComponentsTypes.Area);
            int bx = stats.At<int>(i, (int)ConnectedComponentsTypes.Left);
            int by = stats.At<int>(i, (int)ConnectedComponentsTypes.Top);
            int bw = stats.At<int>(i, (int)ConnectedComponentsTypes.Width);
            int bh = stats.At<int>(i, (int)ConnectedComponentsTypes.Height);
            double cx = centroids.At<double>(i, 0);
            double cy = centroids.At<double>(i, 1);
            double per = perimeters[i];
            double circ = per > 0 ? 4 * Math.PI * area / (per * per) : 0;
            objects.Add(new ObjectMeasurement(i, area, cx, cy, per, circ, bx, by, bw, bh));
        }

        // Overlay: cada etiqueta con un color pseudoaleatorio + bbox y centroide.
        using var overlay = new Mat(src.Rows, src.Cols, MatType.CV_8UC3, Scalar.All(0));
        var rng = new Random(12345);
        var colors = new Scalar[count];
        for (int i = 1; i < count; i++)
            colors[i] = new Scalar(rng.Next(60, 256), rng.Next(60, 256), rng.Next(60, 256));

        var overlayIdx = overlay.GetGenericIndexer<Vec3b>();
        for (int y = 0; y < src.Rows; y++)
        {
            for (int x = 0; x < src.Cols; x++)
            {
                int lbl = labels.At<int>(y, x);
                if (lbl > 0)
                {
                    var c = colors[lbl];
                    overlayIdx[y, x] = new Vec3b((byte)c.Val0, (byte)c.Val1, (byte)c.Val2);
                }
            }
        }
        foreach (var o in objects)
        {
            Cv2.Rectangle(overlay, new Rect(o.BBoxX, o.BBoxY, o.BBoxW, o.BBoxH), new Scalar(255, 255, 255), 1);
            Cv2.DrawMarker(overlay, new Point((int)o.CentroidX, (int)o.CentroidY), new Scalar(255, 255, 255), MarkerTypes.Cross, 8, 1);
            Cv2.PutText(overlay, o.Label.ToString(), new Point(o.BBoxX, Math.Max(10, o.BBoxY - 3)),
                HersheyFonts.HersheySimplex, 0.4, new Scalar(255, 255, 255), 1);
        }

        return new SegmentationMeasureResult(MatConvert.ToColorImage(overlay), objects);
    }

    /// <summary>
    /// Watershed para separar objetos pegados: transformada de distancia →
    /// marcadores por umbral de distancia → Cv2.Watershed sobre la imagen a color.
    /// Devuelve la imagen con las fronteras en rojo y la cantidad de regiones.
    /// </summary>
    public static (ColorImage Overlay, int Regions) Watershed(GrayImage gray, GrayImage binary)
    {
        using var bin = MatConvert.ToMat(binary);
        using var grayMat = MatConvert.ToMat(gray);
        using var color = new Mat();
        Cv2.CvtColor(grayMat, color, ColorConversionCodes.GRAY2BGR);

        // Fondo seguro: dilatación del binario
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(3, 3));
        using var sureBg = new Mat();
        Cv2.Dilate(bin, sureBg, kernel, iterations: 3);

        // Primer plano seguro: umbral sobre la transformada de distancia
        using var dist = new Mat();
        Cv2.DistanceTransform(bin, dist, DistanceTypes.L2, DistanceTransformMasks.Mask5);
        Cv2.MinMaxLoc(dist, out _, out double maxVal);
        using var sureFgF = new Mat();
        Cv2.Threshold(dist, sureFgF, 0.5 * maxVal, 255, ThresholdTypes.Binary);
        using var sureFg = new Mat();
        sureFgF.ConvertTo(sureFg, MatType.CV_8UC1);

        // Zona desconocida = fondo seguro − primer plano seguro
        using var unknown = new Mat();
        Cv2.Subtract(sureBg, sureFg, unknown);

        // Marcadores: componentes del primer plano, +1, y 0 en la zona desconocida
        using var markers = new Mat();
        int nMarkers = Cv2.ConnectedComponents(sureFg, markers, PixelConnectivity.Connectivity8);
        using var markers1 = new Mat();
        Cv2.Add(markers, new Scalar(1), markers1);
        using var unknownMask = new Mat();
        Cv2.Compare(unknown, new Scalar(255), unknownMask, CmpType.EQ);
        markers1.SetTo(new Scalar(0), unknownMask);

        Cv2.Watershed(color, markers1);

        // Fronteras (etiqueta -1) en rojo
        using var boundary = new Mat();
        Cv2.Compare(markers1, new Scalar(-1), boundary, CmpType.EQ);
        color.SetTo(new Scalar(0, 0, 255), boundary);

        return (MatConvert.ToColorImage(color), Math.Max(0, nMarkers - 1));
    }
}
