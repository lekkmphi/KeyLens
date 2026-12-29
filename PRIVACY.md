# Quyền riêng tư của KeyLens

KeyLens cho **macOS 1.1.2** và **Windows 1.1.3** tra cứu phím tắt và dịch tên lệnh trên máy. Ứng dụng không có dịch vụ máy chủ, phân tích hành vi hay trình tải cập nhật. Người dùng chủ động tải bộ cài từ GitHub. Nội dung dưới đây mô tả mã nguồn và hành vi đã kiểm tra, chưa bao gồm đo lưu lượng trên từng cấu hình.

## Liên kết GitHub trong mục Giới thiệu

Trang Giới thiệu dùng biểu tượng, số phiên bản và giấy phép có sẵn trên máy. Khi bạn bấm liên kết GitHub, KeyLens chuyển địa chỉ cố định `https://github.com/lekkmphi/KeyLens` cho hệ điều hành mở bằng trình duyệt mặc định. Địa chỉ không kèm tên ứng dụng đang dùng, dữ liệu phím tắt hoặc mã nhận dạng người dùng. Trình duyệt thực hiện kết nối tới GitHub theo cài đặt riêng của bạn.

## Windows

| Hoạt động | Dữ liệu và thời gian lưu |
| --- | --- |
| Kích hoạt và quét | Windows chuyển tổ hợp đã đăng ký `Ctrl + Alt + Space` tới KeyLens. Ứng dụng nhận biết cửa sổ trước qua mã cửa sổ, mã tiến trình và tên tiến trình. Bộ quét đọc lệnh từ menu Win32 và UI Automation, không theo dõi nội dung gõ ở ứng dụng khác. |
| Đóng bảng | Khi chọn thả phím, KeyLens chỉ kiểm tra trạng thái Ctrl và Alt trong thời gian chờ đóng. Không thăm dò phím Space hoặc ký tự. Khi bảng đã ghim mất tiêu điểm, KeyLens tạm đăng ký Esc để đóng bảng. Đăng ký được gỡ khi bảng có tiêu điểm, đóng hoặc mở hộp thoại. |
| Tìm kiếm trong bảng | Ô tìm kiếm dùng nội dung người dùng nhập vào chính KeyLens để lọc tại chỗ. Đóng bảng sẽ xóa ô này. KeyLens không ghi lịch sử tìm kiếm vào thư viện hay tùy chọn. |
| Tệp Photoshop | Chỉ đọc bảng HTML người dùng chủ động chọn. Ứng dụng phân tích văn bản trong bảng và không thực thi HTML. Các lệnh nằm trong bộ nhớ đến khi chọn lại mặc định, thay tệp hoặc thoát KeyLens. Dấu trang, mục ẩn và tệp xuất có thể giữ tên lệnh sau khi kết thúc phiên. |
| Tùy chọn và thư viện | `%LOCALAPPDATA%\KeyLens\preferences.json` lưu tùy chọn, các ứng dụng bỏ qua, định danh dấu trang và mục ẩn. `%LOCALAPPDATA%\KeyLens\shortcuts.json` lưu phím cá nhân và các trường bổ sung. Việc xóa một dòng trong thư viện có thể để lại định danh trong tùy chọn. |
| Xuất Markdown | Tệp xuất có thể chứa tên lệnh từ menu, thư viện riêng và bảng Photoshop. Bộ lọc tìm kiếm không giới hạn phạm vi xuất. Kiểm tra cả những nhóm đã thu gọn trước khi chia sẻ. |

Thoát KeyLens từ khay hệ thống trước khi sao lưu. Trình gỡ Windows để lại thư viện và tùy chọn trong thư mục dữ liệu. Bản cũ ở `%APPDATA%\KeyLens` cũng có thể còn trên máy. Không đưa các tệp này lên GitHub khi báo lỗi.

Xem [giao diện và tìm kiếm](https://github.com/lekkmphi/KeyLens/blob/windows-v1.1.3/windows/KeyLens/PanelWindow.xaml.cs), [bộ quét](https://github.com/lekkmphi/KeyLens/blob/windows-v1.1.3/windows/KeyLens/Scanner.cs), [tệp Photoshop](https://github.com/lekkmphi/KeyLens/blob/windows-v1.1.3/windows/KeyLens/PhotoshopSummary.cs) và [thư viện Windows](https://github.com/lekkmphi/KeyLens/blob/windows-v1.1.3/windows/KeyLens/Library.cs).

## macOS

### Những gì KeyLens đọc

| Chức năng | Dữ liệu | Giới hạn |
| --- | --- | --- |
| Nhận biết thao tác ⌘ | Thay đổi trạng thái phím bổ trợ, dấu thời gian, sự kiện nhấp chuột | Không đăng ký nhận nội dung phím ký tự để kích hoạt |
| Hủy khi gõ | Khoảng thời gian từ lần nhấn hoặc thả phím gần nhất do Quartz cung cấp | Không nhận tên phím, mã phím hay chuỗi ký tự đã gõ qua cơ chế này |
| Quét lệnh | Tên ứng dụng, mã gói, PID, biểu tượng, cây menu, tên lệnh, phím tắt và trạng thái | Quyền Trợ năng có phạm vi rộng. Mã quét bắt đầu ở thanh menu và không truy vấn giá trị trường nhập |
| Thực hiện lệnh | Tham chiếu phần tử menu và dữ liệu cần để đối chiếu lệnh đã chọn | Dùng hành động nhấn của Trợ năng. Không mô phỏng thao tác gõ cho phím tự tạo |
| Đóng bảng đã ghim | Phím nóng Esc do hệ thống chuyển tới KeyLens | Mặc định tự ghim sau khi kích hoạt. Chỉ đăng ký trong lúc ghim và gỡ khi đóng. Nếu Esc đang bận, dùng nút × |

Khi macOS báo Secure Input, ứng dụng chặn kích hoạt và yêu cầu dừng quét hoặc đóng bảng ở lần kiểm tra tiếp theo. Tính năng này phụ thuộc vào tín hiệu của hệ điều hành. KeyLens không đọc nội dung trường mật khẩu để tự xác định trạng thái.

### Dữ liệu nằm ở đâu

- **Bộ nhớ tiến trình** giữ tối đa sáu kết quả quét để dùng lại trong 12 giây. Việc loại bỏ bản hết hạn diễn ra khi quét tiếp. Đóng bảng không bảo đảm xóa ngay mọi bản sao trong RAM.
- **Tùy chọn macOS** trong miền `local.keylens.KeyLens` lưu ngôn ngữ, giao diện, cách kích hoạt, ứng dụng bị bỏ qua, mã dấu trang và thông tin mục bị ẩn. Mã định danh có thể chứa tên lệnh, đường dẫn menu và tổ hợp phím. Các dữ liệu này không được KeyLens mã hóa riêng.
- **Thư viện cá nhân** nằm tại `~/Library/Application Support/KeyLens/shortcuts.json`. Ngoài ba trường `bundleID`, `title` và `keys`, KeyLens từ bản 1.0.1 giữ nguyên cả trường bổ sung trong từng bản ghi được nhập. Những trường này có thể chứa thông tin riêng dù không hiện trên bảng. Ứng dụng giữ nội dung tệp đã đọc trong bộ nhớ để kiểm tra xung đột khi lưu. Xóa qua giao diện giúp dọn cả mục ẩn và dấu trang liên quan. Xem KL-02 trong [báo cáo](docs/RA-SOAT-MA-NGUON.md).
- **Di chuyển dữ liệu** từ MyKeyClu diễn ra khi khởi chạy lần đầu nếu tìm thấy dữ liệu phù hợp. Bản cũ vẫn còn trên máy. Quyền Trợ năng và đăng nhập do macOS quản lý riêng.
- **Tệp Markdown** chỉ được tạo khi người dùng xuất. Tệp có thể bao gồm tên dự án hoặc tên tài liệu do ứng dụng khác đưa vào menu. Thư mục đồng bộ bên thứ ba có thể được macOS nhận diện là ổ cục bộ. Chọn thư mục không đồng bộ nếu muốn giữ tệp trên máy.

### Khi chia sẻ hoặc gỡ ứng dụng

Trước khi chia sẻ, mở tệp xuất và xem kỹ từng dòng. Không gửi nguyên thư viện cá nhân, tệp tùy chọn, nhật ký hệ thống hoặc ảnh chụp có tên tài liệu riêng. [Tệp ví dụ](Resources/shortcuts.example.json) chỉ dùng các phím phổ biến của Safari và Chrome.

Để ngừng theo dõi thao tác kích hoạt, thoát KeyLens từ thanh menu. Có thể tắt **Mở khi đăng nhập** và thu hồi quyền trong **Cài đặt hệ thống → Quyền riêng tư & Bảo mật → Trợ năng**. Xóa gói ứng dụng có thể vẫn để lại thư viện, tùy chọn, tệp xuất và dữ liệu bản cũ. Sao lưu dữ liệu cần giữ trước khi dọn riêng từng phần.

### Kiểm tra mã nguồn macOS

- [Theo dõi kích hoạt](Sources/KeyLens/Activation/ActivationMonitor.swift) và [phím Esc](Sources/KeyLens/Activation/EscapeShortcut.swift)
- [Đọc menu và thực thi lệnh](Sources/KeyLens/Scanner/MenuReader.swift) và [bộ nhớ đệm](Sources/KeyLens/Scanner/MenuScanner.swift)
- [Thư viện cục bộ](Sources/KeyLens/Model/ShortcutLibrary.swift), [di chuyển dữ liệu](Sources/KeyLens/Model/LegacySettings.swift) và [xuất Markdown](Sources/KeyLens/Overlay/Markdown.swift)
