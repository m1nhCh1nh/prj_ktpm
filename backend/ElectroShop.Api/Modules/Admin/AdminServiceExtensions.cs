using ElectroShop.Api.Modules.Admin.Development;
using ElectroShop.Api.Modules.Admin.Data;
using ElectroShop.Api.Modules.Admin.Reports;
using ElectroShop.Api.Modules.Admin.Validation;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using ElectroShop.Api.Shared.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ElectroShop.Api.Modules.Admin;

public static class AdminServiceExtensions
{
    public static IServiceCollection AddAdminModule(this IServiceCollection services, IConfiguration config, IHostEnvironment environment)
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        services.AddSingleton<ProductCacheVersion>();
        services.AddSingleton<IProductImageStorage, CloudinaryProductImageStorage>();
        services.AddScoped<IProductImageMigrationService, LocalProductImageMigrationService>();
        services.AddHttpContextAccessor();
        services.AddScoped<ProductCommandService>();
        services.AddScoped<IProductCommandService>(sp => sp.GetRequiredService<ProductCommandService>());
        services.AddScoped<AuthCheckHandler>(); services.AddScoped<StockCheckHandler>(); services.AddScoped<VoucherCheckHandler>();
        services.AddScoped<IOrderValidationPipeline, OrderValidationPipeline>();
        services.AddScoped<ExcelReportExporter>(); services.AddScoped<PdfReportExporter>();
        services.TryAddScoped<IVoucherEligibilityService, VoucherEligibilityService>();
        if (environment.IsDevelopment() && config.GetValue<bool>("Admin:UseDemoServices"))
        {
            services.AddSingleton<DemoOrderServices>();
            services.TryAddSingleton<IAdminOrderQueryService>(sp => sp.GetRequiredService<DemoOrderServices>());
            services.TryAddSingleton<IOrderLifecycleService>(sp => sp.GetRequiredService<DemoOrderServices>());
        }
        else
        {
            services.TryAddScoped<IAdminOrderQueryService, UnavailableOrderServices>();
            services.TryAddScoped<IOrderLifecycleService, UnavailableOrderServices>();
        }
        return services;
    }

    public static async Task SeedDevelopmentAdminAsync(this IServiceProvider provider, IConfiguration config, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment()) return;
        var email = config["Admin:Email"]?.Trim().ToLowerInvariant();
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        if (password.Length < 8) throw new InvalidOperationException("Admin:Password must contain at least 8 characters.");
        var db = provider.GetRequiredService<AppDbContext>();
        // Never silently promote an existing customer or reset an existing password.
        if (!await db.Set<AdminVoucher>().AnyAsync(v => v.Code == "WELCOME10"))
        {
            db.Add(new AdminVoucher { Code = "WELCOME10", DiscountType = "Percent", Value = 10,
                MinOrderValue = 500_000, UsageLimit = 100, ExpiryDate = DateTime.UtcNow.AddYears(1) });
            await db.SaveChangesAsync();
        }
        if (await db.Users.AnyAsync(u => u.Email == email)) return;
        var user = new User { FullName = "Quản trị viên", Email = email, Role = "Admin", PasswordHash = "" };
        user.PasswordHash = provider.GetRequiredService<IPasswordHasher<User>>().HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }
}
