using System.Threading.RateLimiting;
using BelgeDogrula.Core.Options;
using BelgeDogrula.Core.Services;
using BelgeDogrula.Web.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ValidationOptions>(
    builder.Configuration.GetSection(ValidationOptions.SectionName));

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 50 * 1024 * 1024;
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 50 * 1024 * 1024;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Çok fazla doğrulama isteği gönderdiniz. Lütfen bir dakika sonra tekrar deneyin." },
            cancellationToken: token);
    };
    options.AddPolicy("validate", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddControllersWithViews();

builder.Services.AddSingleton<GibPackageManager>();
builder.Services.AddSingleton<ITempWorkspaceFactory, TempWorkspaceFactory>();
builder.Services.AddScoped<EnvelopeExtractorService>();
builder.Services.AddScoped<XmlSchemaValidationService>();
builder.Services.AddScoped<SchematronValidationService>();
builder.Services.AddScoped<SignatureValidationService>();
builder.Services.AddScoped<HtmlPreviewService>();
builder.Services.AddScoped<DocumentValidationOrchestrator>();
builder.Services.AddHostedService<OrphanTempCleanupService>();

var app = builder.Build();

// Ensure GİB package is loaded at startup
_ = app.Services.GetRequiredService<GibPackageManager>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program;
