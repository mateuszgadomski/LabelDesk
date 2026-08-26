using System.IO;
using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class JsonProductRepositoryTests
{
    [Fact]
    public async Task Crud_roundtrip_on_temp_directory()
    {
        var root = Path.Combine(Path.GetTempPath(), "LabelDeskTests", Guid.NewGuid().ToString("N"));
        try
        {
            var paths = new DataPathService(root);
            var log = new FileAppLog(paths);
            var repo = new JsonProductRepository(paths, log);

            var product = new Product
            {
                Barcode = "5901234567893",
                Name = "Earl Grey",
                TypeId = "Tea",
                Fields = new Dictionary<string, string> { ["name"] = "Earl Grey" }
            };

            (await repo.SaveAsync(product)).IsSuccess.Should().BeTrue();
            var loaded = await repo.GetByBarcodeAsync("5901234567893");
            loaded.Should().NotBeNull();
            loaded!.Name.Should().Be("Earl Grey");

            var search = await repo.SearchAsync("Earl");
            search.Should().ContainSingle(p => p.Barcode == "5901234567893");

            (await repo.DeleteAsync("5901234567893")).IsSuccess.Should().BeTrue();
            (await repo.GetByBarcodeAsync("5901234567893")).Should().BeNull();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}
