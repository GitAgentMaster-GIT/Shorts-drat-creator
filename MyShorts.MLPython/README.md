# MyShorts.MLPython — Model Training Experiments

This directory contains Python scripts for training custom AI models
that can be exported to ONNX and plugged into the MyShortsAI .NET platform.

## Setup

```bash
cd MyShorts.MLPython
python -m venv .venv
source .venv/bin/activate   # Linux/Mac
.venv\Scripts\activate      # Windows
pip install -r requirements.txt
```

## Training Flow

1. Export training data from the API: `GET /api/dashboard/training-data`
2. Save to `data/training_export.json`
3. Run training: `python train_tag_classifier.py`
4. Model exports to `../storage/models/tag_classifier_v2.onnx`
5. Register in the API: `POST /api/dashboard/models/{id}/activate`

## Scripts

| Script | Purpose |
|--------|---------|
| `train_tag_classifier.py` | Train tag prediction model from feedback data |
| `export_onnx.py` | Export PyTorch model to ONNX format |
