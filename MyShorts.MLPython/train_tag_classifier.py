"""
MyShortsAI — Tag Classifier Training Script
Trains a model from feedback data exported from the API,
then exports to ONNX for deployment in the .NET inference engine.
"""

import json
import os
import numpy as np
import torch
import torch.nn as nn
from torch.utils.data import Dataset, DataLoader
from sklearn.preprocessing import MultiLabelBinarizer
from sklearn.model_selection import train_test_split

API_BASE = os.environ.get("MYSHORTSAI_API", "https://localhost:5001")
MODEL_OUTPUT_DIR = os.path.join(os.path.dirname(__file__), "..", "storage", "models")
DATA_DIR = os.path.join(os.path.dirname(__file__), "data")


# ── Feature Engineering ──────────────────────────────────────────

CATEGORY_LIST = [
    "comedy", "music", "gaming", "education", "fitness",
    "food", "travel", "tech", "beauty", "pets",
    "sports", "motivation", "asmr", "news", "diy"
]

FORMAT_FEATURES = ["duration_norm", "aspect_ratio", "resolution_norm", "filesize_norm"]


def extract_features(sample: dict) -> np.ndarray:
    """Convert a video metadata dict into a fixed-size feature vector."""
    features = []

    # Duration normalized (0-1 for 0-300s range)
    dur = sample.get("durationSeconds", 0)
    features.append(min(dur / 300.0, 1.0))

    # Aspect ratio
    w = sample.get("width", 1080)
    h = sample.get("height", 1920)
    features.append(w / max(h, 1))

    # Resolution normalized
    features.append(min(h / 2160.0, 1.0))

    # File size normalized (0-1 for 0-500MB range)
    size = sample.get("fileSizeBytes", 0)
    features.append(min(size / (500 * 1024 * 1024), 1.0))

    # Title length normalized
    title = sample.get("title", "")
    features.append(min(len(title) / 100.0, 1.0))

    # Has user tags
    tags = sample.get("tags", "")
    features.append(1.0 if tags else 0.0)

    # Keyword presence for each category
    text = f"{title} {tags}".lower()
    for cat in CATEGORY_LIST:
        features.append(1.0 if cat in text else 0.0)

    return np.array(features, dtype=np.float32)


# ── Dataset ──────────────────────────────────────────────────────

class TagDataset(Dataset):
    def __init__(self, features: np.ndarray, labels: np.ndarray):
        self.features = torch.FloatTensor(features)
        self.labels = torch.FloatTensor(labels)

    def __len__(self):
        return len(self.features)

    def __getitem__(self, idx):
        return self.features[idx], self.labels[idx]


# ── Model ────────────────────────────────────────────────────────

class TagClassifierNet(nn.Module):
    def __init__(self, input_dim: int, num_classes: int):
        super().__init__()
        self.net = nn.Sequential(
            nn.Linear(input_dim, 128),
            nn.ReLU(),
            nn.Dropout(0.3),
            nn.Linear(128, 64),
            nn.ReLU(),
            nn.Dropout(0.2),
            nn.Linear(64, num_classes),
            nn.Sigmoid()
        )

    def forward(self, x):
        return self.net(x)


# ── Training ─────────────────────────────────────────────────────

def load_training_data(path: str) -> tuple:
    """Load exported training data from JSON."""
    with open(path, "r") as f:
        data = json.load(f)

    samples = data.get("data", {}).get("tagSamples", [])
    if not samples:
        raise ValueError("No tag training samples found in export.")

    print(f"Loaded {len(samples)} training samples")
    return samples


def train(data_path: str, epochs: int = 50, lr: float = 0.001, batch_size: int = 32):
    """Full training pipeline."""
    samples = load_training_data(data_path)

    # Build features and labels
    all_features = []
    all_labels = []
    all_tag_names = set()

    for s in samples:
        corrected = s.get("correctedLabels", [])
        predicted = s.get("predictedLabels", [])
        target_tags = corrected if corrected else predicted
        all_tag_names.update(target_tags)

    mlb = MultiLabelBinarizer(classes=sorted(all_tag_names))

    for s in samples:
        feat = extract_features(s)
        all_features.append(feat)
        corrected = s.get("correctedLabels", [])
        predicted = s.get("predictedLabels", [])
        target_tags = corrected if corrected else predicted
        all_labels.append(target_tags)

    X = np.array(all_features)
    y = mlb.fit_transform(all_labels)

    print(f"Feature dim: {X.shape[1]}, Classes: {y.shape[1]}")
    print(f"Classes: {list(mlb.classes_)}")

    # Split
    X_train, X_val, y_train, y_val = train_test_split(X, y, test_size=0.2, random_state=42)

    train_ds = TagDataset(X_train, y_train)
    val_ds = TagDataset(X_val, y_val)
    train_dl = DataLoader(train_ds, batch_size=batch_size, shuffle=True)
    val_dl = DataLoader(val_ds, batch_size=batch_size)

    # Model
    model = TagClassifierNet(X.shape[1], y.shape[1])
    optimizer = torch.optim.Adam(model.parameters(), lr=lr)
    criterion = nn.BCELoss()

    best_val_loss = float("inf")

    for epoch in range(epochs):
        model.train()
        train_loss = 0
        for batch_x, batch_y in train_dl:
            optimizer.zero_grad()
            pred = model(batch_x)
            loss = criterion(pred, batch_y)
            loss.backward()
            optimizer.step()
            train_loss += loss.item()

        # Validation
        model.eval()
        val_loss = 0
        with torch.no_grad():
            for batch_x, batch_y in val_dl:
                pred = model(batch_x)
                val_loss += criterion(pred, batch_y).item()

        avg_train = train_loss / len(train_dl)
        avg_val = val_loss / max(len(val_dl), 1)

        if (epoch + 1) % 10 == 0:
            print(f"Epoch {epoch+1}/{epochs} — train_loss: {avg_train:.4f}, val_loss: {avg_val:.4f}")

        if avg_val < best_val_loss:
            best_val_loss = avg_val
            torch.save(model.state_dict(), os.path.join(MODEL_OUTPUT_DIR, "tag_classifier_best.pt"))

    # Export to ONNX
    os.makedirs(MODEL_OUTPUT_DIR, exist_ok=True)
    onnx_path = os.path.join(MODEL_OUTPUT_DIR, "tag_classifier_v2.onnx")
    dummy_input = torch.randn(1, X.shape[1])
    torch.onnx.export(
        model, dummy_input, onnx_path,
        input_names=["input"],
        output_names=["output"],
        dynamic_axes={"input": {0: "batch"}, "output": {0: "batch"}}
    )
    print(f"\nModel exported to: {onnx_path}")
    print(f"Best validation loss: {best_val_loss:.4f}")
    print(f"Register this model in the API to upgrade inference.")


if __name__ == "__main__":
    import sys
    data_file = sys.argv[1] if len(sys.argv) > 1 else os.path.join(DATA_DIR, "training_export.json")
    os.makedirs(DATA_DIR, exist_ok=True)

    if not os.path.exists(data_file):
        print(f"Training data not found at: {data_file}")
        print(f"Export from API: curl {API_BASE}/api/dashboard/training-data > {data_file}")
        sys.exit(1)

    train(data_file)
