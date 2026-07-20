using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageLabApp.UI.Services;
using Microsoft.Win32;

namespace ImageLabApp.UI.ViewModels;

public partial class ResultsViewModel : ObservableObject
{
    private readonly ResultsStore _store;

    public ObservableCollection<ResultRow> Rows => _store.Rows;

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
}
