import json
import pandas as pd
import matplotlib.pyplot as plt
from datetime import datetime
import requests
import os

# === 주의: 이 스크립트는 선택사항입니다 ===
# Unity에서 Google Sheets로 직접 데이터가 전송되므로,
# Google Sheets에서 차트를 만드는 것을 권장합니다.
# 
# 이 스크립트는 로컬에서 데이터를 분석하고 싶을 때만 사용하세요.

print("⚠️  이 스크립트는 더 이상 사용되지 않습니다.")
print("   Google Sheets에서 직접 차트를 만드는 것을 권장합니다.")
print("   GOOGLE_SHEETS_SETUP.md 파일을 참고하세요.")
exit(0)

# === Load JSON data ===
# Assuming the data file is named stage_progression_data.json
# You'll need to export this from Firebase Realtime Database
with open("stage_progression_data.json", "r") as f:
    data = json.load(f)

entries = data.get("analytics", {}).get("stage_progress", {})

# --- Parse records ---
records = []
for event_id, val in entries.items():
    player_id = val.get("playerId", "Unknown")
    session_id = val.get("sessionId", "Unknown")
    stage = int(val.get("stage", 0))
    level = int(val.get("level", 0))
    total_rooms = int(val.get("totalRooms", 0))
    timestamp = val.get("timestamp", "")
    
    records.append({
        "playerId": player_id,
        "sessionId": session_id,
        "stage": stage,
        "level": level,
        "totalRooms": total_rooms,
        "timestamp": timestamp
    })

# --- Convert to DataFrame ---
df = pd.DataFrame(records)

if len(df) == 0:
    print("No stage progression data found!")
    exit(1)

# --- Calculate max stage/rooms reached per session ---
session_stats = df.groupby("sessionId").agg({
    "stage": "max",
    "totalRooms": "max"
}).reset_index()

session_stats.columns = ["sessionId", "maxStage", "maxRooms"]

# --- Compute averages ---
avg_stage = session_stats["maxStage"].mean()
avg_rooms = session_stats["maxRooms"].mean()

print("=== Stage/Room Progression Stats ===")
print(f"Total sessions: {len(session_stats)}")
print(f"Average max stage reached: {avg_stage:.2f}")
print(f"Average max rooms reached: {avg_rooms:.2f}")
print(f"Median max stage: {session_stats['maxStage'].median():.2f}")
print(f"Median max rooms: {session_stats['maxRooms'].median():.2f}")

# --- Visualization 1: Average Stage Reached ---
plt.figure(figsize=(12, 5))

plt.subplot(1, 2, 1)
plt.hist(session_stats["maxStage"], bins=20, color="steelblue", edgecolor="black", alpha=0.7)
plt.axvline(avg_stage, color="red", linestyle="--", linewidth=2, label=f"Average: {avg_stage:.2f}")
plt.title("Distribution of Max Stage Reached per Session")
plt.xlabel("Max Stage")
plt.ylabel("Number of Sessions")
plt.legend()
plt.grid(axis="y", linestyle="--", alpha=0.7)

plt.subplot(1, 2, 2)
plt.hist(session_stats["maxRooms"], bins=20, color="coral", edgecolor="black", alpha=0.7)
plt.axvline(avg_rooms, color="red", linestyle="--", linewidth=2, label=f"Average: {avg_rooms:.2f}")
plt.title("Distribution of Max Rooms Reached per Session")
plt.xlabel("Max Rooms")
plt.ylabel("Number of Sessions")
plt.legend()
plt.grid(axis="y", linestyle="--", alpha=0.7)

plt.tight_layout()
image_path = "stage_progression_analysis.png"
plt.savefig(image_path, dpi=300, bbox_inches="tight")
print("✅ Visualization saved as stage_progression_analysis.png")

# Upload to Google Drive
upload_image_to_drive(image_path, "stage_progression_analysis.png")

