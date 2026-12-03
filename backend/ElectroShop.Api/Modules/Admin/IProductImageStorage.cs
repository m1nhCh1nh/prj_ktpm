namespace ElectroShop.Api.Modules.Admin;

public interface IProductImageStorage
{
    Task<string> UploadAsync(Stream image, string fileName, CancellationToken cancellationToken);
}
