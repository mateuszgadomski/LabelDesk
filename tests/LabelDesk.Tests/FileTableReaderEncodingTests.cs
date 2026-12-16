using System.IO;
using System.Text;
using FluentAssertions;
using LabelDesk.Services;
using Xunit;

namespace LabelDesk.Tests;

public class FileTableReaderEncodingTests
{
    private const string PolishCsv = "Kod;Nazwa\n5901234123457;Żółta herbata łagodna\n";

    static FileTableReaderEncodingTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public async Task ReadTableAsync_Windows1250Csv_DecodesPolishLetters()
    {
        var bytes = Encoding.GetEncoding(1250).GetBytes(PolishCsv);

        var name = await ReadNameAsync(bytes);

        name.Should().Be("Żółta herbata łagodna");
    }

    [Fact]
    public async Task ReadTableAsync_Utf8WithoutBom_DecodesPolishLetters()
    {
        var bytes = new UTF8Encoding(false).GetBytes(PolishCsv);

        var name = await ReadNameAsync(bytes);

        name.Should().Be("Żółta herbata łagodna");
    }

    [Fact]
    public async Task ReadTableAsync_Utf8WithBom_DecodesPolishLettersAndCleanHeader()
    {
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(PolishCsv)).ToArray();

        var name = await ReadNameAsync(bytes);

        name.Should().Be("Żółta herbata łagodna");
    }

    [Fact]
    public void DecodeText_Utf16LeWithBom_Decodes()
    {
        var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(PolishCsv)).ToArray();

        FileTableReader.DecodeText(bytes).Should().Be(PolishCsv);
    }

    [Fact]
    public void DecodeText_InvalidUtf8_NeverProducesReplacementChar()
    {
        var bytes = Encoding.GetEncoding(1250).GetBytes("ąćęłńóśźż ĄĆĘŁŃÓŚŹŻ");

        FileTableReader.DecodeText(bytes).Should().Be("ąćęłńóśźż ĄĆĘŁŃÓŚŹŻ").And.NotContain("�");
    }

    private static async Task<string> ReadNameAsync(byte[] bytes)
    {
        var path = Path.Combine(Path.GetTempPath(), $"labeldesk-enc-{Guid.NewGuid():N}.csv");
        await File.WriteAllBytesAsync(path, bytes);
        try
        {
            var result = await new FileTableReader().ReadTableAsync(path);
            result.IsSuccess.Should().BeTrue();
            result.Value!.Columns.Should().Equal("Kod", "Nazwa");
            return result.Value.Rows.Single()["Nazwa"];
        }
        finally
        {
            File.Delete(path);
        }
    }
}
