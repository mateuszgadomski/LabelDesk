using System.IO;
using System.Text.Json;
using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class JsonProductTypeRepository : IProductTypeRepository
{
    private readonly IDataPathService _paths;
    private readonly IAppLog _log;

    public JsonProductTypeRepository(IDataPathService paths, IAppLog log)
    {
        _paths = paths;
        _log = log;
    }

    public async Task<IReadOnlyList<ProductType>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        _paths.EnsureFolders();
        var list = new List<ProductType>();
        if (!Directory.Exists(_paths.ProductTypesFolder))
            return list;

        foreach (var dir in Directory.EnumerateDirectories(_paths.ProductTypesFolder))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var type = await ReadTypeAsync(dir, cancellationToken).ConfigureAwait(false);
            if (type is not null)
                list.Add(type);
        }

        return list.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<ProductType?> GetByIdAsync(string typeId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(typeId))
            return null;

        var folder = _paths.GetProductTypeFolder(typeId);
        if (!Directory.Exists(folder))
            return null;

        return await ReadTypeAsync(folder, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result> SaveAsync(ProductType type, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(type.Id))
            return Result.Failure(ErrorKeys.TypeIdRequired);

        try
        {
            var folder = _paths.GetProductTypeFolder(type.Id);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "type.json");
            await using var stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, type, JsonOptions.Default, cancellationToken).ConfigureAwait(false);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to save product type {type.Id}.", ex);
            return Result.Failure(ErrorKeys.SaveType);
        }
    }

    public Task<Result> DeleteAsync(string typeId, CancellationToken cancellationToken = default)
    {
        try
        {
            var folder = _paths.GetProductTypeFolder(typeId);
            if (Directory.Exists(folder))
            {
                foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    try { File.SetAttributes(file, FileAttributes.Normal); } catch { }
                }
                Directory.Delete(folder, recursive: true);
            }
            return Task.FromResult(Result.Success());
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to delete product type {typeId}.", ex);
            return Task.FromResult(Result.Failure(ErrorKeys.DeleteType));
        }
    }

    public async Task<LabelLayout?> GetLayoutAsync(string typeId, CancellationToken cancellationToken = default)
    {
        var type = await GetByIdAsync(typeId, cancellationToken).ConfigureAwait(false);
        if (type is null)
            return null;

        var fileName = string.IsNullOrWhiteSpace(type.LayoutFileName) ? "layout.json" : type.LayoutFileName;
        var path = Path.Combine(_paths.GetProductTypeFolder(typeId), fileName);
        if (!File.Exists(path))
            return null;

        try
        {
            await using var stream = File.OpenRead(path);
            var layout = await JsonSerializer.DeserializeAsync<LabelLayout>(stream, JsonOptions.Default, cancellationToken)
                .ConfigureAwait(false);
            if (layout is not null)
                layout.Normalize();
            return layout;
        }
        catch (Exception ex)
        {
            _log.Warn($"Corrupt layout for {typeId}: {ex.Message}");
            return null;
        }
    }

    public async Task<Result> SaveLayoutAsync(string typeId, LabelLayout layout, CancellationToken cancellationToken = default)
    {
        try
        {
            var type = await GetByIdAsync(typeId, cancellationToken).ConfigureAwait(false);
            if (type is null)
                return Result.Failure(ErrorKeys.TypeNotFound);

            var fileName = string.IsNullOrWhiteSpace(type.LayoutFileName) ? "layout.json" : type.LayoutFileName;
            var folder = _paths.GetProductTypeFolder(typeId);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, fileName);
            await using var stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, layout, JsonOptions.Default, cancellationToken).ConfigureAwait(false);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to save layout for {typeId}.", ex);
            return Result.Failure(ErrorKeys.SaveLayout);
        }
    }

    private async Task<ProductType?> ReadTypeAsync(string folder, CancellationToken cancellationToken)
    {
        var path = Path.Combine(folder, "type.json");
        if (!File.Exists(path))
            return null;

        try
        {
            await using var stream = File.OpenRead(path);
            var type = await JsonSerializer.DeserializeAsync<ProductType>(stream, JsonOptions.Default, cancellationToken)
                .ConfigureAwait(false);
            if (type?.Fields is { Count: > 0 })
                type.Fields = DataBootstrapper.DeduplicateFields(type.Fields);
            return type;
        }
        catch (Exception ex)
        {
            _log.Warn($"Skipping corrupt type folder {folder}: {ex.Message}");
            return null;
        }
    }
}
