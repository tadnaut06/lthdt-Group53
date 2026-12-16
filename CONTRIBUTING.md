# Cộng tác nhóm 53

Đặng Tuấn Đạt (`tadnaut06`) đã thực hiện bản ban đầu. Nguyễn Mai Đức (`nguyenduc25022k6-del`) tiếp quản một phần kiểm thử và phát triển tiếp theo đề xuất bên dưới. Mỗi người dùng tài khoản của mình. Ghi nhận công việc đã hoàn thành bằng commit, PR và kết quả kiểm chứng thực tế.

## Đưa bản đang có lên GitHub

Hiện có nhiều thay đổi cục bộ phụ thuộc nhau. Đạt tạo nhánh từ thư mục đang làm, giữ các thay đổi trên nhánh đó. Không kéo đè bản trên máy. Kiểm tra danh sách trước khi commit.

```powershell
git switch -c codex/battle-tank-baseline
git status --short
git add -A
git diff --cached --stat
git diff --cached --check
```

Nếu thấy file không thuộc bài nộp, dùng `git restore --staged -- đường-dẫn-tệp` để bỏ khỏi danh sách commit và giữ trên máy. Kiểm tra đặc biệt Data, Build, Release và tệp cá nhân. Sau khi rà soát, chạy

```powershell
git commit -m "feat: update Battle Tank gameplay, saves, tests and project documentation"
git push -u origin codex/battle-tank-baseline
```

Đạt mở PR vào main, mô tả phần đã có và các thay đổi hỗ trợ bằng AI. Đức kiểm tra PR trên máy riêng, chạy test, để lại nhận xét thực tế. Chờ giải quyết các nhận xét và xác nhận CI trước khi merge. Nếu main đã thay đổi, xem diff trên GitHub và giải quyết xung đột trên nhánh PR. Không force push lên main.

## Máy của Đức

Nếu chưa có bản sao, chạy hai lệnh đầu. Nếu đã clone, mở thư mục hiện tại và bắt đầu từ lệnh fetch khi không có thay đổi dở dang.

```powershell
git clone https://github.com/tadnaut06/lthdt-Group53.git
cd lthdt-Group53
git fetch origin
git switch --detach origin/codex/battle-tank-baseline
dotnet test tests/BattleTank.Core.Tests/BattleTank.Core.Tests.csproj --configuration Release
```

Chỉ dùng trạng thái detached để review. Nếu PR đã merge, chuyển thẳng sang main. Để chạy game, xem [README](README.md). Sau khi bản chung vào main, mỗi người bắt đầu nhánh công việc riêng.

```powershell
git switch main
git pull --ff-only origin main
git config user.name
git config user.email
git switch -c codex/test-spawn-regions
```

Kiểm tra tên và email thuộc tài khoản đang sử dụng. Tên nhánh trên là ví dụ cho Đức. Đạt dùng nhánh khác. Khi thay đổi đã sẵn sàng, chỉ thêm những tệp vừa làm, xem diff, commit với mô tả cụ thể rồi chạy `git push -u origin HEAD`.

## Bốn issue đầu tiên

| Người đề xuất phụ trách | Việc thực hiện | Điều kiện nghiệm thu |
|---|---|---|
| Đức | Kiểm tra sân có vùng kín | Bổ sung test lưới có vùng lớn bị ngăn với một vùng nhỏ. Kiểm tra chính xác các chỉ số ô được giữ trong GridConnectivity.LargestRegion. Chạy cả bộ test. |
| Đạt | Xác minh tải bản dự phòng từ menu | Lưu hai lần ở các trạng thái khác nhau. So sánh nút tải thường với Shift khi bấm tải. Ghi kết quả và ảnh trước/sau. |
| Đức | Đo cân bằng đợt 5 và 9 | Ghi thời gian, số lần thử, HP căn cứ và nguyên nhân thua trong từng chế độ. Chỉ đề xuất đổi levels.json khi có số liệu. |
| Đạt | Kiểm tra HUD hai người | Cho hai người nhặt hai loại vật phẩm khác nhau. Kiểm tra nhãn từng bên, tình huống đang hồi sinh và khi bật F11. |

Mỗi issue có người thực hiện, người review và điều kiện nghiệm thu. Nếu không phát hiện lỗi, lưu kết quả thử trong issue hoặc [PLAYTEST.csv](docs/PLAYTEST.csv). Không tạo bản sửa không cần thiết.

## Trước khi merge

1. Gắn issue với PR bằng `Closes #N`, thay N bằng số issue thật.
2. Người còn lại xem Files changed, tự chạy lại một ca biên và phản hồi trong Review changes.
3. CI kiểm tra riêng Core và xUnit trên PR hướng main và khi push vào main. CI không chạy Godot. Với thay đổi scene, chạy thêm [kiểm thử Godot](docs/KIEM_THU.md).
4. Lưu đường dẫn PR, test và ảnh cho buổi bảo vệ. Dùng lịch sử thực tế để hoàn thiện bảng phân công.
