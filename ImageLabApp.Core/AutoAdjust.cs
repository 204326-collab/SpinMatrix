namespace ImageLabApp.Core;

public enum AutoDiagnosis
{
    Normal,
    Oscura,
    MuyClara,
    BajoContraste,
    RangoEstrecho,
    Saturada
}

/// <summary>Resultado del modo automático: diagnóstico, descripción, ajuste aplicado y salida (null si no se aplica nada).</summary>
public sealed record AutoAdjustResult(
    AutoDiagnosis Diagnosis,
    string Description,
    string AppliedAdjustment,
    GrayImage? Output);

/// <summary>
/// Tabla de decisión del curso para el modo Automático (Unidad 2):
///   - Saturación (>5% en 0 o 255): advertencia, NO se ajusta automáticamente.
///   - media &lt; 85  → oscura → brillo +β con β = 128 − media.
///   - media &gt; 170 → muy clara → brillo −β con β = media − 128.
///   - desviación estándar &lt; 40 → bajo contraste → estiramiento min-max.
///   - P95 − P5 &lt; 100 → rango estrecho → ecualización.
///   - Si nada aplica → imagen normal, sin cambios.
/// </summary>
public static class AutoAdjust
{
    public static AutoAdjustResult Run(GrayImage gray)
    {
        var hist = Histogram.Compute(gray);
        var s = Histogram.ComputeStats(hist, gray.Pixels.Length);
        string baseInfo = $"media={s.Mean:F1}, σ={s.StdDev:F1}, P5={s.P5:F0}, P95={s.P95:F0}, sat0={s.SaturatedLowPct:F1}%, sat255={s.SaturatedHighPct:F1}%";

        if (s.SaturatedLowPct > 5 || s.SaturatedHighPct > 5)
        {
            return new AutoAdjustResult(
                AutoDiagnosis.Saturada,
                $"Saturación detectada ({baseInfo}). Revisar la captura (iluminación/exposición); no conviene sobreajustar.",
                "ninguno (advertencia)",
                null);
        }

        if (s.Mean < 85)
        {
            double beta = 128 - s.Mean;
            return new AutoAdjustResult(
                AutoDiagnosis.Oscura,
                $"Imagen oscura ({baseInfo}).",
                $"brillo +{beta:F0} (β = 128 − media)",
                IntensityTransforms.Brightness(gray, beta));
        }

        if (s.Mean > 170)
        {
            double beta = s.Mean - 128;
            return new AutoAdjustResult(
                AutoDiagnosis.MuyClara,
                $"Imagen muy clara ({baseInfo}).",
                $"brillo −{beta:F0} (β = media − 128)",
                IntensityTransforms.Brightness(gray, -beta));
        }

        if (s.StdDev < 40)
        {
            return new AutoAdjustResult(
                AutoDiagnosis.BajoContraste,
                $"Bajo contraste ({baseInfo}).",
                "estiramiento min-max (imadjust)",
                IntensityTransforms.StretchMinMax(gray));
        }

        if (s.P95 - s.P5 < 100)
        {
            return new AutoAdjustResult(
                AutoDiagnosis.RangoEstrecho,
                $"Distribución pobre / rango estrecho ({baseInfo}).",
                "ecualización de histograma (histeq)",
                IntensityTransforms.Equalize(gray));
        }

        return new AutoAdjustResult(
            AutoDiagnosis.Normal,
            $"Histograma dentro de rangos normales ({baseInfo}).",
            "ninguno",
            null);
    }
}
