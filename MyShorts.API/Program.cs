using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyShorts.Data;
using MyShorts.Data.Repositories;
using MyShorts.ML.Interfaces;
using MyShorts.ML.Services;

var builder = WebApplication.CreateBuilder(args);

// ----- Database -----
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "..", "storage", "MyShortsAI.db");
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
builder.Services.AddDbContext<ShortsDbContext>(opts =>
    opts.UseSqlite($"Data Source={dbPath}"));

// ----- Repositories -----
builder.Services.AddScoped<VideoRepository>();
builder.Services.AddScoped<JobRepository>();
builder.Services.AddScoped<DerivativeRepository>();
builder.Services.AddScoped<LabelRepository>();
builder.Services.AddScoped<FeedbackRepository>();
builder.Services.AddScoped<ModelVersionRepository>();

// ----- ML Services -----
builder.Services.AddSingleton<IOnnxModelRunner, OnnxModelRunner>();
builder.Services.AddScoped<ITagPredictor, HeuristicTagPredictor>();
builder.Services.AddScoped<IViralityScorer, HeuristicViralityScorer>();
builder.Services.AddScoped<IHighlightDetector, HeuristicHighlightDetector>();
builder.Services.AddScoped<IContentSafetyChecker, HeuristicContentSafetyChecker>();
builder.Services.AddScoped<IVideoAnalyzer, VideoAnalyzer>();
builder.Services.AddScoped<FeedbackLearningService>();

// ----- CORS -----
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
              .WithExposedHeaders("Content-Disposition");
    });
});

// ----- API -----
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        opts.JsonSerializerOptions.WriteIndented = true;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "MyShortsAI API",
        Version = "v1",
        Description = "AI-powered short-form video analysis, feedback learning, and content generation platform. " +
                      "Upload videos, get AI-driven tags/virality scores/highlights, provide feedback to improve the models."
    });
});

// ----- Storage config -----
var storagePath = Path.Combine(builder.Environment.ContentRootPath, "..", "storage");
builder.Configuration["Storage:VideoPath"] = Path.Combine(storagePath, "videos");
builder.Configuration["Storage:ThumbnailPath"] = Path.Combine(storagePath, "thumbnails");
builder.Configuration["Storage:DerivativePath"] = Path.Combine(storagePath, "derivatives");
builder.Configuration["Storage:ModelPath"] = Path.Combine(storagePath, "models");

// Ensure storage directories exist
foreach (var dir in new[] { "videos", "thumbnails", "derivatives", "models" })
    Directory.CreateDirectory(Path.Combine(storagePath, dir));

var app = builder.Build();

// ----- Auto-migrate database -----
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShortsDbContext>();
    if (db.Database.IsRelational())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();
}

// ----- Global error handler -----
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        context.Response.ContentType = "application/json";
        var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        if (error != null)
        {
            var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(error.Error, "Unhandled exception");
            await context.Response.WriteAsJsonAsync(new
            {
                error = "An internal error occurred.",
                detail = app.Environment.IsDevelopment() ? error.Error.Message : null
            });
        }
    });
});

// ----- Middleware pipeline -----
app.UseCors("AllowAll");

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "MyShortsAI API v1");
    c.RoutePrefix = string.Empty; // Swagger at root
    c.DocumentTitle = "MyShortsAI — AI Video Intelligence Platform";
});

// Only enforce HTTPS redirect in production — avoids dev certificate warnings
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.MapControllers();

app.Run();

// Make Program visible to test projects
public partial class Program { }
