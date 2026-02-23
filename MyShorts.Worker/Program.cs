using Microsoft.EntityFrameworkCore;
using MyShorts.Data;
using MyShorts.Data.Repositories;
using MyShorts.ML.Interfaces;
using MyShorts.ML.Services;
using MyShorts.Worker;
using MyShorts.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

// ----- Database -----
var dbPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "storage", "MyShortsAI.db");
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

// ----- Worker Services -----
builder.Services.AddScoped<FFmpegService>();
builder.Services.AddScoped<VideoProcessingPipeline>();
builder.Services.AddHostedService<Worker>();

// ----- Storage config -----
var storagePath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "storage");
builder.Configuration["Storage:VideoPath"] = Path.Combine(storagePath, "videos");
builder.Configuration["Storage:ThumbnailPath"] = Path.Combine(storagePath, "thumbnails");
builder.Configuration["Storage:DerivativePath"] = Path.Combine(storagePath, "derivatives");
builder.Configuration["Storage:ModelPath"] = Path.Combine(storagePath, "models");

var host = builder.Build();
host.Run();
