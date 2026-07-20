namespace ImageLabApp.Inference;

public sealed record ClassifyDto(string Label, double Confidence);

public sealed record BoxDto(double X1, double Y1, double X2, double Y2, string Label, double Confidence);
public sealed record DetectDto(List<BoxDto> Boxes);

public sealed record MaskDto(string Label, double Confidence, List<double[]> Polygon);
public sealed record SegmentDto(List<MaskDto> Masks);

/// <summary>Respuesta de GET /status: qué modelos están cargados.</summary>
public sealed record StatusDto(Dictionary<string, bool> Models);
