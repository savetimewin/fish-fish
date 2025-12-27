"""
Firebase Realtime Database에서 데이터를 자동으로 가져와서 JSON 파일로 저장하는 스크립트
"""
import json
import requests
from datetime import datetime

# Firebase Realtime Database URL
FIREBASE_URL = "https://behind-the-scenes-f1a6a-default-rtdb.firebaseio.com/analytics"

# 가져올 데이터 키 목록
DATA_KEYS = [
    "map_enter",
    "map_exit", 
    "fish_collide",
    "coin_collect",
    "stage_progress",
    "session_start",
    "session_end"
]

def fetch_firebase_data(key):
    """Firebase에서 특정 키의 데이터를 가져옵니다"""
    url = f"{FIREBASE_URL}/{key}.json"
    try:
        response = requests.get(url)
        response.raise_for_status()
        return response.json()
    except requests.exceptions.RequestException as e:
        print(f"Error fetching {key}: {e}")
        return None

def save_data_to_file(data, filename):
    """데이터를 JSON 파일로 저장합니다"""
    output = {
        "analytics": data,
        "exported_at": datetime.utcnow().isoformat() + "Z"
    }
    
    with open(filename, "w", encoding="utf-8") as f:
        json.dump(output, f, indent=2, ensure_ascii=False)
    print(f"✅ Saved to {filename}")

def main():
    print("=== Fetching data from Firebase ===\n")
    
    all_data = {}
    
    for key in DATA_KEYS:
        print(f"Fetching {key}...")
        data = fetch_firebase_data(key)
        if data:
            all_data[key] = data
            print(f"  ✓ Got {len(data) if data else 0} records")
        else:
            print(f"  ✗ Failed to fetch {key}")
    
    # 전체 데이터를 하나의 파일로 저장
    if all_data:
        save_data_to_file(all_data, "firebase_analytics_export.json")
        print(f"\n✅ Total {len(all_data)} data types exported")
    
    # 개별 파일로도 저장 (기존 스크립트 호환성)
    if "coin_collect" in all_data:
        save_data_to_file({"coin_collect": all_data["coin_collect"]}, "coin_collect_data.json")
    
    if "stage_progress" in all_data:
        save_data_to_file({"stage_progress": all_data["stage_progress"]}, "stage_progression_data.json")
    
    session_data = {}
    if "session_start" in all_data:
        session_data["session_start"] = all_data["session_start"]
    if "session_end" in all_data:
        session_data["session_end"] = all_data["session_end"]
    if session_data:
        save_data_to_file(session_data, "session_data.json")
    
    if "map_enter" in all_data:
        save_data_to_file({"map_entry": all_data["map_enter"]}, "map_entry_data.json")
    
    if "fish_collide" in all_data:
        save_data_to_file({"fish_collision": all_data["fish_collide"]}, "fish_collision_data.json")

if __name__ == "__main__":
    main()

