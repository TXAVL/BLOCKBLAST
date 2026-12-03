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

## Build APK bằng GitHub Actions (không cần cài Unity Editor)

Workflow `.github/workflows/android-apk.yml` chạy test rồi build APK mỗi khi push lên `main`, hoặc bấm **Run workflow** trong tab Actions.

**Chuẩn bị một lần** (Settings -> Secrets and variables -> Actions):

| Secret | Nội dung |
| --- | --- |
| `UNITY_LICENSE` | Toàn bộ nội dung file `.ulf` |
| `UNITY_EMAIL` | Email tài khoản Unity |
| `UNITY_PASSWORD` | Mật khẩu tài khoản Unity |

Lấy file `.ulf`: cài **Unity Hub** (không cần cài Editor), đăng nhập, vào **Preferences -> Licenses -> Add -> Get a free personal license**. Trên Windows file nằm ở `C:\ProgramData\Unity\Unity_lic.ulf`.

**Tải APK:** mở lượt chạy trong tab Actions, tải artifact `BlockBlast-apk`, giải nén.

**Keystore cố định (tùy chọn):** nếu không có, mỗi lượt build ký bằng một debug key khác nhau nên phải gỡ app cũ trước khi cài bản mới (mất tiến độ). Thêm 4 secret `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` để ký ổn định. Giữ bản sao keystore ở nơi an toàn và không commit vào repo.

Cách nhanh nhất: chạy `pwsh tools/setup-keystore.ps1`. Script tạo keystore (CN=TXA STUDIO) trong thư mục `.android-keys` của người dùng, hỏi mật khẩu rồi đặt đủ 4 secret.

APK từ CI chưa kèm Google Mobile Ads SDK nên quảng cáo chạy ở chế độ giả lập.

## Tích hợp Google AdMob SDK (An toàn trước khi lên CH Play)

- **Mặc định bật `UseTestAds = true`** trong `Assets/Scripts/Unity/AdMobConfig.cs` (dùng bộ Test App ID & Test Ad Unit ID chính thức của Google để tránh khóa tài khoản AdMob vì Invalid Traffic khi game chưa lên CH Play).
- **3 định dạng quảng cáo đã đấu nối sẵn**:
  - **Adaptive Bottom Banner**: Chừa sẵn dải đáy dưới khay khối để người chơi không chạm nhầm quảng cáo khi kéo khối.
  - **Interstitial**: Tự giới hạn tần suất (mỗi 2 ván, cooldown tối thiểu 60 giây).
  - **Rewarded (`REVIVE (WATCH AD)`)**: Xuất hiện trên màn hình Game Over (1 lần/ván), xem xong sẽ xóa vùng 4x4 giữa bảng và phát lại 3 khối mới để chơi tiếp.
- **Cách bật SDK AdMob thật trên máy Unity `6000.6.8f1`**:
  1. Trong Unity chọn **`BlockBlast -> AdMob -> 1. Download Official Google Mobile Ads SDK`**, tải file `.unitypackage` mới nhất và kéo thả import vào project.
  2. Script `AdMobSetup` sẽ tự phát hiện `GoogleMobileAds` và bật `#define ADMOB_SDK_INSTALLED` (hoặc bấm tay **`BlockBlast -> AdMob -> 2. Sync AdMob Define & Manifest App ID`**).
  3. Khi chuẩn bị phát hành lên CH Play: điền App ID + 3 Ad Unit ID thật của bạn vào `Assets/Scripts/Unity/AdMobConfig.cs`, đổi `UseTestAds = false`, rồi bấm **`BlockBlast -> AdMob -> 2. Sync AdMob Define & Manifest App ID`** trước khi build APK/AAB.

## Chạy Unit Test không cần Unity

```powershell
dotnet run --project Tests~/CoreTests/CoreTests.csproj
```
