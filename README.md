# BLOCKBLAST — NEON VIP EDITION (Unity 6000.6.8f1 — Android API 26+)

Phiên bản **NEON VIP** của game xếp khối 8x8 chạy mượt trên Android (Min SDK 26 / Android 8.0+), tích hợp **Classic Endless**, **Adventure 20 màn chơi**, **Âm thanh Synth**, **Rung Haptic**, **Giọng máy đọc câu khen (Android TTS)**, **Hiệu ứng vỡ khối + rung màn hình** và **3 giao diện Neon**.

## Tính năng nổi bật

- **2 chế độ chơi**:
  - **Adventure (20 màn chơi)**: Bố cục 8x8 dựng sẵn theo từng màn với 3 kiểu mục tiêu: thu thập **Gem** (`CollectGems`), đạt mốc điểm (`ScoreTarget`), phá đủ số dòng (`ClearLines`). Tự động lưu tiến độ mở khóa màn.
  - **Classic Endless**: Bảng trống 8x8 chơi vô tận, lưu High Score.
- **Hiệu ứng VIP**:
  - Mảnh vỡ bay vật lý (shatter shards) khi phá dòng/cột + điểm bay `+SCORE` ngay vị trí ăn.
  - Rung nhẹ bảng (`Screen Shake`) tỉ lệ theo độ lớn combo.
  - Popup khen thưởng cỡ lớn giữa màn hình: `GREAT!`, `EXCELLENT!`, `UNBELIEVABLE!`, `NEON OVERDRIVE!`, `PERFECT CLEAR!`, `STAGE CLEAR!`.
- **Âm thanh & Giọng máy (không cần file MP3 ngoài)**:
  - `ProceduralAudioService`: Tự tổng hợp SFX (nhấc khối, đặt khối, ăn dòng tăng tông theo combo, nhặt Gem, thắng/thua) và nhạc nền Neon Ambient loop.
  - `VoiceAnnouncerService`: Gọi trực tiếp **Android TextToSpeech** để đọc to `Great!`, `Excellent!`, `Unbelievable!`, `Perfect clear!`, `Stage clear!`.
- **Rung Haptic Android API 26+ (`HapticService`)**:
  - Dùng `android.os.VibrationEffect.createOneShot` với cường độ khác nhau cho nhấc khối, đặt khối, phá dòng/combo và thắng màn.
- **Menu Cài Đặt (`SET`)**:
  - Bật/tắt riêng: `SFX`, `MUSIC`, `VOICE`, `HAPTICS`, `SHAKE`.
  - Đổi 3 giao diện ngay lập tức: **NEON CYBER**, **SYNTHWAVE**, **MATRIX**.
  - Nút **Reset Progress** xác nhận 2 chạm.

## Cấu trúc thư mục

- `Assets/Scripts/Core/` — Logic game thuần C# 9.0 (không phụ thuộc `UnityEngine`, có unit test chạy độc lập).
- `Assets/Scripts/Unity/` — UI Canvas tự dựng, cảm ứng kéo thả nâng khỏi ngón tay, âm thanh, haptic, TTS, hiệu ứng và cài đặt.
- `Assets/Plugins/Android/BlockBlastPermissions.androidlib/` — Manifest merge khai báo quyền `VIBRATE` và `<queries>` cho `TTS_SERVICE` trên Android 11+ (không xung đột Activity của Unity 6).
- `Assets/Editor/AndroidProjectSetup.cs` — Tự tạo `Assets/Scenes/Main.unity`, cấu hình Android (API 26, IL2CPP, ARM64, Portrait) và menu build APK 1 chạm.
- `Tests~/CoreTests/` — Bộ unit test thuần .NET (zero-dependency, C# 9.0) cho lớp `Core`.

## Cách mở trên máy có Unity Hub và Build APK

1. Clone hoặc copy thư mục `BLOCKBLAST` sang máy có **Unity Hub** đã cài **Unity `6000.6.8f1`** (kèm module **Android Build Support**: SDK, NDK, OpenJDK).
2. Mở Unity Hub -> **Add -> Add project from disk** -> chọn thư mục `BLOCKBLAST`.
3. Mở project bằng Unity `6000.6.8f1` (`AndroidProjectSetup` sẽ tự tạo `Main.unity` và cấu hình Android).
4. Nhấn **Play** để test trong Editor, hoặc chọn menu **`BlockBlast -> 2. Build Android APK`** -> file đầu ra tại `Builds/Android/BlockBlast.apk`.

## Chạy Unit Test không cần Unity

```powershell
dotnet run --project Tests~/CoreTests/CoreTests.csproj
```
