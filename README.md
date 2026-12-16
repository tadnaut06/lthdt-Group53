# Battle Tank · Nhóm 53

Game phòng thủ Đại Bàng theo thời gian thực trên Windows. Chơi đơn hoặc hai người chung bàn phím qua 10 đợt trên 7 bản đồ. Iron Crab xuất hiện ở đợt 5, Eagle Reaper ở đợt 10.

![Menu](docs/UI/main.png)

## Chạy bản Windows

Giải nén toàn bộ `BattleTank_Win64.zip` vào thư mục có quyền ghi. Trong `BattleTank`, chạy `BattleTank.exe`. Giữ nguyên `Data` và `data_BattleTank_windows_x86_64` bên cạnh tệp thực thi. Chọn chế độ, chọn vai, vào trận. ZIP và video được cung cấp riêng khi nộp.

| Người chơi | Di chuyển | Bắn | Kỹ năng khi đủ nộ |
|---|---|---|---|
| P1 | W A S D | Space | E |
| P2 | Phím mũi tên | Enter | / |

Esc hoặc P mở menu tạm dừng để lưu trận và chỉnh âm lượng. Khi kết thúc dùng Space hoặc Enter để chơi lại, M để đổi chế độ.

## Chạy mã nguồn

Dùng Godot 4.7.2 **.NET** và .NET SDK 8 với nguồn NuGet khả dụng. Từ thư mục chứa `project.godot` chạy

```powershell
dotnet restore BattleTank.sln
dotnet build BattleTank.sln -m:1
dotnet test tests/BattleTank.Core.Tests/BattleTank.Core.Tests.csproj
```

Import `project.godot` trong Godot .NET, chờ nhập tài nguyên, bấm Build rồi F5. Khi xuất Windows, cài export templates đúng phiên bản và chép `Data/config.json` cùng `Data/levels.json` vào thư mục Data cạnh EXE. Không đưa điểm cá nhân hoặc save vào gói phát hành.

## Đọc và kiểm chứng

- [Thiết kế, điều khiển, hình ảnh từng sân](docs/GAME_DESIGN.md)
- [Use case, thuật toán, UML và mẫu thiết kế](docs/PHAN_TICH.md)
- [Ma trận kiểm thử, lỗi và kịch bản chơi chéo](docs/KIEM_THU.md)
- [Dàn bài báo cáo cập nhật](docs/BAO_CAO.md). Xem [slide chính](docs/BattleCity_PixelVintage_Final.pptx). Tệp PhanCong là tài liệu phân công ban đầu.
- `scenes` chứa scene Godot, `scripts` điều phối và hiển thị, `src/BattleTank.Core` chứa luật và lưu trữ, `tests` chứa xUnit và kiểm tra Godot.

## Lưu trận và khôi phục

Trong trận, nhấn Esc hoặc P để lưu. Trên menu, rê chuột qua nút tải để xem thời điểm và điểm số. Giữ Shift khi bấm để mở bản dự phòng của lần lưu trước. Nhấn F11 để chuyển chế độ toàn màn hình.

Bản lưu v3 ghi trạng thái người chơi và căn cứ, gạch, lính, boss, đạn, hòm và vật phẩm. Bộ đếm và trạng thái ngẫu nhiên của các hệ thống chính đi cùng bản lưu. Game vẫn đọc v1 và v2 theo các trường từng phiên bản có. Các hiệu ứng hình ảnh tức thời và thứ tự va chạm của engine có thể khác sau khi tải.

- [Thông số cân bằng và định dạng dữ liệu](docs/DU_LIEU.md)
- [Ma trận 69 lượt kiểm thử và báo cáo hiệu năng](docs/KIEM_THU.md)
- [Biểu mẫu chơi thử chéo](docs/PLAYTEST.csv)

Video minh họa tự động chọn đợt và dựng một số tình huống để giới thiệu chức năng. Video và bản Windows nằm ngoài Git, cần đính kèm riêng khi phát hành.
