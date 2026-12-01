using System.Text;
using System.Security.Claims;
using ElectroShop.Api.Modules.Catalog;
using ElectroShop.Api.Modules.Admin;
using ElectroShop.Api.Modules.Checkout;
using ElectroShop.Api.Modules.ProductBuilder;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Modules.OrderTracking;
using ElectroShop.Api.Shared.Data;
using ElectroShop.Api.Shared.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
EnvironmentFile.Load(Path.Combine(builder.Environment.ContentRootPath, ".env"));
builder.Configuration.AddEnvironmentVariables();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Configure Jwt:Key before starting the API.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("Jwt:Key must be at least 32 bytes.");
}

var databasePath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "electroshop.db");
Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
        new ValidationProblemDetails(context.ModelState) {
            Status = 400, Title = "Dữ liệu không hợp lệ. Vui lòng kiểm tra các trường thông tin." }));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "ElectroShop API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập access token, không cần thêm tiền tố Bearer."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddMemoryCache();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? $"Data Source={databasePath}"));
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                if (!int.TryParse(id, out var userId)) { context.Fail("Invalid user."); return; }
                var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
                if (user is null || !user.IsActive || user.Role != context.Principal?.FindFirstValue(ClaimTypes.Role))
                    context.Fail("Account disabled or permissions changed. Please sign in again.");
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(options => options.AddPolicy("FrontendPolicy", policy =>
    policy.WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5173",
        "http://127.0.0.1:5173", "http://localhost:4173", "http://127.0.0.1:4173").AllowAnyHeader().AllowAnyMethod()
        .WithExposedHeaders("Content-Disposition")));

builder.Services.AddCatalogModule();
builder.Services.AddCheckoutModule(builder.Configuration);
builder.Services.AddOrderTrackingModule();
builder.Services.AddProductBuilderModule();
builder.Services.AddAdminModule(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("FrontendPolicy");
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Context.Response.Headers.CacheControl = "public,max-age=86400";
    }
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(dbContext);
    await scope.ServiceProvider.SeedDevelopmentAdminAsync(builder.Configuration, builder.Environment);
}

await app.RunAsync();

public partial class Program { }
