# KỊCH BẢN & TÀI LIỆU THIẾT KẾ GAME — BATTLE TANK

Tài liệu tổng hợp toàn bộ cơ chế, thông số, luồng màn hình và cấu trúc mã nguồn hiện tại của game để phục vụ thiết kế giao diện (UI/UX).

---

## 1. Tổng quan kỹ thuật & Khung hình
- **Engine:** Godot 4.7 (.NET 8.0 / C#), trình kết xuất GL Compatibility.
- **Kích thước khung nhìn (Viewport):** `800 x 800 px` (phóng to nguyên 2x lên cửa sổ `1600 x 1600 px`).
- **Kích thước bản đồ chiến đấu:** `32 x 32` ô, mỗi ô `16 x 16 px` → `512 x 512 px`.
- **Camera2D:** đặt tại tâm `(256, 256)`, `zoom = 1.5625` để khớp vừa khung `800 x 800`.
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

### Các thành phần HUD trong trận (`WaveManager.cs`)
1. **Góc trên trái (`_infoLabel`):** `WAVE: X/10 | QUÁI CÒN: Y | ĐẠI BÀNG: HP/10HP`
2. **Dưới góc trên trái (`_bossLabel`):** Thanh chữ máu Boss (`IRON CRAB: 60/60 HP`, chỉ hiện khi có Boss).
3. **Góc dưới trái (`_p1Label`):** Trạng thái P1 (`P1 (WASD) [Role]: HP/MaxHP | Nộ % / SKILL SẴN (E) / SKILL ĐANG BẬT! / CẦU CỨU / TỬ TRẬN`).
4. **Góc dưới phải (`_p2Label`):** Trạng thái P2 (ẩn khi chơi Single Player).
5. **Giữa màn hình (`_bannerLabel`):**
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
- **Trạng thái Gục (`IsDowned` — chỉ ở Co-op):** khi `HP = 0`, xe chuyển xám, không di chuyển được trong `15s`. Đồng đội đứng trong phạm vi `32 px` liên tục `3.0s` sẽ hồi sinh với `HP` đầy. Hết `15s` không ai cứu sẽ tử trận (`IsDead`).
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
  - Tự chọn mục tiêu là người chơi gần nhất (trong `200 px`) hoặc căn cứ Đại Bàng.
  - Tự bắn nhanh hơn khi phát hiện tường gạch chắn đường hoặc khi người chơi/Đại Bàng nằm thẳng hàng phía trước.

### Mini Boss — Wave 5: **IRON CRAB** (`IronCrab.cs`)
- **Máu:** `60 HP` (Single Player: `42 HP`) | **Tốc độ:** `42 px/s` (`×1.3` khi nổi giận).
- **Cơ chế giáp hướng:**
  - **Mặt trước:** giáp dày, chỉ nhận `1` sát thương (`ChipDamage`).
  - **Hai hông:** sát thương bình thường.
  - **Lưng:** nhận **x3 sát thương** (`RearMultiplier = 3`).
- **Tấn công:** bắn loạt 3 viên (5 viên khi nổi giận dưới 50% HP) + gọi `1` lính tiếp viện (`speed = 50 px/s`).

### Final Boss — Wave 10: **EAGLE REAPER** (`EagleReaper.cs`)
- **Máu:** `160 HP` (Single Player: `112 HP`) | **Tốc độ:** `60 px/s` (tăng theo phase: `×1.0` / `×1.5` / `×2.0`).
- **3 Phase theo lượng máu:**
  - **Phase 1 (> 66% HP):** lượn quanh sân, bắn vòng tròn 10 viên đạn 360°.
  - **Phase 2 (33% – 66% HP):** bắn chùm 3 viên nhắm thẳng người chơi + định kỳ gọi `1` lính (`max 4` lính trên sân).
  - **Phase 3 (< 33% HP):** cuồng nộ, di chuyển nhanh gấp đôi, bắn đạn xoắn ốc 2 nòng đối xứng liên tục.

---

## 6. Lộ trình 10 Wave & 6 Bản đồ (`MapDesigner.cs` & `WaveManager.cs`)

| Wave | Tên Sân Đấu | Đặc điểm địa hình | Số lính (Co-op / Single) |
| :--- | :--- | :--- | :--- |
| **1 – 2** | **ĐỒNG BẰNG KHAI MẠC** | Sân mở, các cụm gạch dày 2 ô, trụ thép và bụi cây che tầm nhìn | `8, 10` / `5, 6` |
| **3 – 4** | **MÊ CUNG GẠCH** | Các dãy tường gạch so le dày 2 ô, hành lang rộng 2 ô buộc di chuyển zíc-zắc | `12, 14` / `8, 9` |
| **5** | **ĐẤU TRƯỜNG MINI BOSS** | Giữa sân rộng cho Boss, hành lang gạch 2 bên để né đạn & vòng ra sau lưng Boss | `4` + **Iron Crab** / `2` + **Iron Crab** |
| **6 – 7** | **RỪNG VÀ SÔNG** | Dòng sông nước (`Water`) chắn ngang giữa sân với 3 cây cầu gạch, rừng cây rậm | `18, 20` / `12, 13` |
| **8 – 9** | **PHÁO ĐÀI THÉP** | Vành đai thép dày 2 ô phía trên, hành lang hẹp dẫn về căn cứ | `22, 24` / `14, 16` |
| **10** | **ĐẤU TRƯỜNG FINAL BOSS** | 2 pháo đài thép góc trên, vòng gạch quanh trung tâm, khiên thép trước căn cứ | `5` + **Eagle Reaper** / `3` + **Eagle Reaper** |

### 4 loại ô địa hình (`tileset.png`)
- **Gạch (`brick`):** Chắn xe + đạn, có thể bắn vỡ từng ô.
- **Thép (`steel`):** Chắn xe + đạn, không thể phá.
- **Nước (`water`):** Chắn xe (layer 2), **đạn bay qua được**.
- **Cây (`tree`):** Không va chạm, làm mờ xe tăng (`alpha = 0.35`) khi đi vào để ẩn nấp.

---

## 7. Hệ thống Hòm Thính (`SupplyDrop.cs`)
- Xuất hiện định kỳ mỗi `11–15s` trong lúc wave đang diễn ra.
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

## 9. Prompt & Spec thiết kế giao diện trên Stitch

- **Khung hình chuẩn:** Tỷ lệ vuông **1:1 (`800 x 800 px`)**, phong cách **Retro-Modern Arcade / Tactical Pixel Tank**, chữ vuông (monospace / pixel), nền tối quân sự (`#080A12` / `#121722`) kết hợp viền vàng kim (`#F2BF38`), xanh cyan (`#4DB8FF`) cho Sniper và cam/hổ phách (`#FF9933`) cho Tanker.

### Prompt gợi ý dán vào Stitch (từng màn hình hoặc cả bộ)

**1. Main Menu (Màn hình mở đầu):**
> Design a 1:1 (800x800) retro-modern tactical arcade game start screen for "BATTLE TANK — BẢO VỆ ĐẠI BÀNG". Dark metallic navy background (#080A12) with subtle pixel grid/radar texture and glowing gold border (#F2BF38). Centered framed card (#121722) with bold blocky arcade title "BATTLE TANK", subtitle "DEFEND THE EAGLE BASE • 10 WAVES", golden eagle emblem, and 3 chunky beveled square buttons stacked vertically: "▶ PLAY" (highlighted gold primary), "? HOW TO PLAY" (dark steel blue), "✕ EXIT" (muted dark crimson).

**2. Mode & Role Selection (Chọn chế độ & Xe tăng):**
> Design two matching 1:1 (800x800) UI screens in the same dark tactical arcade style:
> - Screen A (Mode Select): Title "CHỌN CHẾ ĐỘ" with two large side-by-side or stacked cards: "SINGLE (1 NGƯỜI CHƠI)" and "CO-OP (2 NGƯỜI CHƠI)", plus a "← QUAY LẠI" button.
> - Screen B (Role Select): Two detailed tank class cards comparing "SNIPER" (cyan #4DB8FF, 3 HP, Fast, Piercing Beam, 360° Laser Skill) vs "TANKER" (amber #FF9933, 5 HP, Heavy Armor, Spread Shot, Invincible Shield Skill), with tank pixel icons and a "← QUAY LẠI" button. (For Co-op: toggle between "P1: SNIPER | P2: TANKER" and "P1: TANKER | P2: SNIPER").

**3. How To Play Modal (Hướng dẫn chơi):**
> Design a 1:1 (800x800) "HƯỚNG DẪN CHƠI" modal overlay in the same boxy arcade style with 3 clean sections inside a dark framed panel:
> 1) Controls & Roles (P1 WASD + Space + E, P2 Arrows + Enter + /, Sniper vs Tanker).
> 2) Supply Drop Guide ("HÒM THÍNH"): parachute crate icon → shoot to open → drive over pickup (18s), showing 4 color-coded square badges: Green (+) +2 HP/Revive, Blue (⚡) +50 Rage, Gold (☐) +2 Base HP & 8 Bricks, Purple (●) Overdrive 6s (+25% speed & fast fire).
> 3) Objective: Defend Eagle Base across 10 Waves (Bosses at Wave 5 & 10) + Co-op 3s proximity revive, with a "← QUAY LẠI" button.

**4. In-Game HUD Overlay (Giao diện trong trận):**
> Design a minimal non-intrusive 1:1 (800x800) HUD overlay for a top-down 2D tank game:
> - Top-left compact bar: "WAVE 5/10 | QUÁI CÒN: 6 | ĐẠI BÀNG: 10/10 HP" with mini eagle icon, and a Boss HP bar directly below ("IRON CRAB: 60/60 HP" in orange-red).
> - Bottom-left P1 status pill (gold #FFD94D): "P1 [SNIPER] ♥♥♥ | NỘ 100% [E]".
> - Bottom-right P2 status pill (cyan #4DCBFF): "P2 [TANKER] ♥♥♥♥♥ | SKILL ĐANG BẬT!".
> - Center translucent banner for Wave Start / Intermission countdown / Victory / Game Over ("[SPACE/ENTER: Chơi lại | M: Đổi chế độ]").
