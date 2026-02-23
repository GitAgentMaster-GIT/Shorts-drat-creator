$API = "http://localhost:5000"

Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  MyShortsAI - Quickstart Workflow" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

Write-Host "STEP 1: System Health Check" -ForegroundColor Yellow
Write-Host "-----------------------------------------"
try {
    $health = Invoke-RestMethod "$API/api/health" -Method Get
    Write-Host "  Overall:   $($health.overallStatus)" -ForegroundColor Green
    Write-Host "  Database:  $($health.database.status)" 
    Write-Host "  Storage:   $($health.storage.status)"
    Write-Host "  ML Engine: $($health.mlEngine.status)"
    Write-Host "  FFmpeg:    $($health.fFmpeg.status)"
    Write-Host "  Videos: $($health.databaseVideoCount) | Jobs: $($health.databaseJobCount) | Feedback: $($health.databaseFeedbackCount)"
} catch {
    Write-Host "  ERROR: Cannot reach API at $API" -ForegroundColor Red
    exit 1
}
Write-Host ""

Write-Host "STEP 2: Preview AI Analysis" -ForegroundColor Yellow
Write-Host "-----------------------------------------"
$body = '{"title":"Epic funny cat dance compilation","tags":"comedy,pets,dance,viral,cute","fileName":"funny_cats.mp4","durationSeconds":18,"width":1080,"height":1920,"fileSizeBytes":12000000}'
$preview = Invoke-RestMethod "$API/api/analysis/preview" -Method Post -Body $body -ContentType "application/json"
Write-Host "  Virality Score:   $([math]::Round($preview.viralityScore * 100, 1))%" -ForegroundColor Green
Write-Host "  Engagement Score: $([math]::Round($preview.engagementScore * 100, 1))%" -ForegroundColor Green
$safeLabel = "SAFE"
if (-not $preview.safety.isSafe) { $safeLabel = "FLAGGED" }
Write-Host "  Safety:           $safeLabel"
Write-Host "  Tags detected:    $($preview.tags.Count)"
foreach ($tag in $preview.tags) {
    $pct = [math]::Round($tag.confidence * 100)
    Write-Host "    [$($tag.category)] $($tag.name) - ${pct}% confidence" -ForegroundColor DarkCyan
}
Write-Host "  Highlights:       $($preview.suggestedHighlights.Count) segments"
Write-Host "  Inference time:   $([math]::Round($preview.inferenceTimeMs, 1))ms"
Write-Host ""

Write-Host "STEP 3: Dashboard Status" -ForegroundColor Yellow
Write-Host "-----------------------------------------"
$dashboard = Invoke-RestMethod "$API/api/dashboard" -Method Get
Write-Host "  Total Videos:     $($dashboard.totalVideos)"
Write-Host "  Total Feedback:   $($dashboard.totalFeedback)"
Write-Host "  Ready to retrain: $($dashboard.modelEvaluation.readyForRetraining)"
Write-Host "  Advice: $($dashboard.modelEvaluation.recommendedAction)" -ForegroundColor DarkGray
Write-Host ""

Write-Host "STEP 4: Active AI Models" -ForegroundColor Yellow
Write-Host "-----------------------------------------"
$models = Invoke-RestMethod "$API/api/dashboard/models" -Method Get
foreach ($m in $models) {
    $status = ""
    if ($m.isActive) { $status = "[ACTIVE]" }
    Write-Host "  $($m.name) v$($m.version) $status - Type: $($m.type)" -ForegroundColor Green
}
Write-Host ""

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  YOUR NEXT STEPS:" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "  1. Open Swagger UI:  $API" -ForegroundColor White
Write-Host "  2. Upload a video:   POST /api/videos/upload" -ForegroundColor White
Write-Host "  3. Batch import:     POST /api/batch/import-directory" -ForegroundColor White
Write-Host "  4. Check results:    GET  /api/videos/{id}" -ForegroundColor White
Write-Host "  5. Give AI feedback: POST /api/feedback" -ForegroundColor White
Write-Host "  6. Watch dashboard:  GET  /api/dashboard" -ForegroundColor White
Write-Host "  7. Export data:      GET  /api/dashboard/training-data" -ForegroundColor White
Write-Host "  8. Train new model:  python MyShorts.MLPython/train_tag_classifier.py" -ForegroundColor White
Write-Host ""
Write-Host "  The AI learns from EVERY piece of feedback you give it!" -ForegroundColor Green
Write-Host ""
