using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.UI.Services;
using Microsoft.Win32;

namespace ImageLabApp.UI.ViewModels;

public partial class ResultsViewModel : ObservableObject
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly ResultsStore _store;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public ObservableCollection<ResultRow> Rows => _store.Rows;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    [ObservableProperty] private string _statusText = "";

    public ResultsViewModel(ResultsStore store)
    {
        _store = store;
    }

    [RelayCommand]
    private void ExportCsv()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "CSV|*.csv",
            FileName = $"mediciones_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            _store.ExportCsv(dlg.FileName);
            StatusText = $"Exportado a {dlg.FileName} ({Rows.Count} filas).";
        }
        catch (Exception ex)
        {
            StatusText = "Error al exportar: " + ex.Message;
        }
    }

    [RelayCommand]
    private void Clear()
    {
        _store.Clear();
        StatusText = "Tabla vaciada.";
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
