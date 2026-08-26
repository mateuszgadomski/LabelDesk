using System.Runtime.InteropServices;
using System.Text;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Printing;

public sealed class WindowsRawPrinterService : IPrintService
{
    private readonly IAppLog _log;

    public WindowsRawPrinterService(IAppLog log)
    {
        _log = log;
    }

    public IReadOnlyList<string> GetInstalledPrinters()
    {
        return RawPrinterHelper.EnumInstalledPrinters(_log);
    }

    public PrinterStatusInfo GetPrinterStatus(string? printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName))
            return new PrinterStatusInfo(false, false, false, false, ErrorKeys.NoPrinter);

        try
        {
            var installed = GetInstalledPrinters();
            if (installed.Count > 0 && !installed.Any(p => string.Equals(p, printerName, StringComparison.OrdinalIgnoreCase)))
                return new PrinterStatusInfo(true, false, false, false, ErrorKeys.PrinterNotFound);

            return RawPrinterHelper.GetNativePrinterStatus(printerName, _log);
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not inspect printer status for {printerName}: {ex.Message}");
            return new PrinterStatusInfo(true, true, true, false, null);
        }
    }

    private static readonly string[] ThermalKeywords =
    [
        "zebra", "zdesigner", "lp2844", "gk420", "gx420", "zd420", "zd220", "zd421", "zt230", "zt410",
        "tsc", "godex", "citizen", "datamax", "xprinter", "bixolon", "honeywell", "intermec", "sato",
        "argox", "seiko", "cl-s", "cl-e", "da220", "te200", "g500", "rt700", "pos-58", "pos-80"
    ];

    public PrinterEngineType DetectEngine(string? printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName))
            return PrinterEngineType.ZplRaw;

        var nameLower = printerName.ToLowerInvariant();
        if (ThermalKeywords.Any(k => nameLower.Contains(k, StringComparison.OrdinalIgnoreCase)))
            return PrinterEngineType.ZplRaw;

        return PrinterEngineType.StandardDocument;
    }

    public Task<PrintResult> PrintRawAsync(string printerName, string zpl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(printerName))
            return Task.FromResult(PrintResult.Fail(ErrorKeys.NoPrinter));

        if (string.IsNullOrWhiteSpace(zpl))
            return Task.FromResult(PrintResult.Fail(ErrorKeys.Generic));

        try
        {
            var status = GetPrinterStatus(printerName);
            if (!status.Exists)
                return Task.FromResult(PrintResult.Fail(ErrorKeys.PrinterNotFound));
            if (!status.IsOnline)
                return Task.FromResult(PrintResult.Fail(ErrorKeys.PrinterOffline));
            if (status.IsInError)
                return Task.FromResult(PrintResult.Fail(ErrorKeys.PrinterError));

            var bytes = Encoding.UTF8.GetBytes(zpl);
            var printResult = RawPrinterHelper.SendBytesToPrinter(printerName, bytes, _log);
            if (!printResult.Success)
                return Task.FromResult(PrintResult.Fail(printResult.ErrorMessage ?? ErrorKeys.PrintFailed));

            return Task.FromResult(PrintResult.Ok());
        }
        catch (Exception ex)
        {
            _log.Error($"RAW print failed on {printerName}.", ex);
            return Task.FromResult(PrintResult.Fail(ErrorKeys.PrintFailed));
        }
    }

    public Task<PrintResult> PrintDocumentAsync(
        string printerName,
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        int quantity = 1,
        IReadOnlyDictionary<string, string>? fieldLabels = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(printerName))
            return Task.FromResult(PrintResult.Fail(ErrorKeys.NoPrinter));

        try
        {
            var status = GetPrinterStatus(printerName);
            if (!status.Exists)
                return Task.FromResult(PrintResult.Fail(ErrorKeys.PrinterNotFound));
            if (!status.IsOnline)
                return Task.FromResult(PrintResult.Fail(ErrorKeys.PrinterOffline));
            if (status.IsInError)
                return Task.FromResult(PrintResult.Fail(ErrorKeys.PrinterError));

            var copies = Math.Clamp(quantity, 1, 9999);

            if (System.Windows.Application.Current?.Dispatcher is not null && !System.Windows.Application.Current.Dispatcher.CheckAccess())
            {
                return System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    Task.FromResult(PrintDocumentInternal(printerName, layout, printSize, values, copies, fieldLabels)));
            }

            return Task.FromResult(PrintDocumentInternal(printerName, layout, printSize, values, copies, fieldLabels));
        }
        catch (Exception ex)
        {
            _log.Error($"Document print failed on {printerName}.", ex);
            return Task.FromResult(PrintResult.Fail(ErrorKeys.PrintFailed));
        }
    }

    private PrintResult PrintDocumentInternal(
        string printerName,
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        int copies,
        IReadOnlyDictionary<string, string>? fieldLabels)
    {
        try
        {
            var visualRenderer = new LabelPdfExportService(new BarcodeService());
            var visual = visualRenderer.RenderVisual(layout, printSize, values, fieldLabels);

            var printServer = new System.Printing.LocalPrintServer();
            var printQueue = printServer.GetPrintQueue(printerName);
            var writer = System.Printing.PrintQueue.CreateXpsDocumentWriter(printQueue);

            var ticket = printQueue.DefaultPrintTicket;
            if (ticket is not null)
            {
                ticket.CopyCount = copies;
            }

            writer.Write(visual, ticket);
            return PrintResult.Ok();
        }
        catch (Exception ex)
        {
            _log.Error($"PrintDocumentInternal error for {printerName}: {ex.Message}", ex);
            return PrintResult.Fail(ErrorKeys.PrintFailed);
        }
    }
}

internal static class RawPrinterHelper
{
    private const uint PRINTER_ENUM_LOCAL = 0x00000002;
    private const uint PRINTER_ENUM_CONNECTIONS = 0x00000004;

    private const uint PRINTER_ATTRIBUTE_WORK_OFFLINE = 0x00000400;

    private const uint PRINTER_STATUS_PAUSED = 0x00000001;
    private const uint PRINTER_STATUS_ERROR = 0x00000002;
    private const uint PRINTER_STATUS_PAPER_JAM = 0x00000008;
    private const uint PRINTER_STATUS_PAPER_OUT = 0x00000010;
    private const uint PRINTER_STATUS_PAPER_PROBLEM = 0x00000040;
    private const uint PRINTER_STATUS_OFFLINE = 0x00000080;
    private const uint PRINTER_STATUS_NOT_AVAILABLE = 0x00001000;
    private const uint PRINTER_STATUS_USER_INTERVENTION = 0x00100000;
    private const uint PRINTER_STATUS_DOOR_OPEN = 0x00400000;
    private const uint PRINTER_STATUS_SERVER_UNKNOWN = 0x00800000;

    private const int JOB_CONTROL_DELETE = 5;
    private const uint JOB_STATUS_ERROR = 0x00000002;
    private const uint JOB_STATUS_OFFLINE = 0x00000020;
    private const uint JOB_STATUS_PAPEROUT = 0x00000040;
    private const uint JOB_STATUS_BLOCKED_DEVQ = 0x00000200;
    private const uint JOB_STATUS_USER_INTERVENTION = 0x00000400;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private class DocInfoW
    {
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? pDocName;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? pOutputFile;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? pDataType;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PRINTER_INFO_2
    {
        public string? pServerName;
        public string? pPrinterName;
        public string? pShareName;
        public string? pPortName;
        public string? pDriverName;
        public string? pComment;
        public string? pLocation;
        public IntPtr pDevMode;
        public string? pSepFile;
        public string? pPrintProcessor;
        public string? pDatatype;
        public string? pParameters;
        public IntPtr pSecurityDescriptor;
        public uint Attributes;
        public uint Priority;
        public uint DefaultPriority;
        public uint StartTime;
        public uint UntilTime;
        public uint Status;
        public uint cJobs;
        public uint AveragePPM;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PRINTER_INFO_4
    {
        public string? pPrinterName;
        public string? pServerName;
        public uint Attributes;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct JOB_INFO_1
    {
        public int JobId;
        public string? pPrinterName;
        public string? pMachineName;
        public string? pUserName;
        public string? pDocument;
        public string? pDatatype;
        public string? pStatus;
        public uint Status;
        public uint Priority;
        public uint Position;
        public uint TotalPages;
        public uint PagesPrinted;
        public ushort Year;
        public ushort Month;
        public ushort DayOfWeek;
        public ushort Day;
        public ushort Hour;
        public ushort Minute;
        public ushort Second;
        public ushort Milliseconds;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool OpenPrinter(string pPrinterName, out IntPtr phPrinter, IntPtr pDefault);

    [DllImport("winspool.drv", EntryPoint = "ClosePrinter", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", EntryPoint = "GetPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool GetPrinter(IntPtr hPrinter, int dwLevel, IntPtr pPrinter, int cbBuf, out int pcbNeeded);

    [DllImport("winspool.drv", EntryPoint = "EnumPrintersW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool EnumPrinters(uint flags, string? name, uint level, IntPtr pPrinterEnum, uint cbBuf, out uint pcbNeeded, out uint pcReturned);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int StartDocPrinter(IntPtr hPrinter, int level, [In] DocInfoW di);

    [DllImport("winspool.drv", EntryPoint = "EndDocPrinter", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", EntryPoint = "StartPagePrinter", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", EntryPoint = "EndPagePrinter", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", EntryPoint = "WritePrinter", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

    [DllImport("winspool.drv", EntryPoint = "GetJobW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool GetJob(IntPtr hPrinter, int jobId, int dwLevel, IntPtr pJob, int cbBuf, out int pcbNeeded);

    [DllImport("winspool.drv", EntryPoint = "SetJobW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool SetJob(IntPtr hPrinter, int jobId, int dwLevel, IntPtr pJob, int dwCommand);

    public static IReadOnlyList<string> EnumInstalledPrinters(IAppLog log)
    {
        var result = new List<string>();
        try
        {
            uint needed = 0;
            uint returned = 0;
            uint flags = PRINTER_ENUM_LOCAL | PRINTER_ENUM_CONNECTIONS;
            EnumPrinters(flags, null, 4, IntPtr.Zero, 0, out needed, out returned);
            if (needed == 0)
                return result;

            var buffer = Marshal.AllocHGlobal((int)needed);
            try
            {
                if (EnumPrinters(flags, null, 4, buffer, needed, out needed, out returned))
                {
                    var structSize = Marshal.SizeOf<PRINTER_INFO_4>();
                    for (var i = 0; i < returned; i++)
                    {
                        var ptr = new IntPtr(buffer.ToInt64() + (i * structSize));
                        var info = Marshal.PtrToStructure<PRINTER_INFO_4>(ptr);
                        if (!string.IsNullOrWhiteSpace(info.pPrinterName))
                            result.Add(info.pPrinterName);
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (Exception ex)
        {
            log.Error("Win32 EnumPrinters failed.", ex);
        }

        return result.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static PrinterStatusInfo GetNativePrinterStatus(string printerName, IAppLog log)
    {
        if (!OpenPrinter(printerName, out var hPrinter, IntPtr.Zero))
            return new PrinterStatusInfo(true, false, false, false, ErrorKeys.PrinterNotFound);

        try
        {
            GetPrinter(hPrinter, 2, IntPtr.Zero, 0, out var needed);
            if (needed <= 0)
                return new PrinterStatusInfo(true, true, true, false, null);

            var buffer = Marshal.AllocHGlobal(needed);
            try
            {
                if (!GetPrinter(hPrinter, 2, buffer, needed, out needed))
                    return new PrinterStatusInfo(true, true, true, false, null);

                var info = Marshal.PtrToStructure<PRINTER_INFO_2>(buffer);

                var isOffline = (info.Attributes & PRINTER_ATTRIBUTE_WORK_OFFLINE) != 0
                    || (info.Status & PRINTER_STATUS_OFFLINE) != 0
                    || (info.Status & PRINTER_STATUS_NOT_AVAILABLE) != 0;

                var isInError = (info.Status & (PRINTER_STATUS_ERROR
                    | PRINTER_STATUS_PAPER_JAM
                    | PRINTER_STATUS_PAPER_OUT
                    | PRINTER_STATUS_PAPER_PROBLEM
                    | PRINTER_STATUS_DOOR_OPEN
                    | PRINTER_STATUS_USER_INTERVENTION
                    | PRINTER_STATUS_SERVER_UNKNOWN)) != 0;

                if (isOffline)
                    return new PrinterStatusInfo(true, true, false, isInError, ErrorKeys.PrinterOffline);

                if (isInError)
                    return new PrinterStatusInfo(true, true, true, true, ErrorKeys.PrinterError);

                return new PrinterStatusInfo(true, true, true, false, null);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        finally
        {
            ClosePrinter(hPrinter);
        }
    }

    public static (bool Success, string? ErrorMessage) SendBytesToPrinter(string printerName, byte[] bytes, IAppLog log)
    {
        if (!OpenPrinter(printerName, out var printer, IntPtr.Zero))
            return (false, ErrorKeys.PrinterNotFound);

        var docInfo = new DocInfoW
        {
            pDocName = "LabelDesk ZPL",
            pDataType = "RAW"
        };

        var jobId = 0;
        try
        {
            jobId = StartDocPrinter(printer, 1, docInfo);
            if (jobId == 0)
                return (false, ErrorKeys.PrintFailed);

            try
            {
                if (!StartPagePrinter(printer))
                {
                    CancelJob(printer, jobId);
                    return (false, ErrorKeys.PrintFailed);
                }

                try
                {
                    var unmanaged = Marshal.AllocCoTaskMem(bytes.Length);
                    try
                    {
                        Marshal.Copy(bytes, 0, unmanaged, bytes.Length);
                        if (!WritePrinter(printer, unmanaged, bytes.Length, out var written) || written != bytes.Length)
                        {
                            CancelJob(printer, jobId);
                            return (false, ErrorKeys.PrintFailed);
                        }
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(unmanaged);
                    }
                }
                finally
                {
                    EndPagePrinter(printer);
                }
            }
            finally
            {
                EndDocPrinter(printer);
            }

            // Inspect job state right after queueing
            if (IsJobInErrorOrOffline(printer, jobId))
            {
                CancelJob(printer, jobId);
                return (false, ErrorKeys.PrinterOffline);
            }

            return (true, null);
        }
        finally
        {
            ClosePrinter(printer);
        }
    }

    private static bool IsJobInErrorOrOffline(IntPtr printer, int jobId)
    {
        try
        {
            GetJob(printer, jobId, 1, IntPtr.Zero, 0, out var needed);
            if (needed <= 0)
                return false;

            var buffer = Marshal.AllocHGlobal(needed);
            try
            {
                if (!GetJob(printer, jobId, 1, buffer, needed, out needed))
                    return false;

                var jobInfo = Marshal.PtrToStructure<JOB_INFO_1>(buffer);
                return (jobInfo.Status & (JOB_STATUS_ERROR | JOB_STATUS_OFFLINE | JOB_STATUS_PAPEROUT | JOB_STATUS_BLOCKED_DEVQ | JOB_STATUS_USER_INTERVENTION)) != 0;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch
        {
            return false;
        }
    }

    private static void CancelJob(IntPtr printer, int jobId)
    {
        try
        {
            SetJob(printer, jobId, 0, IntPtr.Zero, JOB_CONTROL_DELETE);
        }
        catch
        {
            // Best effort cancellation
        }
    }
}
