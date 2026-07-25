namespace ImageLabApp.Capture;

/// <summary>Una cámara local disponible en el equipo.</summary>
/// <param name="Index">Índice que se pasa a OpenCV (VideoCapture).</param>
/// <param name="Name">Nombre amigable del dispositivo.</param>
public sealed record CameraDevice(int Index, string Name)
{
    public string Display => $"{Name}  ·  índice {Index}";
}

/// <summary>
/// Lista las cámaras locales. Usa la enumeración de DirectShow, que es la misma
/// que indexa OpenCV: así el nombre mostrado corresponde de verdad al índice que
/// se abre. Solo lee nombres, no abre dispositivos, por lo que no enciende la luz
/// de la cámara al detectar.
/// </summary>
public static class CameraEnumerator
{
    public static List<CameraDevice> List()
    {
        var names = DirectShowDevices.ListNames();
        if (names.Count == 0)
        {
            // Sin DirectShow: ofrecer índices genéricos para no dejar al usuario sin opciones.
            return Enumerable.Range(0, 3)
                .Select(i => new CameraDevice(i, $"Cámara {i}"))
                .ToList();
        }
        return names.Select((n, i) => new CameraDevice(i, n)).ToList();
    }
}
