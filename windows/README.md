# KeyLens cho Windows

**© 2026 Lekimphi** · [GNU GPL phiên bản 3](../LICENSE) · [Thông báo bản quyền](../NOTICE)

Mở **Cài đặt → Giấy phép · GPLv3** để đọc giấy phép ngoại tuyến. Bộ cài chứa hai tệp `KeyLens-Legal\LICENSE.txt` và `KeyLens-Legal\NOTICE.txt` trong thư mục cài đặt. Các thông báo và giấy phép riêng của .NET được giữ tách biệt.

**[Tải KeyLens 1.1.3 cho Windows x64 · EXE](https://github.com/lekkmphi/KeyLens/releases/download/windows-v1.1.3/KeyLens-1.1.3-Windows-x64-Setup.exe)** · [Tệp SHA-256](https://github.com/lekkmphi/KeyLens/releases/download/windows-v1.1.3/KeyLens-1.1.3-Windows-x64-Setup.exe.sha256) · [Ghi chú phát hành](https://github.com/lekkmphi/KeyLens/releases/tag/windows-v1.1.3)

Dùng Windows 10 22H2 hoặc Windows 11 x64. Bộ cài chứa sẵn môi trường chạy .NET. Nếu bạn đang dùng Mac, chọn [bộ cài macOS](../README.md#macos).

## Có gì mới

**Giới thiệu / About Us** hiển thị tác giả **Lekimphi**, phiên bản đang dùng và giấy phép GPL-3.0-only. Nhấp chuột phải vào biểu tượng KeyLens ở khay hệ thống rồi chọn **Giới thiệu** hoặc mở **Cài đặt → Giới thiệu**. Trang này hoạt động ngoại tuyến. Chọn [github.com/lekkmphi/KeyLens](https://github.com/lekkmphi/KeyLens) để mở kho mã bằng trình duyệt mặc định.

**Mặc định từ 1.1.1, thả Ctrl + Alt + Space vẫn giữ bảng mở.** Nhấn **Esc** hoặc nhấp × để đóng. Nếu muốn xem nhanh trong khi giữ phím, chọn **Cài đặt → Cài đặt chung → Đóng bảng → Thả Ctrl hoặc Alt → Áp dụng và đóng**. Chế độ mới có hiệu lực ở lần gọi bằng phím tiếp theo. Chỉ thả Space không đóng bảng.

Mở từ khay hệ thống luôn ghim bảng. Trong chế độ thả phím, dùng nút ghim để giữ riêng bảng hiện tại. Nếu ứng dụng khác giữ Esc, nhấp × hoặc dùng lại Ctrl + Alt + Space.

Từ bản 1.1.0, KeyLens có biểu tượng kính lúp soi phím K, bảng nhiều cột và ô tìm kiếm hỗ trợ tiếng Việt không dấu. Chọn bánh răng ở góc dưới bên trái để mở **Cài đặt chung**. Bạn có thể chọn cỡ chữ từ 13 đến 17 và số cột từ 1 đến 4 hoặc để tự động.

![Bảng phím tắt Windows với dữ liệu mẫu Photoshop](../docs/windows-dark.png)

<details>
<summary>Giao diện sáng và cửa sổ Cài đặt</summary>

![Chế độ sáng](../docs/windows-light.png)

![Cài đặt chung](../docs/windows-settings.png)

![Trang Giới thiệu](../docs/windows-about.png)

</details>

## Cài đặt và nâng cấp

1. Tải tệp `KeyLens-1.1.3-Windows-x64-Setup.exe` và tệp `.sha256` vào cùng thư mục. Nếu đang nâng cấp, chọn **Thoát** ở khay hệ thống. Nên sao lưu `shortcuts.json` và `preferences.json` trong `%LOCALAPPDATA%\KeyLens` nếu có.
2. Mở PowerShell tại thư mục tải về và so sánh mã của tệp với bản phát hành. Nếu mã khác, không chạy tệp.
3. Mở bộ cài. Bản này chưa ký chứng thư số nên Windows có thể cảnh báo. Ứng dụng được cài cho người dùng hiện tại trong `%LOCALAPPDATA%\Programs\KeyLens`. Biểu tượng trên Desktop và khởi động khi đăng nhập đều là tùy chọn.
4. Mở **KeyLens** từ Start. Trong ứng dụng muốn tra cứu, nhấn **Ctrl + Alt + Space**. Có thể nhấp đúp biểu tượng KeyLens trong khay hệ thống khi phím tắt đã được ứng dụng khác dùng.
5. Nhấn **Esc** hoặc nhấn lại tổ hợp kích hoạt để đóng. Nút **Ghim** giữ bảng bên trên khi chuyển cửa sổ.

```powershell
$file = 'KeyLens-1.1.3-Windows-x64-Setup.exe'
$expected = ((Get-Content "$file.sha256" -Raw) -split '\s+')[0]
(Get-FileHash $file -Algorithm SHA256).Hash -eq $expected
```

PowerShell trả về `True` nếu hai mã khớp. Xem thêm [mã SHA-256 đã đối chiếu](../docs/KIEM-THU.md) và [lịch sử phiên bản](../CHANGELOG.md).

## Cách dùng

- Gõ tên lệnh tiếng Anh, tên tiếng Việt có dấu hoặc không dấu hay tổ hợp phím ở ô tìm kiếm. Ví dụ, thử `bien doi tu do` hoặc `Ctrl+T`. KeyLens xóa nội dung tìm kiếm khi đóng bảng.
- Nhấp vào tiêu đề nhóm để thu gọn hoặc mở lại. Di chuột lên một lệnh để xem tên gốc, phím và nguồn ở thanh dưới.
- Chỉ dòng có nhãn **Menu · Nhấp đúp** ở thanh dưới cho phép gọi lệnh. KeyLens kiểm tra lại cửa sổ, tiến trình, tên lệnh, tổ hợp phím và trạng thái trước khi gọi.
- Các dòng khác chỉ để tham khảo. KeyLens không giả lập thao tác bàn phím. Nhấp chuột phải để đánh dấu hoặc ẩn. Khôi phục trong **Cài đặt → Đã ẩn**.
- Chọn **Cài đặt** ở góc trái dưới để đổi ngôn ngữ, dùng nền sáng, tối hoặc theo hệ thống, chọn cỡ chữ, số cột và màu hàng xen kẽ. Số cột thực tế có thể giảm để vừa màn hình hoặc khi chỉ có ít nhóm. Chọn **Áp dụng và đóng** để lưu.
- **Xuất Markdown** lưu tất cả các mục chưa ẩn của ứng dụng, kể cả các nhóm đang thu gọn và mục ngoài kết quả tìm kiếm. Hãy kiểm tra nội dung trước khi chia sẻ.
- Dùng **Ứng dụng đã cài đặt** của Windows để gỡ. Gỡ ứng dụng không tự xóa thư viện cá nhân.

## Photoshop

Mở Photoshop trên Windows, chọn cửa sổ làm việc rồi nhấn **Ctrl + Alt + Space**. Kiểm tra tên ứng dụng ở đầu bảng và số phím từ menu ở cuối bảng. Chọn **Quét lại** sau khi thay đổi phím tắt hoặc chuyển tài liệu.

| Nguồn | Ý nghĩa |
| --- | --- |
| Menu | Phím đọc trực tiếp từ menu hiện tại của ứng dụng. Một số menu chỉ cho phép tra cứu. |
| Mặc định | Danh sách có sẵn gồm 105 phím Photoshop và 13 phím Windows. Phím thực tế có thể khác tùy phiên bản, bàn phím và nhóm công cụ đang chọn. |
| Cá nhân | Mục do người dùng tạo trong **Cài đặt → Phím tắt của tôi**, với tên tiến trình `photoshop`. |
| Tệp Photoshop | Phím đọc từ bảng HTML đã chọn cho phiên làm việc hiện tại. |

Nếu thấy **0 phím từ menu**, Photoshop có thể dùng menu tự vẽ hoặc không cung cấp phím cho Windows. Vẫn có thể tra **Biến đổi tự do** (`Ctrl+T`), **Tạo lớp từ bản sao** (`Ctrl+J`), **Công cụ cọ vẽ** (`B`) và các phím khác. Những phím trùng tổ hợp hoặc tên lệnh với dữ liệu quét và mục cá nhân được loại khỏi danh sách mặc định.

### Dùng bộ phím đã chỉnh

1. Trong Photoshop chọn **Edit → Keyboard Shortcuts**, chọn đúng bộ phím rồi bấm **Summarize**. Lưu tệp HTML trên máy.
2. Quay lại Photoshop, mở KeyLens và chọn biểu tượng bàn phím **Phím Photoshop → Mở bảng phím (.html)…**. Chọn tệp vừa lưu. Đối chiếu một phím đã chỉnh với dòng có nhãn **Tệp Photoshop** hoặc **Menu**.
3. Bảng từ tệp thay cho 105 phím mặc định đến khi thoát KeyLens hoặc chọn **Phím Photoshop → Dùng phím mặc định**. Sau khi thay đổi bộ phím, hãy xuất và mở lại bảng mới.

KeyLens chỉ đọc văn bản trong các hàng bảng HTML có ô tên lệnh và ô phím. Hỗ trợ tệp cục bộ tối đa 2 MB và 5.000 phím. Bố cục khác, tên phím bản địa hóa hoặc tổ hợp đặc biệt có thể bị bỏ qua. KeyLens không chạy mã HTML, không quét thư mục Adobe và không ghi bảng phím vào JSON cá nhân.

## Dữ liệu và quyền riêng tư

KeyLens dùng `RegisterHotKey` để nhận tổ hợp kích hoạt. Không dùng móc bàn phím toàn cục, không thu thập nội dung gõ ở ứng dụng khác, không truy vấn giá trị ô nhập liệu. Khi chạy, ứng dụng nhận biết cửa sổ phía trước bằng tên tiến trình và mã cửa sổ. Tên lệnh và phím tắt đến từ Windows UI Automation, menu Win32 hoặc dữ liệu tra cứu cục bộ. Ứng dụng không có chức năng kết nối máy chủ hay tự cập nhật.

Thư viện và tùy chọn nằm trong `%LOCALAPPDATA%\KeyLens`. Nếu cần dùng lại thư viện bản cũ, chọn **Phím tắt của tôi → Nhập JSON** và chọn `%APPDATA%\KeyLens\shortcuts.json` nếu có. Tệp cũ không bị tự động chuyển hoặc xóa. Tên ứng dụng trong trường `bundleID` là tên tiến trình Windows, không kèm `.exe`.

```json
[
  { "bundleID": "chrome", "title": "Thanh địa chỉ", "keys": "Ctrl+L" },
  { "bundleID": "notepad", "title": "Tìm tiếp", "keys": "F3" }
]
```

## Giới hạn và kiểm thử

Một số ứng dụng dùng thanh ribbon, đồ họa tùy chỉnh hoặc chạy với quyền cao hơn có thể không cung cấp menu. KeyLens không tự mở menu để dò thêm lệnh. Khi có ít dữ liệu, bảng vẫn hiện các phím tắt Windows và danh sách có sẵn cho một số trình duyệt, File Explorer, Notepad. Lệnh có thể thay đổi theo phiên bản, bố cục bàn phím hoặc cài đặt của ứng dụng.

Quy trình Windows tự động cài bộ cài vào thư mục tạm, chạy ứng dụng đã cài với `--self-test`, sau đó gỡ ứng dụng. Kiểm thử bao gồm menu Win32 nhiều cấp trên cửa sổ mẫu, danh sách Photoshop khi menu trống hoặc thiếu phím, lệnh đổi tổ hợp, bản dịch, mục ẩn, bảng HTML mẫu và dữ liệu JSON. Quy trình cũng kiểm tra tìm kiếm, nhóm thu gọn, ghim, lưu tùy chọn và hai cách đóng bảng với trạng thái Ctrl và Alt mô phỏng. Ảnh kiểm thử được kết xuất từ cửa sổ mẫu của ứng dụng. Máy kiểm thử không chạy Photoshop thực tế.

## Tự dựng bộ cài

Dùng bản sao mới của nhánh `feature/windows-port` trên Windows. Trong thư mục gốc của dự án, chạy `./windows/build.ps1`. Xem [kiểm thử tự động](https://github.com/lekkmphi/KeyLens/actions/runs/52546543295) và [quyền riêng tư](../PRIVACY.md#windows).

Use the .NET 10 SDK, PowerShell and Inno Setup 6. Run `./windows/build.ps1` from a fresh checkout of the Windows branch. The output in `artifacts/installer` includes the x64 runtime and a SHA-256 checksum. The setup program installs per user. The app has no third-party NuGet dependencies. The compiler and installer tools are needed only on the build machine.
