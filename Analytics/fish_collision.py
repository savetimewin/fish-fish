import json
import pandas as pd
import matplotlib.pyplot as plt
import requests

def upload_image_to_drive(file_path, file_name):
    """Upload image to Google Drive automatically"""
    try:
        from upload_to_google_drive import upload_image_to_drive as upload_drive
        upload_drive(file_path, file_name, folder_id=None)
    except ImportError:
        print("⚠️  Google Drive upload module not found. Install: pip install google-api-python-client google-auth")
        print("   Image saved locally only")
    except Exception as e:
        print(f"⚠️  Error uploading to Google Drive: {e}")
        print("   Image saved locally only")

# === Load JSON data ===
# 주의: 이 스크립트는 선택사항입니다.
# Unity에서 Google Sheets로 직접 데이터가 전송되므로, 
# Google Sheets에서 차트를 만드는 것을 권장합니다.
# 
# 이 스크립트는 로컬에서 데이터를 분석하고 싶을 때만 사용하세요.

print("⚠️  이 스크립트는 더 이상 사용되지 않습니다.")
print("   Google Sheets에서 직접 차트를 만드는 것을 권장합니다.")
print("   GOOGLE_SHEETS_SETUP.md 파일을 참고하세요.")