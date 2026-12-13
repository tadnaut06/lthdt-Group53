# BATTLE TANK — BẢO VỆ ĐẠI BÀNG HQ (MI4090 – K69)

Game bắn xe tăng 2D bảo vệ căn cứ theo 10 đợt tấn công (Wave Defense), phát triển bằng **Godot 4.7 (.NET 8.0 / C#)** theo kiến trúc 3 tầng tách biệt Core thuần C# khỏi Engine.

---

## 1. Cấu trúc giải pháp (`beta.sln`)
- `src/BattleTank.Core/` — **Lớp nghiệp vụ thuần C# (0% phụ thuộc Godot):**
  - `Entities/` (`PlayerCore`, `EnemyCore`, `BaseCore`, `BulletCore`, `CollisionDetector`)
  - `AI/` (`IAIStrategy`: `BaseHunterAI`, `PlayerChaserAI`, `FlankerAI`)
  - `Rules/` (`RuleEngine` — luật thắng/thua, tính điểm, chuyển trạng thái)
  - `Patterns/` (`ObjectPool<T>`, `Observer`, `Strategy`, `Template Method`)
  - `Infrastructure/` (`JsonSaveStorage`, `JsonConfigLoader`)
  - `Exceptions/` (`BattleTankException`, `SaveCorruptedException`, `InvalidLevelDataException`, `InvalidGameStateException`)
- `tests/BattleTank.Core.Tests/` — **Bộ kiểm thử tự động xUnit (18 Unit & Integration Tests + Fakes).**
- `Data/` — **Cấu hình ngoài & Lưu trữ JSON (đường dẫn tương đối):**
  - `Data/config.json` (thông số cân bằng HP, Speed, Damage, Score)
  - `Data/levels.json` (dữ liệu 10 Wave / 6 bản đồ)
  - `Data/saves/save_slot_1.json` & `Data/highscores.json`
- Thư mục gốc (`beta.csproj`) — **Tầng hiển thị & vật lý Godot 4.7** (`WaveManager.cs`, `WaveManager.UI.cs`, `PlayerTank.cs`, `EnemyTank.cs`, `BossTank.cs`, `AudioManager.cs`, ...).

---

## 2. Hướng dẫn Build, Test & Chạy (Clean-room)

### Yêu cầu
- **.NET 8.0 SDK** (hoặc mới hơn)
- **Godot 4.7+ (.NET)**

### Lệnh kiểm thử & biên dịch
```bash
# Chạy toàn bộ 18 Unit & Integration Tests (không cần mở Godot)
dotnet test tests/BattleTank.Core.Tests/BattleTank.Core.Tests.csproj

# Biên dịch toàn bộ Solution
dotnet build beta.sln
```

### Chạy Game
- Mở thư mục dự án bằng **Godot 4.7 (.NET)** và nhấn **F5** (hoặc chạy `godot --path .`).

---

## 3. Điều khiển & Chức năng
- **Player 1:** `W A S D` di chuyển | `Space` bắn | `E` bật Skill
- **Player 2 (Co-op):** `Mũi tên` di chuyển | `Enter` bắn | `/` bật Skill
- **Hệ thống:** `ESC` hoặc `P` để **Tạm dừng / Lưu Game / Tắt-Mở âm thanh** | `M` đổi chế độ ở màn kết thúc.
- **Chế độ chơi:** **Single Player** (Sniper hoặc Tanker) và **Co-op 2 người chơi**.
