# Cộng tác trong nhóm 53

Đặng Tuấn Đạt thực hiện bản ban đầu. Nguyễn Mai Đức tham gia kiểm thử PlayerChaser và cải tiến cách xử lý lính kẹt góc. Xem [lịch sử thay đổi](https://github.com/tadnaut06/lthdt-Group53/commits/main/) và [các PR đã hợp nhất](https://github.com/tadnaut06/lthdt-Group53/pulls?q=is%3Apr+is%3Amerged) để đối chiếu từng thay đổi.

## Bắt đầu công việc

Cài công cụ theo [README](README.md). Nếu máy chưa có dự án, chạy hai lệnh sau.

```powershell
git clone https://github.com/tadnaut06/lthdt-Group53.git
cd lthdt-Group53
```

Kiểm tra `git status` và lưu công việc đang làm trước khi chuyển nhánh. Bắt đầu từ main đã đồng bộ. Thay tên nhánh ví dụ bằng nội dung công việc.

```powershell
git switch main
git pull --ff-only origin main
git switch -c fix/coop-revival
```

## Kiểm tra trước khi mở PR

```powershell
dotnet build BattleTank.sln -m:1
dotnet test tests/BattleTank.Core.Tests/BattleTank.Core.Tests.csproj -c Release
git diff --check
```

Nếu thay đổi gameplay, chạy thêm các ca Godot liên quan trong [nhật ký kiểm thử](docs/KIEM_THU.md). Ghi chế độ, đợt, cách tái hiện và kết quả trên máy của mình vào PR. Với ca chơi chéo, lưu minh chứng trong [PLAYTEST.csv](docs/PLAYTEST.csv).

Chỉ thêm các file cần cho thay đổi. Kiểm tra `git diff --cached` và `git diff --cached --check` trước khi commit. Giữ dữ liệu chơi cá nhân, cache và bản build ngoài Git. Đẩy nhánh bằng `git push -u origin HEAD`.

## Review và phát hành

Người còn lại xem diff, thử một ca biên và xác nhận CI. Ghi rõ phần hỗ trợ bằng AI và liên kết issue thực tế nếu có. Khi phát hành, giải nén ZIP vào một thư mục mới, chạy thử và xác nhận hai file JSON có trong Data. Gắn tag với commit dùng để xuất game.
