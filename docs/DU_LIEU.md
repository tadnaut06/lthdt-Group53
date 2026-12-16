# Cân bằng và dữ liệu

Bảng lấy từ [levels.json](../Data/levels.json). Hai cột số lượng ghi lính thường, boss xuất hiện riêng. Tốc độ lính là 38 + min(27, 2,5 × đợt). Sân thay đổi theo arenaIndex. Bốn AI có cùng xác suất chọn khi tạo mới.

| Đợt | Sân | Chơi đơn | Chơi đôi | Khoảng sinh (s) | Tốc độ |
|---:|---|---:|---:|---:|---:|
| 1 | ĐỒNG BẰNG KHAI MẠC | 5 | 8 | 1.25 | 40.5 |
| 2 | ĐỒNG BẰNG KHAI MẠC | 6 | 10 | 1.2 | 43.0 |
| 3 | MÊ CUNG GẠCH | 8 | 12 | 1.15 | 45.5 |
| 4 | MÊ CUNG GẠCH | 9 | 14 | 1.1 | 48.0 |
| 5 | ĐẤU TRƯỜNG MINI BOSS | 2 | 4 | 1.4 | 50.5 |
| 6 | RỪNG VÀ SÔNG | 12 | 18 | 1.1 | 53.0 |
| 7 | RỪNG VÀ SÔNG | 13 | 20 | 1.05 | 55.5 |
| 8 | PHÁO ĐÀI THÉP | 14 | 22 | 1.0 | 58.0 |
| 9 | QUẦN ĐẢO | 16 | 24 | 0.95 | 60.5 |
| 10 | ĐẤU TRƯỜNG FINAL BOSS | 3 | 5 | 1.35 | 63.0 |

[config.json](../Data/config.json) quy định từng vai, HP căn cứ, máu và tốc độ boss cùng điểm thưởng. Khi chơi đơn, boss giữ 70% HP, tương ứng 42 và 112. Đợt 5 và 10 có ít lính để người chơi còn khoảng trống. Đây là chủ đích thiết kế, cần đối chiếu tỷ lệ vượt màn khi chơi thử.

| Tình huống | Tương tác cần kiểm chứng |
|---|---|
|Tanker cứu Sniper|Kỹ năng bảo vệ người cứu trong thời gian đứng gần đồng đội|
|Nhặt nộ|Tăng tối đa 50 điểm nộ, giới hạn 100, có thể dùng kỹ năng khi đủ|
|Nhặt hồi máu|Hồi tối đa 2 HP trong giới hạn của vai|
|Sửa căn cứ|Hồi tối đa 2 HP và phục hồi tối đa 8 ô gạch bảo vệ|
|Tăng tốc|Trong 6 giây, thay đổi cả di chuyển lẫn thời gian chờ giữa các lần bắn|

## Hợp đồng JSON

| Tệp hoặc nhóm trường | Kiểu và quy tắc |
|---|---|
|levels.json|Mảng 10 đợt phân biệt 1–10. ArenaIndex 1–7, hai số lượng và khoảng sinh dương. Boss ở 5 và 10.|
|config.json|Đối tượng GameBalanceConfig. Sniper và Tanker chứa RoleStatsConfig. Tham chiếu [mã mô hình](../src/BattleTank.Core/Models/DataModels.cs).|
|saves/save_slot_1.json|SaveGameDTO. Version 3, CurrentWave, IsIntermission, thời gian, điểm và hàng đợi, HP căn cứ, vai, trạng thái ngẫu nhiên.|
|Players|ID 1 hoặc 2, không trùng. Lưu hướng, vị trí, HP, nộ, hồi chiêu, kỹ năng, tăng tốc và hồi sinh.|
|ActiveEnemies, Boss|HP hiện tại và tối đa, vị trí, kiểu AI hoặc đợt boss, hướng, bộ đếm, trạng thái ngẫu nhiên.|
|BrickCells|Danh sách ô gạch còn nguyên mã hóa y × 32 + x, miền 0–1023. DestroyedBaseBricks giữ tương thích với dữ liệu khu bảo vệ.|
|Supplies, Flights|[WorldState](../src/BattleTank.Core/Models/WorldState.cs). Hòm lưu thời gian rơi, vật phẩm lưu loại 0–3 và thời gian còn lại, đạn lưu hướng, chủ sở hữu, quãng đường và tầm.|
|highscores.json|Danh sách HighScoreEntry xếp theo điểm giảm dần, sau đó đợt giảm dần. Lưu tối đa 10 dòng, giao diện hiển thị 8 dòng đầu.|

Khi ghi, JsonSaveStorage tạo tệp tạm cùng thư mục và thay thế tệp cũ với bản sao .bak. Chỉ chọn bản dự phòng khi người chơi yêu cầu. Nếu dữ liệu hỏng, giữ nguyên tệp trước khi thử tải bản khác. Điều chỉnh thông số bằng JSON rồi khởi động lại game. Khôi phục cấu hình ban đầu trước khi so sánh các lần chơi.
