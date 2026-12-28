# KeyLens cho Windows

[Tải bản cài Windows x64](https://github.com/lekkmphi/KeyLens/releases/tag/windows-v1.0.1) · [Kiểm thử tự động](https://github.com/lekkmphi/KeyLens/actions/runs/52238468460)

## Cài đặt

1. Dùng Windows 10 22H2 hoặc Windows 11 bản x64. Tải tệp `KeyLens-1.0.1-Windows-x64-Setup.exe` và tệp `.sha256` đi kèm. Đóng bản KeyLens cũ nếu đang chạy.
2. Mở PowerShell tại thư mục tải về và so sánh mã của tệp với bản phát hành. Nếu mã khác, không chạy tệp.
3. Mở bộ cài. Bản này chưa ký chứng thư số nên Windows có thể cảnh báo. Ứng dụng được cài cho người dùng hiện tại trong `%LOCALAPPDATA%\Programs\KeyLens`. Biểu tượng trên Desktop và khởi động khi đăng nhập đều là tùy chọn.
4. Mở **KeyLens** từ Start. Trong ứng dụng muốn tra cứu, nhấn **Ctrl + Alt + Space**. Có thể nhấp đúp biểu tượng KeyLens trong khay hệ thống khi phím tắt đã được ứng dụng khác dùng.
5. Nhấn **Esc** khi bảng có tiêu điểm hoặc nhấn lại tổ hợp kích hoạt để đóng. Nút **Ghim** giữ bảng bên trên khi chuyển cửa sổ.

```powershell
$file = 'KeyLens-1.0.1-Windows-x64-Setup.exe'
$expected = ((Get-Content "$file.sha256" -Raw) -split '\s+')[0]
(Get-FileHash $file -Algorithm SHA256).Hash -eq $expected
```

PowerShell trả về `True` nếu hai mã khớp.

## Cách dùng

- Nhấp đúp dòng có nhãn **Nhấp đúp** để gọi lệnh menu. KeyLens kiểm tra lại cửa sổ, tiến trình, tên lệnh, tổ hợp phím và trạng thái trước khi gọi.
- Các dòng **Tra cứu** chỉ để tham khảo. KeyLens không giả lập thao tác bàn phím. Nhấp chuột phải để đánh dấu hoặc ẩn. Khôi phục trong **Cài đặt → Đã ẩn**.
- Chọn **Cài đặt** để chuyển tiếng Việt và tiếng Anh, chọn nền tối cho danh sách, thêm phím tắt tự đặt hoặc loại trừ một ứng dụng bằng tên tiến trình.
- **Xuất Markdown** lưu danh sách đang hiển thị. Hãy kiểm tra nội dung trước khi chia sẻ.
- Dùng **Ứng dụng đã cài đặt** của Windows để gỡ. Gỡ ứng dụng không tự xóa thư viện cá nhân.

## Dữ liệu và quyền riêng tư

Bản mới dùng `RegisterHotKey` để nhận tổ hợp kích hoạt. Không dùng móc bàn phím toàn cục, không nhận chuỗi ký tự đã gõ, không truy vấn giá trị ô nhập liệu. Khi chạy, ứng dụng nhận biết cửa sổ phía trước bằng tên tiến trình và mã cửa sổ. Tên lệnh và phím tắt đến từ Windows UI Automation hoặc danh sách tra cứu cục bộ. Ứng dụng không có chức năng kết nối máy chủ hay tự cập nhật.

Thư viện và tùy chọn nằm trong `%LOCALAPPDATA%\KeyLens`. Nếu cần dùng lại thư viện bản cũ, chọn **Phím tắt của tôi → Nhập JSON** và chọn `%APPDATA%\KeyLens\shortcuts.json` nếu có. Tệp cũ không bị tự động chuyển hoặc xóa. Tên ứng dụng trong trường `bundleID` là tên tiến trình Windows, không kèm `.exe`.

```json
[
  { "bundleID": "chrome", "title": "Thanh địa chỉ", "keys": "Ctrl+L" },
  { "bundleID": "notepad", "title": "Tìm tiếp", "keys": "F3" }
]
```

## Giới hạn và kiểm thử

Một số ứng dụng dùng thanh ribbon, đồ họa tùy chỉnh hoặc chạy với quyền cao hơn có thể không cung cấp menu. KeyLens không tự mở menu để dò thêm lệnh. Khi có ít dữ liệu, bảng vẫn hiện các phím tắt Windows và danh sách có sẵn cho một số trình duyệt, File Explorer, Notepad. Lệnh có thể thay đổi theo phiên bản, bố cục bàn phím hoặc cài đặt của ứng dụng.

Quy trình Windows tự động cài bộ cài vào thư mục tạm, chạy ứng dụng đã cài với `--self-test` để kiểm tra bảng mẫu, dịch thuật và dữ liệu JSON, sau đó gỡ ứng dụng. Trước khi triển khai rộng, cần kiểm tra tương tác với khay hệ thống, phím tắt toàn cục, menu ứng dụng thực tế và hiển thị trên nhiều màn hình.

## Build on Windows

Use the .NET 10 SDK, PowerShell and Inno Setup 6. Run `./windows/build.ps1` from a fresh checkout of the Windows branch. The output in `artifacts/installer` includes the x64 runtime and a SHA-256 checksum. The setup program installs per user. The app has no third-party NuGet dependencies. The compiler and installer tools are needed only on the build machine.
