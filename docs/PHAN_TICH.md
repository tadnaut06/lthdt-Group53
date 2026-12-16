# Phân tích Battle Tank

TV1 và TV2 chỉ phạm vi ôn tập theo ca sử dụng. Khi thuyết trình, Đạt trình bày thêm lưu trận và bảng điểm. Đức giải thích dữ liệu của địch được khôi phục. Xem phân công và liên kết lịch sử tại [README](../README.md).

| UC | Phạm vi | Điều kiện → kết quả | Mã cần đối chiếu |
|---|---|---|---|
|01|TV1|Từ menu chọn đơn hoặc đôi → tạo đúng đội hình|WaveManager.UI, PlayerTank.ConfigureRole|
|02|TV1|Trong trận di chuyển, bắn, tích nộ → dùng kỹ năng khi đủ|PlayerTank, Bullet, CollisionDetector|
|03|TV1|Đồng đội bị hạ → hỗ trợ hồi sinh nếu còn người sống|PlayerTank, RuleEngine.EvaluateDefeat|
|04|TV1|Hòm đáp đất → phá hòm → nhặt một hiệu ứng|SupplyCrate, SupplyPickup, EagleBase|
|05|TV2|Bắt đầu đợt → tạo sân và địch theo cấu hình|WaveManager.StartWave, MapDesigner, EnemyAIFactory|
|06|TV2|Diệt hết địch và hết hàng đợi → nghỉ hoặc thắng. Mất căn cứ → thua|EnemyTank, BossTank, RuleEngine|
|07|TV2|Đang chơi → tạm dừng, lưu, mở lại, tải. Dữ liệu sai → báo lỗi|MatchSnapshot, JsonSaveStorage|
|08|TV2|Kết thúc → ghi điểm, xếp hạng, chơi lại|Leaderboard, WaveManager|

**Vòng tương tác**. UC02 hạ địch → UC06 nhận tín hiệu, tính điểm và chuyển đợt → UC05 tạo sân mới làm thay đổi đường đi của UC02. Chiều ngược lại, địch của UC05 làm giảm HP → UC03 hồi sinh hoặc UC06 kết thúc. Nếu đổi thời gian hồi sinh phải kiểm tra cả UC03, đồng hồ HUD, UC07 và điều kiện thua của UC06.

## Thuật toán

| Phạm vi | Giả mã | Chi phí và trường hợp biên |
|---|---|---|
|TV1 · tia kỹ năng|Với từng mục tiêu, lấy độ lệch từ gốc, chiếu lên trục dọc và ngang tia, kiểm tra tầm và bề rộng|O(n) thời gian, O(1) phụ cho phép kiểm tra. Loại mục tiêu phía sau, giữ góc xa nằm đúng biên.|
|TV1 · chụp trạng thái|Duyệt nhóm người chơi, sao chép trạng thái từng vai. Duyệt địch và tách boss. Ghi ô gạch còn nguyên, ô bảo vệ đã mất, trạng thái đạn và vật phẩm.|O(p+e+b+f+s) cho p người, e địch, b ô, f đạn và s vật phẩm khi duyệt các nhóm và lưới. Phân biệt HP còn lại và tối đa.|
|TV2 · thoát kẹt|Sau ít nhất 0,35 giây, nếu độ dịch chuyển dưới 2 px và còn lối thông, EnemyRecovery ưu tiên hướng vuông góc. Ứng viên thứ k được chọn thay kết quả với xác suất 1/k. Không có hướng ngang thì giữ hướng dự phòng. Khi mọi phép thăm dò đều thất bại, PickDirection trả về trước bước này.|O(1) thời gian và bộ nhớ cho bốn hướng. Kiểm tra TC75–78.|
|TV2 · chọn hướng|Chọn mục tiêu theo chiến lược. Với mỗi hướng lấy 10 nếu thoáng, −20 nếu bị chặn, cộng tích vô hướng nhân trọng số, trừ 2,5 nếu quay đầu, cộng nhiễu đổi dấu. Giữ điểm cao nhất.|O(4) thời gian, O(1) bộ nhớ. Bằng điểm giữ hướng xét trước. Khi mọi lối bị chặn vẫn cần xử lý va chạm.|
|TV2 · xếp hạng|Đọc danh sách, thêm kết quả, sắp điểm giảm rồi wave giảm, lấy 10 dòng đầu và lưu.|Cận trên O(n log n), O(n) bộ nhớ. Hòa điểm ở vị trí 10 ưu tiên wave cao hơn.|

## Miền và phụ thuộc

Các khái niệm cần kiểm tra trong mã gồm PlayerTank, EnemyTank, IronCrab, EagleReaper, EagleBase, Bullet, SupplyCrate, SupplyPickup, Vec2, CoreGameState, CoreTileType, CoreSupplyReward và EnemyAIType. Bốn enum mô tả trạng thái, địa hình, phần thưởng và hành vi. MapDesigner.TileAt đọc địa hình cho SpawnPlanner. Các tên GameState, TankRole và SupplyRewardType ở Godot là bí danh của kiểu trong Core. Không cộng thêm mô hình mô phỏng cùng đối tượng, DTO thuần dữ liệu hay enum hai giá trị để đủ số lượng.

```mermaid
flowchart LR
 Scenes[scenes] --> Scripts[scripts Godot]
 Scripts --> Domain[Core Rules / AI / Entities]
 Scripts --> Infra[Core Infrastructure]
 Infra --> Contracts[Core Interfaces / Models]
 Domain --> Contracts
 Infra --> Data[Data JSON]
```

Core không tham chiếu Godot. Các khối trong Core chung một assembly, sơ đồ biểu diễn phụ thuộc logic.

```mermaid
classDiagram
 WaveManager "1" *-- "1" AudioManager
 WaveManager "1" o-- "0..1" EagleBase
 WaveManager --> RuleEngine
 WaveManager --> Leaderboard
 WaveManager ..> MapDesigner
 WaveManager ..> MatchSnapshot
 WaveManager ..> JsonConfigLoader
 MatchSnapshot ..> PlayerTank
 MatchSnapshot ..> EnemyTank
 EagleBase --> BaseCore
 Leaderboard "1" --> "1" IScoreStorage
 ISaveStorage --|> IScoreStorage
 ISaveStorage --|> IMatchStorage
 SaveSlot "1" --> "1" IMatchStorage
 WaveManager "1" --> "1" SaveSlot
 WaveManager "1" *-- "1" SpawnPlanner
 SpawnPlanner ..> GridConnectivity
 PlayerTank "1" --> "1" PlayerControls
 PlayerControls "1" --> "1" IInputProvider
 IInputProvider <|.. KeyboardInput
 IEnemyTarget <|.. BossTank
 IEnemyTarget <|.. EnemyTank
 Bullet ..> IEnemyTarget
 PlayerTank ..> IEnemyTarget
 ISaveStorage <|.. JsonSaveStorage
 EnemyTank ..> EnemyRecovery
 EnemyTank ..> EnemyAIFactory
 EnemyAIFactory ..> IAIStrategy
 IAIStrategy <|.. TacticalAIStrategyBase
 TacticalAIStrategyBase <|-- BaseHunterAI
 TacticalAIStrategyBase <|-- PlayerChaserAI
 TacticalAIStrategyBase <|-- FlankerAI
 TacticalAIStrategyBase <|-- SentinelAI
 BossTank <|-- IronCrab
 BossTank <|-- EagleReaper
 PlayerTank ..> CollisionDetector
 Bullet --> BulletCore
 SupplyCrate ..> SupplyPickup
 class IAIStrategy {
   <<interface>>
   +ChooseDirection()
 }
 class ISaveStorage {
   <<interface>>
 }
 class IMatchStorage {
   <<interface>>
   +SaveGame()
   +LoadGame()
   +HasSave()
 }
 class IScoreStorage {
   <<interface>>
   +LoadHighScores()
   +SaveHighScores()
 }
 class IEnemyTarget {
   <<interface>>
   +float HitRadius
   +TakeDamage()
 }
 class IInputProvider {
   <<interface>>
   +GetMoveInput()
   +IsShootPressed()
   +IsSkillJustPressed()
 }
 class PlayerControls {
   -IInputProvider _input
   +Move()
   +Shoot()
   +Activate()
 }
 class SaveSlot {
   -IMatchStorage _storage
   +Read()
   +Write()
 }
 class GridConnectivity {
   +LargestRegion()$
 }
 class EnemyAIFactory {
   +Register()$
   +Create()$
   +SelectType()$
 }
 class BossTank {
   <<abstract>>
   +int CurrentHp
   #Think()*
   #BossReady()*
 }
 class EnemyTank {
   +int Hp
   +SetAiType()
   +TakeDamage()
 }
 class MatchSnapshot {
   +Capture()$
   +Restore()$
 }
 class Leaderboard {
   +Rank()$
   +Record()
 }
 class RuleEngine {
   +Pause()
   +Resume()
   +EvaluateVictory()
 }
 class WaveManager {
   -StartWave()
   -SaveCurrentMatch()
 }
```

WaveManager tạo nút âm thanh con, còn căn cứ do scene cấp qua nhóm base. Mũi tên liền chỉ liên kết lưu tham chiếu, nét đứt chỉ sử dụng tạm thời. Hai kiểu tam giác phân biệt kế thừa và hiện thực giao diện.

## TV1 · vòng đời người chơi và trao đổi với hệ thống trận

```mermaid
stateDiagram-v2
 [*] --> Alive
 Alive --> Downed: hết HP trong co-op
 Downed --> Alive: hồi sinh
 Alive --> Ended: thua hoặc thắng
 Downed --> Ended: không còn đồng đội sống
 Ended --> [*]
```

```mermaid
sequenceDiagram
 actor P as Người chơi
 P->>PlayerTank: bắn
 PlayerTank->>Bullet: tạo đạn
 loop đến khi chạm hoặc hết tầm
 Bullet->>BulletCore: Step
 end
 alt trúng lính và hết HP
 Bullet->>EnemyTank: gây sát thương
 EnemyTank-->>WaveManager: EnemyDied
 WaveManager->>RuleEngine: RecordEnemyKill
 else hết tầm
 Bullet->>Bullet: thu hồi
 end
```

## TV2 · trạng thái trận và lưu tiến độ

```mermaid
stateDiagram-v2
 [*] --> Menu
 Menu --> Playing: chọn vai
 Playing --> Paused: Pause
 Paused --> Playing: Resume trong trận
 Playing --> Intermission: hết đợt
 Intermission --> Playing: đợt tiếp
 Playing --> Victory: dọn sạch đợt cuối
 Playing --> Defeat: mất căn cứ hoặc đội bị hạ
 Victory --> Menu
 Defeat --> Menu
```

```mermaid
sequenceDiagram
 actor P as Người chơi
 P->>WaveManager: lưu khi tạm dừng
 WaveManager->>MatchSnapshot: Capture
 loop từng người
 MatchSnapshot->>PlayerTank: đọc HP, hướng và bộ đếm
 end
 WaveManager->>SaveSlot: Write
 SaveSlot->>JsonSaveStorage: SaveGame
 P->>WaveManager: tiếp tục từ menu
 WaveManager->>SaveSlot: Read
 SaveSlot->>JsonSaveStorage: LoadGame
 alt dữ liệu hợp lệ
 WaveManager->>MatchSnapshot: Restore
 MatchSnapshot->>PlayerTank: phục hồi
 else dữ liệu hỏng
 JsonSaveStorage-->>SaveSlot: ngoại lệ
 SaveSlot-->>WaveManager: báo lỗi tại menu
 end
```

## Mẫu thiết kế và điểm dừng

| Mẫu | Kiểm chứng | Hai chi phí |
|---|---|---|
|Strategy · hành vi · TV2|Dừng ở ChooseDirection, xem kiểu thực và hướng thoáng khi đổi AI|Tăng số lớp, phải đồng bộ khóa cấu hình với đăng ký|
|Template Method · hành vi · TV2|Bước từ ChooseDirection vào SelectTarget, xem TargetWeight|Phụ thuộc lớp cơ sở, thay công thức ảnh hưởng mọi lớp con|
|Observer · hành vi · cả hai|Dừng nơi đăng ký EnemyDied và RecordEnemyKill, theo dõi điểm khi hạ một lính sau tải|Khó lần ngược luồng gọi, đăng ký trùng có thể đếm đôi|
|Adapter · cấu trúc · TV1|Theo dõi EagleBase chuyển thao tác của scene sang BaseCore, so HP trước và sau|Phải đồng bộ hiển thị, vòng đời node khác vòng đời đối tượng core|

EnemyAIFactory là registry tạo chiến lược. Không tính riêng nó là Factory Method GoF. Khi thay lưu trữ, truyền IScoreStorage vào Leaderboard, IMatchStorage vào SaveSlot. Kiểm tra HP không âm, căn cứ bị phá không sửa được và đợt cuối chưa thắng nếu còn địch. Khi đánh giá LSP hãy chạy cùng dữ liệu qua bốn chiến lược, kiểm tra kết quả thuộc bốn hướng và trường hợp không có người chơi gần.

## Thuật toán bổ sung và biên phân hệ

**TV2, UC05.** Khi dựng sân, GridConnectivity.LargestRegion duyệt BFS theo bốn hướng. Chi phí O(V + E), bộ nhớ O(V) với V ô và E cặp ô kề. Ô cuối hàng không nối với đầu hàng sau. Nếu hai vùng bằng nhau, giữ vùng xuất hiện trước. Đây là bước lọc điểm sinh, không tìm đường cho từng lính trong mỗi khung hình.

```text
best = []
for cell in grid:
    if blocked(cell) or seen(cell): continue
    queue = [cell]
    mark(cell)
    area = []
    while queue not empty:
        current = dequeue()
        append current to area
        for adjacent in four_neighbours(current):
            if open(adjacent) and unseen(adjacent):
                mark(adjacent)
                enqueue(adjacent)
    if length(area) > length(best): best = area
return mask(best)
```

SpawnPlanner luân phiên vùng và chọn mẫu hồ chứa. Với ứng viên hợp lệ thứ k, thay lựa chọn hiện tại với xác suất 1/k. Ứng viên cũ có xác suất 1/(k−1) × (k−1)/k = 1/k. Nếu vùng không có điểm hợp lệ thì chuyển sang vùng kế tiếp. Chi phí O(c × n) với c điểm và n đối tượng cần tránh.

**TV1, UC02.** Với hướng đã chuẩn hóa d, đặt v = mục tiêu − gốc. Tính khoảng dọc bằng tích vô hướng và khoảng ngang bằng trị tuyệt đối tích có hướng. Nếu nằm sau gốc, vượt tầm hoặc lệch quá bán kính thì bỏ qua. Ngược lại gọi IEnemyTarget.TakeDamage. Kích thước va chạm do đối tượng cung cấp.

**TV1, UC07.** Khi lưu, duyệt nhóm người chơi và địch, bỏ đối tượng đã hạ, ghi HP và thời gian còn lại. Mã hóa gạch bằng y × 32 + x. Ghi hòm, vật phẩm và đạn còn hiệu lực. Khi tải, tạo sân, lập tập ô còn gạch rồi xóa gạch ngoài tập. Khôi phục bộ đếm sau khi Godot khởi tạo node. Chi phí tuyến tính theo số phần tử ở các nhóm và lưới khi thu thập dữ liệu.

## Đối chiếu khi thay luật

| UC | Nhánh thay thế hoặc lỗi | Điểm dừng | Hậu điều kiện |
|---|---|---|---|
|01|Chơi đơn|ApplyGameMode|Không có P2 hoạt động|
|02|Chưa hồi chiêu|PlayerControls.Shoot|Không tiêu thụ lệnh khi bị khóa|
|03|Đồng đội cũng gục|RuleEngine.EvaluateDefeat|Xét thua theo cả đội|
|04|Va chạm đôi|SupplyCrate.Hit|Chỉ xuất hiện một vật phẩm|
|05|Vùng hiện tại bị chặn|SpawnPlanner.TryPickSpawn|Thử vùng khác, không giảm hàng đợi khi thất bại|
|06|Hết hàng đợi nhưng còn boss|RuleEngine.EvaluateVictory|Tiếp tục trận|
|07|JSON hỏng|SaveSlot.Read|Giữ menu, có thể chọn bản trước|
|08|Đồng điểm|Leaderboard.Rank|Ưu tiên đợt cao hơn|

**Đánh đổi kiến trúc.** Tách Core giúp kiểm tra luật mà không khởi tạo Godot. Đổi lại, phải chuyển dữ liệu từ node sang DTO và duy trì kiểm thử nối hai phía. WaveManager tạo JsonSaveStorage rồi tiêm vào SaveSlot và Leaderboard qua hai hợp đồng hẹp. KeyboardInput đọc phím, PlayerControls áp dụng điều kiện. Đổi cách lưu không yêu cầu sửa bảng điểm. Bỏ lớp giao tiếp có thể giảm số file nhưng làm các test phụ thuộc trực tiếp vào scene và ổ đĩa.

**Vòng đời và đa hình.** Khi rời cây, WaveManager hủy đăng ký tín hiệu căn cứ. Godot giải phóng kết nối theo vòng đời nút phát tín hiệu. Với một IEnemyTarget, cùng lời gọi đi tới lính thường hoặc boss. HP không âm, đối tượng bị hạ không nhận thêm sát thương. IronCrab xử lý riêng hướng va chạm. Kiểm tra thêm dưới debugger tại Bullet.OnBodyEntered và PlayerTank khi dùng kỹ năng.
