# Quyền riêng tư của KeyLens

KeyLens hiển thị phím tắt của ứng dụng đang dùng. Bản mã nguồn này không khai báo gói bên ngoài, dịch vụ máy chủ, phân tích hành vi hoặc trình cập nhật. Từ điển tiếng Việt nằm trong ứng dụng. Kiểm tra tĩnh không thay thế việc đo lưu lượng trên từng cấu hình macOS.

## Những gì KeyLens đọc

| Chức năng | Dữ liệu | Giới hạn |
| --- | --- | --- |
| Nhận biết thao tác ⌘ | Thay đổi trạng thái phím bổ trợ, dấu thời gian, sự kiện nhấp chuột | Không đăng ký nhận nội dung phím ký tự để kích hoạt |
| Hủy khi gõ | Khoảng thời gian từ lần nhấn hoặc thả phím gần nhất do Quartz cung cấp | Không nhận tên phím, mã phím hay chuỗi ký tự đã gõ qua cơ chế này |
| Quét lệnh | Tên ứng dụng, mã gói, PID, biểu tượng, cây menu, tên lệnh, phím tắt và trạng thái | Quyền Trợ năng có phạm vi rộng. Mã quét bắt đầu ở thanh menu và không truy vấn giá trị trường nhập |
| Thực hiện lệnh | Tham chiếu phần tử menu và dữ liệu cần để đối chiếu lệnh đã chọn | Dùng hành động nhấn của Trợ năng. Không mô phỏng thao tác gõ cho phím tự tạo |
| Đóng bảng đã ghim | Phím nóng Esc do hệ thống chuyển tới KeyLens | Chỉ đăng ký trong lúc ghim, có thể xung đột với ứng dụng khác |

Khi macOS báo Secure Input, ứng dụng chặn kích hoạt và yêu cầu dừng quét hoặc đóng bảng ở lần kiểm tra tiếp theo. Tính năng này phụ thuộc vào tín hiệu của hệ điều hành. KeyLens không đọc nội dung trường mật khẩu để tự xác định trạng thái.

## Dữ liệu nằm ở đâu

- **Bộ nhớ tiến trình** giữ tối đa sáu kết quả quét để dùng lại trong 12 giây. Việc loại bỏ bản hết hạn diễn ra khi quét tiếp. Đóng bảng không bảo đảm xóa ngay mọi bản sao trong RAM.
- **Tùy chọn macOS** trong miền `local.keylens.KeyLens` lưu ngôn ngữ, giao diện, cách kích hoạt, ứng dụng bị bỏ qua, mã dấu trang và thông tin mục bị ẩn. Mã định danh có thể chứa tên lệnh, đường dẫn menu và tổ hợp phím. Các dữ liệu này không được KeyLens mã hóa riêng.
- **Thư viện cá nhân** nằm tại `~/Library/Application Support/KeyLens/shortcuts.json`. Ngoài ba trường `bundleID`, `title` và `keys`, bản 1.0.1 giữ nguyên cả trường bổ sung trong từng bản ghi được nhập. Những trường này có thể chứa thông tin riêng dù không hiện trên bảng. Ứng dụng giữ nội dung tệp đã đọc trong bộ nhớ để kiểm tra xung đột khi lưu. Xóa qua giao diện giúp dọn cả mục ẩn và dấu trang liên quan. Xem KL-02 trong [báo cáo](docs/RA-SOAT-MA-NGUON.md).
- **Di chuyển dữ liệu** từ MyKeyClu diễn ra khi khởi chạy lần đầu nếu tìm thấy dữ liệu phù hợp. Bản cũ vẫn còn trên máy. Quyền Trợ năng và đăng nhập do macOS quản lý riêng.
- **Tệp Markdown** chỉ được tạo khi người dùng xuất. Tệp có thể bao gồm tên dự án hoặc tên tài liệu do ứng dụng khác đưa vào menu. Thư mục đồng bộ bên thứ ba có thể được macOS nhận diện là ổ cục bộ. Chọn thư mục không đồng bộ nếu muốn giữ tệp trên máy.

## Khi chia sẻ hoặc gỡ ứng dụng

Trước khi chia sẻ, mở tệp xuất và xem kỹ từng dòng. Không gửi nguyên thư viện cá nhân, tệp tùy chọn, nhật ký hệ thống hoặc ảnh chụp có tên tài liệu riêng. [Tệp ví dụ](Resources/shortcuts.example.json) chỉ dùng các phím phổ biến của Safari và Chrome.

Để ngừng theo dõi thao tác kích hoạt, thoát KeyLens từ thanh menu. Có thể tắt **Mở khi đăng nhập** và thu hồi quyền trong **Cài đặt hệ thống → Quyền riêng tư & Bảo mật → Trợ năng**. Xóa gói ứng dụng có thể vẫn để lại thư viện, tùy chọn, tệp xuất và dữ liệu bản cũ. Sao lưu dữ liệu cần giữ trước khi dọn riêng từng phần.

## Kiểm tra mã nguồn

- [Theo dõi kích hoạt](Sources/KeyLens/Activation/ActivationMonitor.swift) và [phím Esc](Sources/KeyLens/Activation/EscapeShortcut.swift)
- [Đọc menu và thực thi lệnh](Sources/KeyLens/Scanner/MenuReader.swift) và [bộ nhớ đệm](Sources/KeyLens/Scanner/MenuScanner.swift)
- [Thư viện cục bộ](Sources/KeyLens/Model/ShortcutLibrary.swift), [di chuyển dữ liệu](Sources/KeyLens/Model/LegacySettings.swift) và [xuất Markdown](Sources/KeyLens/Overlay/Markdown.swift)
