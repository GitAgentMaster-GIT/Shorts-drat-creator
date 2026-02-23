# MyShortsAI — AI-Powered Short-Form Video Intelligence Platform

An enterprise-grade, cross-platform system that ingests unlimited short-form video data, learns from every piece of feedback you provide, and continuously improves its ability to analyze, tag, score, and generate optimized content.

---

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                        MyShortsAI Platform                      │
├─────────────┬──────────────┬──────────────┬─────────────────────┤
│ MyShorts.UI │ MyShorts.API │MyShorts.Worker│   MyShorts.ML       │
│  (MAUI App) │  (Web API)   │  (Background) │  (AI/ONNX Engine)  │
│             │              │              │                     │
│ • Upload    │ • REST API   │ • Job Queue  │ • Tag Prediction    │
│ • Preview   │ • Batch Ops  │ • FFmpeg     │ • Virality Scoring  │
│ • Feedback  │ • Dashboard  │ • Pipeline   │ • Highlight Detect  │
│ • Analytics │ • Health     │ • Transcode  │ • Safety Checks     │
│             │              │              │ • ONNX Runtime      │
├─────────────┴──────────────┴──────────────┴─────────────────────┤
│                       MyShorts.Data                             │
│              EF Core + SQLite (→ PostgreSQL/SQL Server)         │
│     Video │ Job │ Derivative │ Label │ Feedback │ ModelVersion  │
└─────────────────────────────────────────────────────────────────┘
```

## Projects

| Project | Type | Purpose |
|---------|------|---------|
| **MyShorts.Data** | Class Library | EF Core entities, DbContext, repositories, migrations |
| **MyShorts.ML** | Class Library | AI inference engine, ONNX runtime, heuristic analyzers, feedback learning |
| **MyShorts.API** | ASP.NET Core Web API | REST endpoints for upload, analysis, feedback, dashboard |
| **MyShorts.Worker** | Worker Service | Background job processor, FFmpeg integration, video pipeline |
| **MyShorts.Tests** | xUnit Test Project | 36 comprehensive tests covering data, ML, and integration |

## Quick Start

### Prerequisites
- .NET 8.0 SDK
- FFmpeg (optional — system works without it, but video processing is enhanced with it)

### Run the API
```bash
cd MyShorts.API
dotnet run
```
The API starts at `https://localhost:5001` with Swagger UI at the root.

### Run the Worker (separate terminal)
```bash
cd MyShorts.Worker
dotnet run
```
The worker polls for pending jobs and processes them automatically.

### Run Tests
```bash
dotnet test MyShortsAI.slnx
```

## API Endpoints

### Videos
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/videos/upload` | Upload a video (multipart form) |
| `GET` | `/api/videos` | List all videos (paginated) |
| `GET` | `/api/videos/{id}` | Get video details + labels + derivatives |
| `DELETE` | `/api/videos/{id}` | Delete a video and all data |
| `POST` | `/api/videos/{id}/reprocess` | Re-queue with latest AI models |

### Batch Operations
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/batch/upload` | Upload multiple videos at once |
| `POST` | `/api/batch/import-directory` | Import all videos from a local directory |

### Analysis
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/analysis/{videoId}` | Run AI analysis on demand |
| `GET` | `/api/analysis/{videoId}/labels` | Get existing AI labels |
| `POST` | `/api/analysis/preview` | Preview analysis without uploading |

### Feedback (AI Learning)
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/feedback` | Submit feedback to train the AI |
| `GET` | `/api/feedback/video/{videoId}` | Get feedback for a video |
| `GET` | `/api/feedback/recent` | Get recent feedback entries |

### Dashboard & Models
| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/api/dashboard` | System stats, model evaluation, tag distribution |
| `GET` | `/api/dashboard/models` | List all AI model versions |
| `POST` | `/api/dashboard/models/{id}/activate` | Activate a model version |
| `GET` | `/api/dashboard/training-data` | Export training dataset |

### Health
| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/api/health` | Full system health check |

## How the AI Learns

1. **Upload videos** — single or batch (unlimited quantity)
2. **Automatic analysis** — the Worker processes each video through the ML pipeline
3. **Review results** — tags, virality score, engagement score, highlight segments
4. **Provide feedback** — accept/reject predictions, correct tags, rate quality
5. **AI improves** — feedback accumulates; export training data for model retraining
6. **Deploy upgraded models** — register new ONNX models; activate with one API call
7. **Repeat** — the system gets smarter with every video and every correction

## Feeding Training Data

### Single Upload (curl)
```bash
curl -X POST https://localhost:5001/api/videos/upload \
  -F "file=@myvideo.mp4" \
  -F "title=Epic Dance Compilation" \
  -F "tags=dance,music,viral"
```

### Batch Upload (curl)
```bash
curl -X POST https://localhost:5001/api/batch/upload \
  -F "files=@video1.mp4" \
  -F "files=@video2.mp4" \
  -F "files=@video3.mp4" \
  -F "tags=training-data"
```

### Bulk Directory Import
```bash
curl -X POST https://localhost:5001/api/batch/import-directory \
  -H "Content-Type: application/json" \
  -d '{"directoryPath": "C:/MyVideoCollection", "tags": "bulk-import", "copyFiles": true}'
```

### Submit Feedback
```bash
curl -X POST https://localhost:5001/api/feedback \
  -H "Content-Type: application/json" \
  -d '{
    "videoId": "VIDEO_GUID_HERE",
    "type": "TagAccuracy",
    "accepted": false,
    "userRating": 2.5,
    "comment": "Tags were wrong, this is a cooking video",
    "correctedTags": ["cooking", "recipe", "food"]
  }'
```

## Docker Deployment

```bash
docker-compose up -d
```

This starts both the API (port 8080) and Worker with shared storage.

## Upgrading the AI

### Using ONNX Models
1. Train your model (PyTorch/TensorFlow) and export to ONNX format
2. Place the `.onnx` file in `storage/models/`
3. Register it via the API or implement a custom `ITagPredictor`/`IViralityScorer`
4. The system seamlessly switches from heuristic mode to neural inference

### Connecting External AI Services
- Implement `ITagPredictor`, `IViralityScorer`, or `IVideoAnalyzer` interfaces
- Call any external API (OpenAI, Hugging Face, custom FastAPI service)
- Register in DI container — zero code changes elsewhere

## Technology Stack

- **.NET 8.0** — API, Worker, Data, ML
- **EF Core + SQLite** — Database (swap to PostgreSQL/SQL Server for production)
- **ONNX Runtime** — Neural network inference in .NET
- **FFmpeg** — Video processing, thumbnails, keyframes, clips
- **Docker** — Containerized deployment
- **GitHub Actions** — CI/CD pipeline
- **xUnit** — 36 automated tests

## License

MIT
