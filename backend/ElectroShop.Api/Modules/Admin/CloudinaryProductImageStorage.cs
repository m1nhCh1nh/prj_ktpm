using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using ElectroShop.Api.Shared.Common;

namespace ElectroShop.Api.Modules.Admin;

public sealed class CloudinaryProductImageStorage : IProductImageStorage
{
    private const string DefaultFolder = "electroshop/products";
    private readonly Cloudinary? cloudinary;
    private readonly string folder;
    private readonly ILogger<CloudinaryProductImageStorage> logger;

    public CloudinaryProductImageStorage(IConfiguration configuration, ILogger<CloudinaryProductImageStorage> logger)
    {
        this.logger = logger;
        folder = configuration["Cloudinary:Folder"]?.Trim() is { Length: > 0 } configuredFolder
            ? configuredFolder
            : DefaultFolder;

        var cloudName = configuration["Cloudinary:CloudName"];
        var apiKey = configuration["Cloudinary:ApiKey"];
        var apiSecret = configuration["Cloudinary:ApiSecret"];
        if (string.IsNullOrWhiteSpace(cloudName) ||
            string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(apiSecret))
            return;

        cloudinary = new Cloudinary(new Account(cloudName, apiKey, apiSecret));
        cloudinary.Api.Secure = true;
    }

    public async Task<string> UploadAsync(Stream image, string fileName, CancellationToken cancellationToken)
    {
        if (cloudinary is null)
            throw new ApiException(503,
                "Cloudinary chưa được cấu hình. Hãy đặt Cloudinary__CloudName, Cloudinary__ApiKey và Cloudinary__ApiSecret trong backend .env.");

        var result = await cloudinary.UploadAsync(new ImageUploadParams
        {
            File = new FileDescription(fileName, image),
            Folder = folder,
            PublicId = Guid.NewGuid().ToString("N"),
            Overwrite = false
        }, cancellationToken);

        if (result.Error is not null || result.SecureUrl is null)
        {
            logger.LogError("Cloudinary product image upload failed: {Error}",
                result.Error?.Message ?? "Cloudinary did not return a secure URL.");
            throw new ApiException(502, "Không thể tải ảnh lên Cloudinary. Vui lòng thử lại.");
        }

        return result.SecureUrl.ToString();
    }
}
