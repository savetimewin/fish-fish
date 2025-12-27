import json
import matplotlib.pyplot as plt
import requests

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
with open("map_entry_data.json", "r") as f:
    data = json.load(f)

entries = data["analytics"]["map_entry"]

# === Count sessions ===
sessions = {}
sessions_with_entry = 0
for entry in entries.values():
    player_id = entry["playerId"]
    map_type = entry["mapType"]
    timestamp = entry["timestamp"]

    # Mark if player entered procedural room
    if map_type.lower() == "procedural_room":
        sessions_with_entry += 1

# === Compute stats ===
sessions_without_entry = len(entries) - sessions_with_entry
total_sessions = len(entries)

# Avoid divide-by-zero
ratio = (sessions_with_entry / total_sessions * 100) if total_sessions > 0 else 0

print("=== Procedural Map Entry Stats ===")
print(f"Total sessions: {total_sessions}")
print(f"Sessions entered procedural map: {sessions_with_entry}")
print(f"Sessions did not enter procedural map: {sessions_without_entry}")
print(f"Ratio: {ratio:.2f}%")

# === Plot pie chart ===
labels = ["Entered Procedural Map", "Did Not Enter Procedural Map"]
sizes = [sessions_with_entry, sessions_without_entry]
colors = ["#4CAF50", "#E74C3C"]

plt.figure(figsize=(6, 6))
plt.pie(sizes, labels=labels, colors=colors, autopct="%1.1f%%", startangle=140)
plt.title("Sessions Entering Procedural Map", fontsize=14)

# Save instead of showing (for headless systems)
image_path = "map_entry_ratio.png"
plt.savefig(image_path, dpi=300, bbox_inches="tight")
print("✅ Pie chart saved as map_entry_ratio.png")

# Upload to Google Drive
upload_image_to_drive(image_path, "map_entry_ratio.png")
