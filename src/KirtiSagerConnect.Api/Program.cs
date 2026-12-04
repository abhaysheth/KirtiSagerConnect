using System.Text.Json.Serialization;
using KirtiSagerConnect.Api.Middleware;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        if(CommunityProblemMiddleware.Applies(context.HttpContext.Request.Path)) {
            var problem=new ValidationProblemDetails(context.ModelState){Status=400,Title="One or more fields are invalid.",Type="about:blank",Instance=context.HttpContext.Request.Path};
            problem.Extensions["code"]="VALIDATION_ERROR";
            return new BadRequestObjectResult(problem){ContentTypes={"application/problem+json"}};
        }
        var details = context.ModelState
            .Where(kvp => kvp.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => char.ToLowerInvariant(kvp.Key[0]) + kvp.Key[1..],
                kvp => kvp.Value!.Errors.First().ErrorMessage);

        var error = new ErrorResponse
        {
            Error = "VALIDATION_ERROR",
            Message = "One or more fields are invalid.",
            Details = details
        };

        return new BadRequestObjectResult(error);
    };
});

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection.")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DirectoryService>();
builder.Services.AddScoped<MarketplaceService>();
builder.Services.AddScoped<CommunityService>();
builder.Services.AddScoped<PublisherPermissionService>();
builder.Services.AddScoped<NoticeService>();
builder.Services.AddScoped<ActivityLocks>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<CarpoolService>();
builder.Services.AddScoped<ActivityReportService>();
builder.Services.AddScoped<ActivityImageService>();
builder.Services.AddScoped<CommunityImageService>();
builder.Services.AddScoped<PrivateImageCleanup>();
builder.Services.AddScoped<MarketplaceImageService>();
builder.Services.AddSingleton<IFileStorageService, LocalFileStorageService>();
builder.Services.AddHostedService<KirtiSagerConnect.Api.Services.MarketplaceCleanup>();
if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Sms:UseDevelopmentSender"))
{
    builder.Services.AddScoped<ISmsService, DevelopmentSmsService>();
}
else
{
    builder.Services.AddHttpClient<ISmsService, AndroidSmsService>(client => client.Timeout = TimeSpan.FromSeconds(10))
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
}
builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IAuthService, AuthService>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200", "https://localhost:4200" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CommunityProblemMiddleware>();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    if (context.Request.Path.StartsWithSegments("/api"))
        context.Response.Headers.CacheControl = "no-store";
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors("FrontendCors");
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
