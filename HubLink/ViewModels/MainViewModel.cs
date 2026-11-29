using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace HubLink.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private Shipment[] loaded = [];
    private string? loadedBranch;
    public string[] Filters { get; } = ["All", .. ShipmentService.Statuses];

    [ObservableProperty] public partial string ServiceUrl { get; set; }
    [ObservableProperty] public partial string Branch { get; set; }
    [ObservableProperty] public partial string Filter { get; set; } = "All";
    [ObservableProperty] public partial Shipment[] VisibleShipments { get; set; } = [];
    [ObservableProperty] public partial string Summary { get; set; } = "No shipments loaded";
    [ObservableProperty] public partial string Feedback { get; set; } = "Enter your instructor's API request URL and branch, then select Refresh.";
    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial string ExportFeedback { get; set; } = "";

    public MainViewModel()
    {
        ServiceUrl = Environment.GetEnvironmentVariable("HUBLINK_REQUEST_URL") ?? "http://127.0.0.1:5080/api/shipments?branchCode={branch}";
        Branch = Environment.GetEnvironmentVariable("HUBLINK_BRANCH") ?? "BR-001";
    }

    partial void OnFilterChanged(string value) => ApplyFilter();
    private void ApplyFilter() => VisibleShipments = Filter == "All" ? loaded :
        loaded.Where(row => row.Status == Filter).ToArray();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        var requestedBranch = Branch.Trim();
        IsLoading = true;
        Feedback = $"Loading shipments for {requestedBranch}...";
        try
        {
            loaded = await ShipmentService.LoadAsync(ServiceUrl.Trim(), requestedBranch);
            loadedBranch = requestedBranch;
            ApplyFilter();
            Summary = $"Total {loaded.Length}   |   " + string.Join("   |   ",
                ShipmentService.Statuses.Select(status => $"{status} {loaded.Count(row => row.Status == status)}"));
            Feedback = loaded.Length == 0 ? $"No shipments for {loadedBranch}." : $"Loaded {loaded.Length} shipments for {loadedBranch}.";
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or InvalidDataException or IOException)
        {
            var message = ex switch
            {
                OperationCanceledException => "Request timed out.",
                HttpRequestException => "Could not reach the shipment service.",
                JsonException => "The service returned unusable shipment data.",
                InvalidDataException => ex.Message,
                _ => "Could not read the shipment response."
            };
            Feedback = loadedBranch is null ? message : $"{message} Showing previously loaded data for {loadedBranch}.";
        }
        finally { IsLoading = false; }
    }
}
