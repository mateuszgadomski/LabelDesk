using System.IO;
using System.Text;
using ExcelDataReader;
using LabelDesk.Models;

namespace LabelDesk.Services;

public interface IFileTableReader
{
    Task<Result<ParsedTableData>> ReadTableAsync(string filePath, int maxPreviewRows = 0, CancellationToken ct = default);
}

public sealed class FileTableReader : IFileTableReader
{
    static FileTableReader()
    {
        // Required for ExcelDataReader on older code pages in .NET Core / 10
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public async Task<Result<ParsedTableData>> ReadTableAsync(string filePath, int maxPreviewRows = 0, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return Result<ParsedTableData>.Fail("Plik nie istnieje lub ścieżka jest nieprawidłowa.");

        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        try
        {
            return ext switch
            {
                ".csv" or ".tsv" or ".txt" => await ReadCsvAsync(filePath, maxPreviewRows, ct),
                ".xlsx" or ".xlsm" or ".xls" => await Task.Run(() => ReadExcel(filePath, maxPreviewRows), ct),
                _ => Result<ParsedTableData>.Fail($"Nieobsługiwany format pliku: {ext}. Obsługiwane formaty: .csv, .xlsx, .xlsm, .xls")
            };
        }
        catch (Exception ex)
        {
            return Result<ParsedTableData>.Fail($"Błąd podczas odczytu pliku: {ex.Message}");
        }
    }

    private static async Task<Result<ParsedTableData>> ReadCsvAsync(string filePath, int maxPreviewRows, CancellationToken ct)
    {
        var bytes = await File.ReadAllBytesAsync(filePath, ct);
        var csvText = DecodeText(bytes);

        if (string.IsNullOrWhiteSpace(csvText))
            return Result<ParsedTableData>.Fail("Plik CSV jest pusty.");

        // Detect delimiter from top 1000 characters or first non-empty line
        var firstLine = csvText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? csvText;
        var delimiter = DetectCsvDelimiter([firstLine]);

        var allRecords = ParseCsvDocument(csvText, delimiter);
        if (allRecords.Count == 0)
            return Result<ParsedTableData>.Fail("Nie znaleziono wierszy w pliku CSV.");

        var rawHeaders = allRecords[0];

        // Sanitize headers (remove BOM, empty names)
        var columns = new List<string>();
        for (var i = 0; i < rawHeaders.Count; i++)
        {
            var name = rawHeaders[i].Trim().TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(name))
                name = $"Kolumna_{i + 1}";
            columns.Add(name);
        }

        var rows = new List<Dictionary<string, string>>();
        var dataRecords = allRecords.Skip(1);
        if (maxPreviewRows > 0)
            dataRecords = dataRecords.Take(maxPreviewRows);

        foreach (var record in dataRecords)
        {
            ct.ThrowIfCancellationRequested();
            var rowDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < columns.Count; i++)
            {
                var colName = columns[i];
                var val = i < record.Count ? record[i] : string.Empty;
                rowDict[colName] = val;
            }

            // Only add if row has at least one non-empty value
            if (rowDict.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
                rows.Add(rowDict);
        }

        var data = new ParsedTableData
        {
            FilePath = filePath,
            FileName = Path.GetFileName(filePath),
            Columns = columns,
            Rows = rows
        };

        return Result<ParsedTableData>.Ok(data);
    }

    private static Result<ParsedTableData> ReadExcel(string filePath, int maxPreviewRows)
    {
        using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = ExcelReaderFactory.CreateReader(stream);

        if (!reader.Read())
            return Result<ParsedTableData>.Fail("Plik Excel jest pusty.");

        var columns = new List<string>();
        for (var i = 0; i < reader.FieldCount; i++)
        {
            var headerVal = reader.GetValue(i)?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(headerVal))
                headerVal = $"Kolumna_{i + 1}";
            columns.Add(headerVal);
        }

        var rows = new List<Dictionary<string, string>>();
        while (reader.Read())
        {
            if (maxPreviewRows > 0 && rows.Count >= maxPreviewRows)
                break;

            var rowDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < columns.Count; i++)
            {
                var colName = columns[i];
                var rawVal = i < reader.FieldCount ? reader.GetValue(i) : null;
                rowDict[colName] = rawVal?.ToString()?.Trim() ?? string.Empty;
            }

            if (rowDict.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
                rows.Add(rowDict);
        }

        var data = new ParsedTableData
        {
            FilePath = filePath,
            FileName = Path.GetFileName(filePath),
            Columns = columns,
            Rows = rows
        };

        return Result<ParsedTableData>.Ok(data);
    }

    private static char DetectCsvDelimiter(IEnumerable<string> sampleLines)
    {
        char[] candidates = [';', ',', '\t', '|'];
        var bestChar = ';';
        var maxCount = -1;

        foreach (var candidate in candidates)
        {
            var total = sampleLines.Sum(l => l.Count(c => c == candidate));
            if (total > maxCount)
            {
                maxCount = total;
                bestChar = candidate;
            }
        }

        return bestChar;
    }

    public static List<List<string>> ParseCsvDocument(string csvText, char delimiter)
    {
        var records = new List<List<string>>();
        var currentRecord = new List<string>();
        var currentField = new StringBuilder();
        var inQuotes = false;
        var i = 0;

        while (i < csvText.Length)
        {
            var c = csvText[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < csvText.Length && csvText[i + 1] == '"')
                    {
                        currentField.Append('"');
                        i += 2;
                        continue;
                    }
                    else
                    {
                        inQuotes = false;
                        i++;
                        continue;
                    }
                }
                else
                {
                    currentField.Append(c);
                    i++;
                    continue;
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                    i++;
                    continue;
                }
                else if (c == delimiter)
                {
                    currentRecord.Add(currentField.ToString().Trim());
                    currentField.Clear();
                    i++;
                    continue;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < csvText.Length && csvText[i + 1] == '\n')
                        i++;

                    currentRecord.Add(currentField.ToString().Trim());
                    currentField.Clear();

                    if (currentRecord.Any(f => !string.IsNullOrWhiteSpace(f)))
                    {
                        records.Add(currentRecord);
                    }
                    currentRecord = new List<string>();
                    i++;
                    continue;
                }
                else
                {
                    currentField.Append(c);
                    i++;
                    continue;
                }
            }
        }

        if (currentField.Length > 0 || currentRecord.Count > 0)
        {
            currentRecord.Add(currentField.ToString().Trim());
            if (currentRecord.Any(f => !string.IsNullOrWhiteSpace(f)))
            {
                records.Add(currentRecord);
            }
        }

        return records;
    }

    public static List<string> ParseCsvLine(string line, char delimiter)
    {
        var records = ParseCsvDocument(line, delimiter);
        return records.Count > 0 ? records[0] : [];
    }

    internal static string DecodeText(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

        // No BOM: strict UTF-8 first; Excel on Polish Windows saves CSV as Windows-1250
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1250).GetString(bytes);
        }
    }
}

