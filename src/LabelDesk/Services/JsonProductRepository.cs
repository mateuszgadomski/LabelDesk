using System.IO;
using System.Text.Json;
using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class JsonProductRepository : IProductRepository
{
    private readonly IDataPathService _paths;
    private readonly IAppLog _log;

    public JsonProductRepository(IDataPathService paths, IAppLog log)
    {
        _paths = paths;
        _log = log;
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        _paths.EnsureFolders();
        var list = new List<Product>();
        foreach (var file in Directory.EnumerateFiles(_paths.ProductsFolder, "*.json"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var product = await ReadAsync(file, cancellationToken).ConfigureAwait(false);
            if (product is not null)
                list.Add(product);
        }

        return list.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(barcode))
            return null;

        var path = _paths.GetProductFilePath(barcode.Trim());
        if (!File.Exists(path))
            return null;

        return await ReadAsync(path, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result> SaveAsync(Product product, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(product.Barcode))
            return Result.Failure(ErrorKeys.BarcodeRequired);

        try
        {
            _paths.EnsureFolders();
            product.Barcode = product.Barcode.Trim();
            product.UpdatedAtUtc = DateTimeOffset.UtcNow;
            var path = _paths.GetProductFilePath(product.Barcode);
            await using var stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, product, JsonOptions.Default, cancellationToken).ConfigureAwait(false);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to save product {product.Barcode}.", ex);
            return Result.Failure(ErrorKeys.SaveProduct);
        }
    }

    public Task<Result> DeleteAsync(string barcode, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = _paths.GetProductFilePath(barcode.Trim());
            if (File.Exists(path))
                File.Delete(path);
            return Task.FromResult(Result.Success());
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to delete product {barcode}.", ex);
            return Task.FromResult(Result.Failure(ErrorKeys.DeleteProduct));
        }
    }

    public async Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var all = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(query))
            return all;

        query = query.Trim();
        return all
            .Where(p =>
                p.Barcode.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private async Task<Product?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<Product>(stream, JsonOptions.Default, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.Warn($"Skipping corrupt product file: {path}. {ex.Message}");
            return null;
        }
    }
}
