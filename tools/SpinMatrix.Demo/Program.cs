// Ejecuta los algoritmos reales de ImageLabApp.Core / ImageLabApp.CvOps sobre
// las imágenes de docs/assets/inputs y guarda cada salida en PNG, más un
// resultados.json con histogramas, diagnósticos y mediciones. Las salidas
// alimentan a tools/make_readme_assets.py, que arma los collages del README.
//
// Uso: dotnet run --project tools/SpinMatrix.Demo -- <carpeta_entrada> <carpeta_salida>

using System.Text.Json;
using ImageLabApp.Core;
using ImageLabApp.CvOps;
using OpenCvSharp;

string inDir = args.Length > 0 ? args[0] : "docs/assets/inputs";
string outDir = args.Length > 1 ? args[1] : "docs/assets/_build";
Directory.CreateDirectory(outDir);

GrayImage LoadGray(string name)
{
    using var m = Cv2.ImRead(Path.Combine(inDir, name), ImreadModes.Grayscale);
    if (m.Empty()) throw new FileNotFoundException(name);
    return MatConvert.ToGrayImage(m);
}

ColorImage LoadColor(string name)
{
    using var m = Cv2.ImRead(Path.Combine(inDir, name), ImreadModes.Color);
    if (m.Empty()) throw new FileNotFoundException(name);
    return MatConvert.ToColorImage(m);
}

void Save(GrayImage img, string name)
{
    using var m = MatConvert.ToMat(img);
    Cv2.ImWrite(Path.Combine(outDir, name + ".png"), m);
    Console.WriteLine($"  {name}.png");
}

void SaveColor(ColorImage img, string name)
{
    using var m = MatConvert.ToMat(img);
    Cv2.ImWrite(Path.Combine(outDir, name + ".png"), m);
    Console.WriteLine($"  {name}.png");
}

var meta = new Dictionary<string, object>();

// ---------------------------------------------------------------- Unidad 1
Console.WriteLine("Unidad 1");
var coffee = LoadColor("coffee.png");
SaveColor(coffee, "u1_color");
Save(Grayscale.ToGray(coffee), "u1_gris_manual");

var camera = LoadGray("camera.png");
Save(camera, "camera");
foreach (int n in new[] { 4, 8, 16 }) Save(Sampling.Downsample(camera, n), $"u1_submuestreo_n{n}");
foreach (int b in new[] { 4, 2, 1 }) Save(Sampling.Quantize(camera, b), $"u1_cuantizacion_{b}bits");

// ---------------------------------------------------------------- Unidad 2
Console.WriteLine("Unidad 2");
// Entradas degradadas a propósito (a partir de camera) para demostrar el ajuste automático.
// Oscura sin recortar a 0 (si se satura, el ajuste automático solo advierte).
var oscura = IntensityTransforms.Brightness(IntensityTransforms.Contrast(camera, 0.4), -60);
var bajoContraste = IntensityTransforms.Contrast(camera, 0.3);
Save(oscura, "u2_in_oscura");
Save(bajoContraste, "u2_in_bajo_contraste");

var autoMeta = new Dictionary<string, object>();
foreach (var (name, img) in new[] { ("oscura", oscura), ("bajo_contraste", bajoContraste), ("camera", camera) })
{
    var r = AutoAdjust.Run(img);
    if (r.Output is not null) Save(r.Output, $"u2_auto_{name}");
    autoMeta[name] = new { diagnostico = r.Diagnosis.ToString(), r.Description, ajuste = r.AppliedAdjustment };
}
meta["auto"] = autoMeta;

Save(IntensityTransforms.Equalize(bajoContraste), "u2_ecualizada");
Save(IntensityTransforms.StretchMinMax(bajoContraste), "u2_estirada");
Save(IntensityTransforms.Gamma(oscura, 0.5), "u2_gamma_0.5_oscura");

var hist = new Dictionary<string, object>();
foreach (var (name, img) in new[]
{
    ("bajo_contraste", bajoContraste),
    ("ecualizada", IntensityTransforms.Equalize(bajoContraste)),
    ("camera", camera),
})
{
    var h = Histogram.Compute(img);
    hist[name] = new { bins = h, stats = Histogram.ComputeStats(h, img.Pixels.Length) };
}
meta["histogramas"] = hist;

// Correlación vs convolución con kernel asimétrico (offset +128 = gris medio es 0)
Save(Convolution.Correlate(camera, Kernels.AsymmetricDemo, offset: 128), "u2_correlacion");
Save(Convolution.Convolve(camera, Kernels.AsymmetricDemo, offset: 128), "u2_convolucion");

// Filtros lineales
Save(Convolution.Convolve(camera, Kernels.Average(7)), "u2_promedio_7");
Save(Convolution.Convolve(camera, Kernels.Gaussian(7, 2.0)), "u2_gaussiano_7");
Save(Convolution.Convolve(camera, Kernels.Sharpen), "u2_realce");
Save(Convolution.GradientMagnitude(camera, Kernels.SobelX, Kernels.SobelY), "u2_sobel");
Save(Convolution.GradientMagnitude(camera, Kernels.PrewittX, Kernels.PrewittY), "u2_prewitt");
Save(Convolution.Convolve(camera, Kernels.Laplacian, offset: 128), "u2_laplaciano");

// Filtros no lineales sobre una entrada con ruido sal y pimienta (semilla fija)
var ruido = camera.Clone();
var rng = new Random(42);
for (int i = 0; i < ruido.Pixels.Length; i++)
{
    double p = rng.NextDouble();
    if (p < 0.03) ruido.Pixels[i] = 0;
    else if (p < 0.06) ruido.Pixels[i] = 255;
}
Save(ruido, "u2_in_ruido_sp");
Save(NonLinearFilters.Median(ruido, 3), "u2_mediana_3");
Save(Convolution.Convolve(ruido, Kernels.Average(3)), "u2_promedio_ruido_3");
Save(NonLinearFilters.Max(camera, 5), "u2_maximo_5");
Save(NonLinearFilters.Min(camera, 5), "u2_minimo_5");
Save(NonLinearFilters.Range(camera, 3), "u2_rango_3");
Save(NonLinearFilters.Bilateral(camera, 7, 3.0, 30.0), "u2_bilateral");

// ---------------------------------------------------------------- Unidad 3
Console.WriteLine("Unidad 3");
Save(Fourier.SpectrumOnly(camera), "u3_espectro");
foreach (var fam in new[] { FreqFilterFamily.Ideal, FreqFilterFamily.Gaussiano, FreqFilterFamily.Butterworth })
foreach (bool hp in new[] { false, true })
{
    var r = Fourier.Apply(camera, fam, hp, 30, 2);
    string tag = $"{fam.ToString().ToLowerInvariant()}_{(hp ? "pa" : "pb")}";
    Save(r.Mask, $"u3_mascara_{tag}");
    Save(r.Filtered, $"u3_filtrada_{tag}");
}
foreach (int d0 in new[] { 10, 30, 60 })
    Save(Fourier.Apply(camera, FreqFilterFamily.Gaussiano, false, d0, 2).Filtered, $"u3_gauss_pb_d0_{d0}");

// ---------------------------------------------------------------- Unidad 4
Console.WriteLine("Unidad 4");
var coins = LoadGray("coins.png");
Save(coins, "coins");
var (otsuBin, otsuT) = Segmentation.Threshold(coins, ThresholdMethod.Otsu);
Save(otsuBin, "u4_otsu");
// La iluminación de coins no es uniforme: suavizado gaussiano 5x5 (convolución propia)
// y umbral adaptativo, como en el ejemplo clásico de MATLAB (imfill + bwareaopen).
var coinsSuave = Convolution.Convolve(coins, Kernels.Gaussian(5, 1.1));
var (adaptBin, _) = Segmentation.Threshold(coinsSuave, ThresholdMethod.Adaptativo, 51, -10);
Save(adaptBin, "u4_adaptativo");

var bin = Segmentation.Morphology(adaptBin, MorphOperation.Cierre, StructShape.Elipse, 5);
Save(bin, "u4_cierre");
// Quitar primero los fragmentos pequeños del borde: FillHoles rellena desde la
// esquina (0,0) y si esa esquina es primer plano, todo queda en blanco.
bin = Segmentation.RemoveSmall(bin, 300, 8);
bin = Segmentation.FillHoles(bin);
Save(bin, "u4_relleno");
bin = Segmentation.RemoveSmall(bin, 300, 8);
Save(bin, "u4_limpia");

var measure = Segmentation.Measure(bin, 8);
SaveColor(measure.Overlay, "u4_componentes");
var (ws, regions) = Segmentation.Watershed(coins, bin);
SaveColor(ws, "u4_watershed");

meta["segmentacion"] = new
{
    umbral_otsu = otsuT,
    objetos = measure.Objects,
    regiones_watershed = regions,
};

// ---------------------------------------------------------------- Pipeline de inferencia
Console.WriteLine("Pipeline de inferencia");
SaveColor(InferencePreprocess.Preview(coffee), "inf_preprocesada");
meta["inferencia_jpeg_bytes"] = InferencePreprocess.RunToJpeg(coffee).Length;

File.WriteAllText(Path.Combine(outDir, "resultados.json"),
    JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("Listo: " + Path.GetFullPath(outDir));
