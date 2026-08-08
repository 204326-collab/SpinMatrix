using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;

namespace ImageLabApp.UI.Services;

public sealed class ResultRow
{
    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public string Timestamp { get; init; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    public string Operation { get; init; } = "";
    public string Parameters { get; init; } = "";
    public double? Area { get; init; }

    public double? Perimeter { get; init; }

    public string Centroid { get; init; } = "";
    public double? Circularity { get; init; }

    public string Mode { get; init; } = "";
    public string Prediction { get; init; } = "";
    public double? Confidence { get; init; }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}

public sealed class ResultsStore
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public ObservableCollection<ResultRow> Rows { get; } = new();

    public void Add(ResultRow row)
    {
        if (Application.Current?.Dispatcher.CheckAccess() == false)
            Application.Current.Dispatcher.Invoke(() => Rows.Add(row));
        else
            Rows.Add(row);
    }

    public void Clear() => Rows.Clear();

    public void ExportCsv(string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Timestamp,Operacion,Parametros,Area,Perimetro,Centroide,Circularidad,Modo,Prediccion,Confianza");
        foreach (var r in Rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.Timestamp), Csv(r.Operation), Csv(r.Parameters),
                Num(r.Area), Num(r.Perimeter), Csv(r.Centroid), Num(r.Circularity),
                Csv(r.Mode), Csv(r.Prediction), Num(r.Confidence)));
        }
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    private static string Num(double? v) => v?.ToString("F3", CultureInfo.InvariantCulture) ?? "";

    private static string Csv(string s)
    {
        if (s.Contains(',') || s.Contains('"') || s.Contains('\n'))
            return '"' + s.Replace("\"", "\"\"") + '"';
        return s;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
