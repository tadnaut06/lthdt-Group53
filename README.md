# Battle Tank · Nhóm 53

[**⬇ Tải Battle Tank v1.1 cho Windows 64-bit (ZIP, 79 MB)**](https://github.com/tadnaut06/lthdt-Group53/releases/download/v1.1/BattleTank_Win64.zip) · [Xem bản phát hành](https://github.com/tadnaut06/lthdt-Group53/releases/tag/v1.1)

Giải nén toàn bộ tệp ZIP, mở thư mục `BattleTank` rồi chạy `BattleTank.exe`. Không cần cài Godot hoặc .NET SDK.

Game phòng thủ Đại Bàng theo thời gian thực trên Windows. Chơi đơn hoặc hai người chung bàn phím qua 10 đợt trên 7 bản đồ. Iron Crab xuất hiện ở đợt 5, Eagle Reaper ở đợt 10.

![Menu](docs/UI/main.png)

## Phân công nghiên cứu và thuyết trình

| Thành viên | GitHub | Nội dung phụ trách |
|---|---|---|
| Đặng Tuấn Đạt | [tadnaut06](https://github.com/tadnaut06) | Giới thiệu dự án, kiến trúc hướng đối tượng, điều khiển người chơi, vật phẩm, giao diện, chế độ hai người và lưu/khôi phục trận đấu. |
| Nguyễn Mai Đức | [nguyenduc25022k6-del](https://github.com/nguyenduc25022k6-del) | Bản đồ và thuật toán BFS, bốn chiến lược AI, mẫu thiết kế Strategy và Factory, vị trí sinh lính, hành vi boss và kiểm thử. |

Cả hai thành viên cùng chơi thử để minh họa chế độ hai người và trả lời câu hỏi về cách các phân hệ phối hợp.

Có thể đối chiếu đóng góp lập trình qua [lịch sử commit](https://github.com/tadnaut06/lthdt-Group53/commits/main/) và [các pull request đã hợp nhất](https://github.com/tadnaut06/lthdt-Group53/pulls?q=is%3Apr+is%3Amerged).

## Hồ sơ nộp bài

[Mã nguồn và lịch sử Git](https://github.com/tadnaut06/lthdt-Group53) · [Báo cáo](docs/BAO_CAO.md) · [Slide](docs/BattleCity_PixelVintage_Final.pptx) · [Kết quả kiểm thử](docs/KIEM_THU.md)

Nhóm có sử dụng AI để hỗ trợ viết và rà soát mã, tạo ví dụ kiểm thử và chuẩn bị tài liệu. Bảng trên ghi phạm vi thuyết trình. Lịch sử Git và các PR thể hiện thay đổi đã tích hợp.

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

Các lệnh trên kiểm tra mã nguồn hiện tại. Nếu chạy bản đóng gói, hãy đối chiếu tag phát hành với phiên bản mã nguồn trước khi so sánh kết quả.

- [Thiết kế, điều khiển, hình ảnh từng sân](docs/GAME_DESIGN.md)
- [Use case, thuật toán, UML và mẫu thiết kế](docs/PHAN_TICH.md)
- [Ma trận 81 lượt kiểm thử, nhật ký lỗi và hiệu năng](docs/KIEM_THU.md)
- `scenes` chứa scene Godot, `scripts` điều phối và hiển thị, `src/BattleTank.Core` chứa luật và lưu trữ, `tests` chứa xUnit và kiểm tra Godot.

## Lưu trận và khôi phục

Trong trận, nhấn Esc hoặc P để lưu. Trên menu, rê chuột qua nút tải để xem thời điểm và điểm số. Giữ Shift khi bấm để mở bản dự phòng của lần lưu trước. Nhấn F11 để chuyển chế độ toàn màn hình.

Bản lưu v3 ghi trạng thái người chơi và căn cứ, gạch, lính, boss, đạn, hòm và vật phẩm. Bộ đếm và trạng thái ngẫu nhiên của các hệ thống chính đi cùng bản lưu. Game vẫn đọc v1 và v2 theo các trường từng phiên bản có. Các hiệu ứng hình ảnh tức thời và thứ tự va chạm của engine có thể khác sau khi tải.

- [Thông số cân bằng và định dạng dữ liệu](docs/DU_LIEU.md)
- [Biểu mẫu chơi thử chéo](docs/PLAYTEST.csv)

Video minh họa tự động chọn đợt và dựng một số tình huống để giới thiệu chức năng. Video và bản Windows nằm ngoài Git, cần đính kèm riêng khi phát hành.
