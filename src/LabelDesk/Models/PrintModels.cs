using CommunityToolkit.Mvvm.ComponentModel;

namespace LabelDesk.Models;

public sealed class PrintJob
{
    public string Barcode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string TypeId { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public Dictionary<string, string> FieldValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool SaveOverridesToProduct { get; set; }
}

public sealed class PrintHistoryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset PrintedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string Barcode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string TypeId { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public PrintStatus Status { get; set; } = PrintStatus.Success;
    public string? ErrorMessage { get; set; }
    public string? PrinterName { get; set; }
    public Dictionary<string, string> FieldValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class PrintResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }

    public static PrintResult Ok() => new() { Success = true };
    public static PrintResult Fail(string error) => new() { Success = false, ErrorMessage = error };
}

public sealed record PrinterStatusInfo(
    bool IsConfigured,
    bool Exists,
    bool IsOnline,
    bool IsInError,
    string? ErrorKey)
{
    public bool IsReady => IsConfigured && Exists && IsOnline && !IsInError;
}

public sealed partial class RecentPrintItem : ObservableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [ObservableProperty] private DateTimeOffset _timestamp = DateTimeOffset.UtcNow;
    [ObservableProperty] private string _barcode = string.Empty;
    [ObservableProperty] private string _productName = string.Empty;
    [ObservableProperty] private string _typeId = string.Empty;
    [ObservableProperty] private int _quantity = 1;
    [ObservableProperty] private PrintStatus _status = PrintStatus.Success;
    [ObservableProperty] private string? _errorMessage;
    public Dictionary<string, string> FieldValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string LocalTimeFormatted => Timestamp.ToLocalTime().ToString("HH:mm:ss");
    public string QuantityDisplay => $"{Quantity} szt.";
    public bool IsPrinting => Status == PrintStatus.Printing;
    public bool IsSuccess => Status == PrintStatus.Success;
    public bool IsFailed => Status == PrintStatus.Failed;
    public bool IsQueued => Status == PrintStatus.Queued;
    public bool CanReprint => Status != PrintStatus.Printing;

    partial void OnStatusChanged(PrintStatus value)
    {
        OnPropertyChanged(nameof(IsPrinting));
        OnPropertyChanged(nameof(IsSuccess));
        OnPropertyChanged(nameof(IsFailed));
        OnPropertyChanged(nameof(IsQueued));
        OnPropertyChanged(nameof(CanReprint));
    }

    partial void OnQuantityChanged(int value) => OnPropertyChanged(nameof(QuantityDisplay));
    partial void OnTimestampChanged(DateTimeOffset value) => OnPropertyChanged(nameof(LocalTimeFormatted));
}
