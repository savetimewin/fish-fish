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
# You'll need to export these from Firebase Realtime Database
with open("coin_collect_data.json", "r") as f:
    coin_data = json.load(f)

with open("session_data.json", "r") as f:
    session_data = json.load(f)

coin_entries = coin_data.get("analytics", {}).get("coin_collect", {})
session_start_entries = session_data.get("analytics", {}).get("session_start", {})
session_end_entries = session_data.get("analytics", {}).get("session_end", {})

# --- Parse coin collection records ---
coin_records = []
for event_id, val in coin_entries.items():
    player_id = val.get("playerId", "Unknown")
    session_id = val.get("sessionId", "Unknown")
    coin_value = int(val.get("coinValue", 0))
    total_coins = int(val.get("totalCoins", 0))
    timestamp = val.get("timestamp", "")
    
    coin_records.append({
        "playerId": player_id,
        "sessionId": session_id,
        "coinValue": coin_value,
        "totalCoins": total_coins,
        "timestamp": timestamp
    })

# --- Parse session start records ---
session_start_records = {}
for event_id, val in session_start_entries.items():
    session_id = val.get("sessionId", "Unknown")
    timestamp_str = val.get("timestamp", "")
    if session_id and timestamp_str:
        try:
            timestamp = datetime.fromisoformat(timestamp_str.replace("Z", "+00:00"))
            session_start_records[session_id] = timestamp
        except:
            pass

# --- Parse session end records ---
session_end_records = {}
for event_id, val in session_end_entries.items():
    session_id = val.get("sessionId", "Unknown")
    timestamp_str = val.get("timestamp", "")
    if session_id and timestamp_str:
        try:
            timestamp = datetime.fromisoformat(timestamp_str.replace("Z", "+00:00"))
            session_end_records[session_id] = timestamp
        except:
            pass

# --- Convert to DataFrame ---
coin_df = pd.DataFrame(coin_records)

if len(coin_df) == 0:
    print("No coin collection data found!")
    exit(1)

# --- Calculate total coins per session ---
session_coins = coin_df.groupby("sessionId").agg({
    "coinValue": "sum",
    "totalCoins": "max"
}).reset_index()

session_coins.columns = ["sessionId", "totalCoinsCollected", "maxCoins"]

# --- Calculate session duration ---
session_durations = []
coins_per_minute_list = []

for session_id in session_coins["sessionId"]:
    start_time = session_start_records.get(session_id)
    end_time = session_end_records.get(session_id)
    
    if start_time and end_time:
        duration_seconds = (end_time - start_time).total_seconds()
        duration_minutes = duration_seconds / 60.0
        
        # Get total coins for this session
        session_row = session_coins[session_coins["sessionId"] == session_id]
        if len(session_row) > 0:
            total_coins = session_row.iloc[0]["totalCoinsCollected"]
            cpm = total_coins / duration_minutes if duration_minutes > 0 else 0
            
            session_durations.append(duration_minutes)
            coins_per_minute_list.append(cpm)
        else:
            session_durations.append(None)
            coins_per_minute_list.append(None)
    else:
        session_durations.append(None)
        coins_per_minute_list.append(None)

session_coins["durationMinutes"] = session_durations
session_coins["coinsPerMinute"] = coins_per_minute_list

# --- Filter out sessions without duration data ---
valid_sessions = session_coins.dropna(subset=["durationMinutes", "coinsPerMinute"])

if len(valid_sessions) == 0:
    print("No valid session duration data found! Make sure session_start and session_end events are logged.")
    exit(1)

# --- Compute statistics ---
avg_cpm = valid_sessions["coinsPerMinute"].mean()
median_cpm = valid_sessions["coinsPerMinute"].median()
avg_duration = valid_sessions["durationMinutes"].mean()
avg_total_coins = valid_sessions["totalCoinsCollected"].mean()

print("=== Coins Per Minute Stats ===")
print(f"Total valid sessions: {len(valid_sessions)}")
print(f"Average session duration: {avg_duration:.2f} minutes")
print(f"Average total coins per session: {avg_total_coins:.2f}")
print(f"Average coins per minute: {avg_cpm:.2f}")
print(f"Median coins per minute: {median_cpm:.2f}")

# --- Visualization ---
plt.figure(figsize=(14, 5))

plt.subplot(1, 3, 1)
plt.hist(valid_sessions["coinsPerMinute"], bins=20, color="gold", edgecolor="black", alpha=0.7)
plt.axvline(avg_cpm, color="red", linestyle="--", linewidth=2, label=f"Average: {avg_cpm:.2f}")
plt.title("Distribution of Coins Per Minute")
plt.xlabel("Coins Per Minute")
plt.ylabel("Number of Sessions")
plt.legend()
plt.grid(axis="y", linestyle="--", alpha=0.7)

plt.subplot(1, 3, 2)
plt.scatter(valid_sessions["durationMinutes"], valid_sessions["coinsPerMinute"], 
            alpha=0.6, color="green", s=50)
plt.xlabel("Session Duration (minutes)")
plt.ylabel("Coins Per Minute")
plt.title("Coins Per Minute vs Session Duration")
plt.grid(True, linestyle="--", alpha=0.7)

plt.subplot(1, 3, 3)
plt.scatter(valid_sessions["totalCoinsCollected"], valid_sessions["coinsPerMinute"], 
            alpha=0.6, color="purple", s=50)
plt.xlabel("Total Coins Collected")
plt.ylabel("Coins Per Minute")
plt.title("Coins Per Minute vs Total Coins")
plt.grid(True, linestyle="--", alpha=0.7)

plt.tight_layout()
image_path = "coins_per_minute_analysis.png"
plt.savefig(image_path, dpi=300, bbox_inches="tight")
print("✅ Visualization saved as coins_per_minute_analysis.png")

# Upload to Google Drive
upload_image_to_drive(image_path, "coins_per_minute_analysis.png")

