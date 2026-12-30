using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;

namespace StockDesk.Services;

/// <summary>Keeps message boxes and file pickers out of the view models, so those can be unit tested.</summary>
public interface IDialogService
{
    bool Confirm(string message);
    void ShowError(string message);
    string? PickPdfPath(string suggestedName);
    void OpenFile(string path);
}

public class DialogService : IDialogService
{
    private const string Title = "StockDesk";

    public bool Confirm(string message) =>
        MessageBox.Show(message, Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    public void ShowError(string message) =>
        MessageBox.Show(message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public string? PickPdfPath(string suggestedName)
    {
        var dialog = new SaveFileDialog { FileName = suggestedName, DefaultExt = ".pdf", Filter = "PDF files|*.pdf" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public void OpenFile(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
}
