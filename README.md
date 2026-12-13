# BATTLE TANK — BẢO VỆ ĐẠI BÀNG HQ

Game bắn xe tăng 2D theo 10 đợt tấn công (Wave Defense), viết bằng **Godot 4.7 (.NET 8.0 / C#)**.
Mã nguồn tách làm 3 tầng: lõi nghiệp vụ thuần C#, tầng kiểm thử và tầng hiển thị Godot.

Đồ án môn **Lập trình hướng đối tượng — Lớp MI4090 (K69), Nhóm 53**.

---

## Tải về và chơi ngay (không cần cài gì)

Link tải: **https://github.com/tadnaut06/lthdt-Group53/releases**

1. Mở link trên, chọn bản mới nhất.
2. Tải file **`BattleTank_Win64.zip`** (khoảng 73 MB).
3. Giải nén, bạn được thư mục `BattleTank`.
4. Giữ nguyên cả thư mục, chạy **`BattleTank.exe`** trong đó.

Lưu ý:

- Chỉ cần **Windows 10/11 64-bit**. Không cần cài Godot, không cần cài .NET.
- Nếu Windows hiện "Windows protected your PC": bấm **More info** → **Run anyway**. File chưa có chữ ký số nên Windows hay cảnh báo.
- Đừng tách riêng file `.exe`. Game cần hai thư mục `data_BattleTank_windows_x86_64` và `Data` đi kèm.
- File lưu game và điểm cao nằm trong `Data/saves/` và `Data/highscores.json`.

---

## 1. Cấu trúc thư mục

```text
.
├── BattleTank.sln              # Solution (mở bằng Visual Studio / Rider)
├── BattleTank.csproj           # Dự án Godot (tầng hiển thị)
├── project.godot               # Cấu hình Godot
│
├── scripts/                    # C# chạy trong Godot
│   ├── WaveManager.cs           # Điều phối wave, điểm, trạng thái game
│   ├── WaveManager.UI.cs        # Menu, HUD, màn hình kết thúc
│   ├── PlayerTank.cs           # Xe người chơi (Sniper / Tanker)
│   ├── EnemyTank.cs            # Xe địch + AI
│   ├── BossTank.cs             # Lớp cơ sở cho boss
│   ├── IronCrab.cs             # Mini boss (wave 5)
│   ├── EagleReaper.cs          # Final boss (wave 10)
│   ├── EagleBase.cs            # Căn cứ Đại Bàng
│   ├── Bullet.cs               # Đạn
│   ├── SupplyDrop.cs           # Hòm tiếp tế
│   ├── MapDesigner.cs          # Sinh bản đồ theo wave
│   ├── GameConfig.cs           # Nạp cấu hình JSON
│   └── AudioManager.cs         # Âm thanh
│
├── scenes/                     # Scene Godot (.tscn)
├── assets/                     # Hình ảnh, icon
├── Data/                       # config.json, levels.json (dữ liệu ngoài)
│
├── src/BattleTank.Core/        # Lõi nghiệp vụ thuần C# (không phụ thuộc Godot)
│   ├── Entities/                # PlayerCore, EnemyCore, BaseCore, BulletCore, CollisionDetector
│   ├── AI/                      # IAIStrategy: BaseHunterAI, PlayerChaserAI, FlankerAI
│   ├── Rules/                   # RuleEngine: luật thắng/thua, tính điểm
│   ├── Patterns/                # ObjectPool<T> (mẫu thiết kế)
│   ├── Infrastructure/          # JsonSaveStorage, JsonConfigLoader
│   ├── Models/                  # DataModels, GameEnums
│   ├── Interfaces/              # Hợp đồng giữa các tầng
│   └── Exceptions/              # Ngoại lệ riêng của game
│
├── tests/BattleTank.Core.Tests/ # xUnit: unit test + integration test
└── docs/                        # Tài liệu thiết kế và slide báo cáo
```

---

## 2. Yêu cầu

- **.NET 8.0 SDK** trở lên
- **Godot 4.7 (.NET)** trở lên để mở mã nguồn (đã chạy thử với 4.7.2 và 4.8)

---

## 3. Biên dịch và kiểm thử

```bash
# Chạy toàn bộ unit + integration test (không cần mở Godot)
dotnet test tests/BattleTank.Core.Tests/BattleTank.Core.Tests.csproj

# Biên dịch toàn bộ solution
dotnet build BattleTank.sln
```

## 4. Chạy game

### Cách 1: chơi ngay, không cần cài Godot

Xem mục **[Tải về và chơi ngay](#tải-về-và-chơi-ngay-không-cần-cài-gì)** ở đầu file.

### Cách 2: chạy từ mã nguồn

Mở thư mục dự án bằng **Godot 4.7 (.NET)** trở lên rồi nhấn **F5**, hoặc chạy:

```bash
godot --path .
```

---

## 5. Điều khiển

| | Di chuyển | Bắn | Skill |
| :--- | :--- | :--- | :--- |
| **Player 1** | `W` `A` `S` `D` | `Space` | `E` |
| **Player 2** (Co-op) | Phím mũi tên | `Enter` | `/` |

- `ESC` hoặc `P`: tạm dừng, lưu game, bật/tắt âm thanh.
- `M`: đổi chế độ ở màn hình kết thúc.
- Chế độ chơi: **Single Player** (Sniper hoặc Tanker) và **Co-op 2 người**.

---

## 6. Tài liệu

- [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md) — cơ chế, thông số, luồng màn hình.
- `docs/*.pptx` — slide phân công công việc và báo cáo.
