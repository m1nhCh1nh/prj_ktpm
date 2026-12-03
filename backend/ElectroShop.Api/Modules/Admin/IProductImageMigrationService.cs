namespace ElectroShop.Api.Modules.Admin;

public interface IProductImageMigrationService
{
    Task<LocalProductImageMigrationResult> MigrateAsync(CancellationToken cancellationToken);
}

/// <summary>Counts successfully migrated local images and updated product records.</summary>
public sealed record LocalProductImageMigrationResult(int UploadedImages, int UpdatedProducts);
