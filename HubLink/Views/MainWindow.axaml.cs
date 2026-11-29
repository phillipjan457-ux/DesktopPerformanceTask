using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using HubLink.ViewModels;

namespace HubLink.Views;

public partial class MainWindow : Window
{
    private bool exporting;

    public MainWindow() => InitializeComponent();

    private async void ExportClicked(object? sender, RoutedEventArgs args)
    {
        if (exporting || DataContext is not MainViewModel vm || vm.IsLoading) return;
        var rows = vm.VisibleShipments;
        if (rows.Length == 0)
        {
            vm.ExportFeedback = "There are no displayed shipments to export.";
            return;
        }

        exporting = true;
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Export displayed shipments",
                SuggestedFileName = "shipments.csv",
                DefaultExtension = "csv",
                FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }]
            });
            if (file is null) return;
            await using (var stream = await file.OpenWriteAsync())
            {
                if (stream.CanSeek) stream.SetLength(0);
                await ShipmentCsv.WriteAsync(stream, rows);
            }
            vm.ExportFeedback = $"Exported {rows.Length} shipments to {file.Name}.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            vm.ExportFeedback = "CSV export failed. Choose a writable location and retry.";
        }
        finally { exporting = false; }
    }
}
