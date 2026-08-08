namespace ImageLabApp.Capture;

public sealed record CameraDevice(int Index, string Name)
{
    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public string Display => $"{Name}  ·  índice {Index}";

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}

public static class CameraEnumerator
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    public static List<CameraDevice> List()
    {
        var names = DirectShowDevices.ListNames();
        if (names.Count == 0)
        {

            return Enumerable.Range(0, 3)
                .Select(i => new CameraDevice(i, $"Cámara {i}"))
                .ToList();
        }
        return names.Select((n, i) => new CameraDevice(i, n)).ToList();
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
