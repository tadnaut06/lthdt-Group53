# KỊCH BẢN & TÀI LIỆU THIẾT KẾ GAME — BATTLE TANK

Tài liệu tổng hợp toàn bộ cơ chế, thông số, luồng màn hình và cấu trúc mã nguồn hiện tại của game để phục vụ thiết kế giao diện (UI/UX).

---

## 1. Tổng quan kỹ thuật & Khung hình
- **Engine:** Godot 4.7.2 (.NET 8.0 / C#), trình kết xuất GL Compatibility.
- **Kích thước khung nhìn và cửa sổ mặc định:** `800 x 800 px`, phóng theo bội số nguyên.
- **Kích thước bản đồ chiến đấu:** `32 x 32` ô, mỗi ô `16 x 16 px` → `512 x 512 px`.
- **Camera2D:** đặt tại tâm `(256, 256)`, `zoom = 1.3125` cho sân `672 x 672` trong cửa sổ `800 x 800`, chừa hai dải HUD cao 64 px.
- **Thể loại:** Bắn xe tăng 2D bảo vệ căn cứ theo từng đợt (Wave Defense), hỗ trợ **Single Player (1 người)** và **Co-op (2 người chung bàn phím)**.

---

## 2. Luồng giao diện & Màn hình (UI Flow)

```text
[MÀN HÌNH MỞ ĐẦU: BATTLE TANK]
  ├── ▶ PLAY ──► [CHỌN CHẾ ĐỘ]
  │                ├── 👤 SINGLE ──► [CHỌN XE TĂNG] (SNIPER / TANKER) ──► [VÀO TRẬN]
  │                ├── 👥 CO-OP  ──► [CHỌN VAI TRÒ] (P1 Sniper/P2 Tanker hoặc ngược lại) ──► [VÀO TRẬN]
  │                └── ← QUAY LẠI
  ├── ? HOW TO PLAY ──► [BẢNG HƯỚNG DẪN CHI TIẾT] ──► ← QUAY LẠI
  └── ✕ EXIT ──► Thoát game
```

### Các thành phần HUD trong trận (`WaveManager.UI.cs`)
1. **Dải trên sân (`_infoLabel`):** `WAVE: X/10 | QUÁI CÒN: Y | ĐẠI BÀNG: HP/10HP`
2. **Dòng thứ hai phía trên sân (`_bossHudBar`):** Thanh chữ máu Boss (`IRON CRAB: 60/60 HP`, chỉ hiện khi có Boss).
3. **Góc dưới trái (`_p1HudBox`):** Trạng thái P1 (`P1 (WASD) [Role]: HP/MaxHP | Nộ % / SKILL SẴN (E) / SKILL ĐANG BẬT! / CẦU CỨU / TỬ TRẬN`).
4. **Góc dưới phải (`_p2HudBox`):** Trạng thái P2 (ẩn khi chơi Single Player).
5. **Giữa màn hình (`_bannerPanel`):**
   - Nghỉ giữa wave (`Intermission`): đếm ngược `5s` (hoặc `10s` sau wave Boss), cảnh báo nếu wave kế tiếp có Boss.
   - Bắt đầu wave: hiện thông báo rồi mờ dần (`modulate:a`).
   - Kết thúc (`GAME OVER` / `CHIẾN THẮNG`): `[SPACE/ENTER: Chơi lại | M: Đổi chế độ]`.

---

## 3. Nhân vật người chơi (`PlayerTank.cs`)

### Phím điều khiển
| Người chơi | Di chuyển | Bắn | Kích hoạt Skill |
| :--- | :--- | :--- | :--- |
| **Player 1** | `W`, `A`, `S`, `D` | `Space` | `E` |
| **Player 2** | `↑`, `↓`, `←`, `→` | `Enter` | `/` |

### So sánh 2 vai trò (Role)
| Thuộc tính | 🎯 **SNIPER** | 🛡️ **TANKER** |
| :--- | :--- | :--- |
| **Máu tối đa (`MaxHp`)** | `3 HP` | `5 HP` |
| **Tốc độ (`Speed`)** | `95 px/s` | `78 px/s` |
| **Hồi chiêu bắn (`ShootCooldown`)** | `0.42s` | `0.55s` |
| **Kiểu đạn thường** | 1 viên tia sáng xanh trắng, tầm vô hạn, tốc độ `480 px/s`, **4 sát thương**, **phá được đạn địch** | 4 viên đạn chùm hình quạt (`±0.06`, `±0.18 rad`), tầm ngắn `135 px`, tốc độ `320 px/s`, `1` sát thương/viên |
| **Skill (100 Nộ)** | **Tia Laser Goku (3.0s):** quét xoay mượt **360°** (tốc độ xoay `5.5 rad/s`), di chuyển chậm (`0.55x`), gây `1` sát thương mỗi `0.10s` (`10 DPS`) xuyên mọi mục tiêu & phá hòm thính | **Khiên Bất Tử (5.0s):** tạo vòng khiên năng lượng xanh dương quanh xe, miễn nhiễm toàn bộ sát thương (`IsInvincible`) |

### Cơ chế Nộ & Hồi sinh
- **Nộ (`CurrentRage` 0 → 100):** hạ 1 lính thường `+25 Nộ`; bắn trúng Boss (tuỳ lượng sát thương).
- **Trạng thái Gục (`IsDowned` — chỉ ở Co-op):** khi `HP = 0`, xe chuyển xám, không di chuyển được trong `15s`. Đồng đội trong phạm vi `32 px` giúp tích lũy tiến độ cứu. Khi đủ 3 giây, người gục hồi sinh với 1 HP. Ra khỏi phạm vi làm tiến độ giảm 0,8 giây mỗi giây, tối thiểu về 0. Hết `15s` không ai cứu sẽ tử trận (`IsDead`).
- **Chế độ Single Player:** khi `HP = 0` sẽ tử trận ngay (`DiePermanently()`).

---

## 4. Căn cứ Đại Bàng (`EagleBase.cs`)
- Nằm tại tâm ô `(15, 28)` — toạ độ `(248, 456) px`.
- **Máu tối đa:** `10 HP`. Nếu Đại Bàng bị phá huỷ → **GAME OVER**.
- Được bao bọc bởi vòng gạch 2 lớp (`BaseGuard`).
- Sau mỗi wave thường: hồi `+1 HP` căn cứ và xây lại tối đa `8` ô gạch bị vỡ; bước vào wave Boss: hồi `+3 HP` căn cứ.

---

## 5. Kẻ địch & Boss

### Xe tăng địch thường (`EnemyTank.cs`)
- **Máu mặc định:** `4 HP` | **Tốc độ theo wave:** `38 + min(27, wave * 2.5)` px/s.
- **AI thông minh:**
  - Dùng `TestMove` kiểm tra 4 hướng thoáng trước khi rẽ, tránh đâm lại tường cũ và chống kẹt góc.
  - BaseHunter hướng về căn cứ, PlayerChaser theo người chơi gần nhất, Flanker nhắm lệch theo trục X để tiếp cận từ bên cạnh. Sentinel có vòng xanh, lùi khi cách người chơi dưới 72 đơn vị và hướng đến điểm giữa người chơi với căn cứ khi ở xa.
  - Tự bắn nhanh hơn khi phát hiện tường gạch chắn đường hoặc khi người chơi/Đại Bàng nằm thẳng hàng phía trước.

### Mini Boss — Wave 5: **IRON CRAB** (`IronCrab.cs`)
- **Máu:** `60 HP` (Single Player: `42 HP`) | **Tốc độ:** `47 px/s` (`×1.3` khi nổi giận).
- **Đổi hướng:** Sau mỗi 2,5–3,4 giây, giảm còn 1,9–2,6 giây khi máu còn 50% trở xuống. Va chạm có thể làm Boss đổi hướng sớm hơn.
- **Cơ chế giáp hướng:**
  - **Mặt trước:** giáp dày, chỉ nhận `1` sát thương (`ChipDamage`).
  - **Hai hông:** sát thương bình thường.
  - **Lưng:** nhận **x3 sát thương** (`RearMultiplier = 3`).
- **Tấn công:** bắn loạt 3 viên (5 viên khi nổi giận từ ngưỡng 50% HP) + gọi `1` lính tiếp viện (`speed = 50 px/s`).

### Final Boss — Wave 10: **EAGLE REAPER** (`EagleReaper.cs`)
- **Máu:** `160 HP` (Single Player: `112 HP`) | **Tốc độ:** `60 px/s` (tăng theo phase: `×1.0` / `×1.5` / `×2.0`).
- **3 Phase theo lượng máu:**
  - **Phase 1 (> 66% HP):** lượn quanh sân, bắn vòng tròn 10 viên đạn 360°.
  - **Phase 2 (33% – 66% HP):** bắn chùm 3 viên nhắm thẳng người chơi + định kỳ gọi `1` lính (`max 4` lính trên sân).
  - **Phase 3 (< 33% HP):** cuồng nộ, di chuyển nhanh gấp đôi, bắn đạn xoắn ốc 2 nòng đối xứng liên tục.

---

## 6. Lộ trình 10 Wave & 7 Bản đồ (`MapDesigner.cs` & `WaveManager.cs`)

| Wave | Tên Sân Đấu | Đặc điểm địa hình | Số lính (Co-op / Single) |
| :--- | :--- | :--- | :--- |
| **1 – 2** | [ĐỒNG BẰNG KHAI MẠC](Maps/map1.png) | Sân mở, các cụm gạch dày 2 ô, trụ thép và bụi cây che tầm nhìn | `8, 10` / `5, 6` |
| **3 – 4** | [MÊ CUNG GẠCH](Maps/map3.png) | Tường gạch so le xen trụ thép, nhiều ngã rẽ và hai lối vòng ngoài | `12, 14` / `8, 9` |
| **5** | [ĐẤU TRƯỜNG MINI BOSS](Maps/map5.png) | Giữa sân rộng cho Boss, hành lang gạch 2 bên để né đạn & vòng ra sau lưng Boss | `4` + **Iron Crab** / `2` + **Iron Crab** |
| **6 – 7** | [RỪNG VÀ SÔNG](Maps/map6.png) | Sông uốn khúc có ba lối qua rộng 3, 4 và 3 ô, xen các cụm cây | `18, 20` / `12, 13` |
| **8** | [PHÁO ĐÀI THÉP](Maps/map8.png) | Hai cánh thép nhiều lớp, cụm tường chữ U ở giữa và các lối vòng | `22` / `14` |
| **9** | [QUẦN ĐẢO](Maps/map9.png) | Các dải nước chia đường di chuyển | `24` / `16` |
| **10** | [ĐẤU TRƯỜNG FINAL BOSS](Maps/map10.png) | Hai góc thép, vòng bát giác đứt đoạn và tường gạch trước căn cứ | `5` + **Eagle Reaper** / `3` + **Eagle Reaper** |

### 4 loại ô địa hình (`tileset.png`)
- **Gạch (`brick`):** Chắn xe + đạn, có thể bắn vỡ từng ô.
- **Thép (`steel`):** Chắn xe + đạn, không thể phá.
- **Nước (`water`):** Chắn xe (layer 2), **đạn bay qua được**.
- **Cây (`tree`):** Không va chạm, làm mờ xe tăng (`alpha = 0.35`) khi đi vào để ẩn nấp.

---

## 7. Hệ thống Hòm Thính (`SupplyDrop.cs`)
- Đầu đợt, game hẹn sinh hòm sau 7–11 giây. Các lần tiếp theo cách nhau 11–15 giây.
- **Cách nhận:** Chờ hòm rơi bằng dù chạm đất → **bắn nổ hòm** → **lái xe chạm vào vật phẩm** (tồn tại `18s`, nhấp nháy trong `3s` cuối):
  1. **Xanh lá (`+`):** Hồi `+2 HP` (hoặc hồi sinh ngay nếu đang gục).
  2. **Xanh dương (`⚡`):** Cộng `+50 Nộ`.
  3. **Vàng (`☐`):** Hồi `+2 HP` Đại Bàng & xây lại `8` ô gạch bảo vệ.
  4. **Tím (`●`):** **Overdrive `6s`** — tăng `+25%` tốc độ chạy & giảm thời gian chờ bắn còn `0.6x`.

---

## 8. Cấu trúc tệp dự án
- **Cấu hình & Điều phối:** `project.godot`, `GameConfig.cs`, `WaveManager.cs`, `MapDesigner.cs`
- **Thực thể chơi:** `PlayerTank.cs` (`playertank.tscn`), `EnemyTank.cs` (`enemytank.tscn`), `Bullet.cs` (`bullet.tscn`), `EagleBase.cs` (`base.tscn`), `SupplyDrop.cs`
- **Boss:** `BossTank.cs`, `IronCrab.cs` (`miniboss.tscn`), `EagleReaper.cs` (`finalboss.tscn`)
- **Scene chính:** `main.tscn`

---
