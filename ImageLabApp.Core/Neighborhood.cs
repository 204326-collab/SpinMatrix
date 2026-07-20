namespace ImageLabApp.Core;

/// <summary>
/// Vecindad y métricas de distancia entre píxeles (Unidad 1).
/// </summary>
public static class Neighborhood
{
    /// <summary>Vecinos 4-conectados (arriba, abajo, izquierda, derecha).</summary>
    public static readonly (int Dx, int Dy)[] N4 = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    /// <summary>Vecinos diagonales.</summary>
    public static readonly (int Dx, int Dy)[] Nd = { (1, 1), (1, -1), (-1, 1), (-1, -1) };

    /// <summary>Vecinos 8-conectados (N4 ∪ ND).</summary>
    public static (int Dx, int Dy)[] N8 => N4.Concat(Nd).ToArray();

    /// <summary>Distancia euclidiana dE = sqrt((x1-x2)² + (y1-y2)²).</summary>
    public static double Euclidean(int x1, int y1, int x2, int y2)
        => Math.Sqrt(Math.Pow(x1 - x2, 2) + Math.Pow(y1 - y2, 2));

    /// <summary>Distancia city-block d4 = |x1-x2| + |y1-y2|.</summary>
    public static int D4(int x1, int y1, int x2, int y2)
        => Math.Abs(x1 - x2) + Math.Abs(y1 - y2);

    /// <summary>Distancia de tablero (chessboard) d8 = max(|x1-x2|, |y1-y2|).</summary>
    public static int D8(int x1, int y1, int x2, int y2)
        => Math.Max(Math.Abs(x1 - x2), Math.Abs(y1 - y2));
}
