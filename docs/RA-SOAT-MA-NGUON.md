# Rà soát mã nguồn KeyLens cho macOS

## Trạng thái ở phiên bản hiện tại

**macOS 1.1.1** tự ghim bảng và cho chọn đóng bằng Esc hoặc khi thả ⌘. KL-05 cũng liên quan đến chế độ tự ghim. KL-01 đã được sửa từ 1.0.1. Các mục KL-02 đến KL-08 vẫn được theo dõi. Các dòng tham chiếu trong báo cáo gốc thuộc [mã macOS 1.0.0](https://github.com/lekkmphi/KeyLens/tree/be31dd6/Sources/KeyLens).

**Windows 1.1.2** có mã nguồn và cơ chế kích hoạt riêng. Tám phát hiện dưới đây chỉ áp dụng cho macOS. Xem [kết quả kiểm thử Windows](KIEM-THU.md#windows-112), [quyền riêng tư](../PRIVACY.md#windows) và [lịch sử thay đổi](../CHANGELOG.md).

## Báo cáo gốc và tình trạng xử lý

**Phạm vi** — Bản mã nguồn 1.0.0 đầu tiên của KeyLens. Đã đọc 20 tệp Swift của ứng dụng, 6 tệp kiểm thử, cấu hình gói, tài nguyên, công cụ tạo biểu tượng và các tập lệnh. Đối chiếu với chức năng mô tả trong [README](../README.md).

**Kết quả** — Có 8 phát hiện, gồm 5 trường hợp đã tái hiện bằng dữ liệu giả lập, 2 rủi ro từ việc đọc mã và 1 nhóm cảnh báo của trình biên dịch. Chưa thấy lỗi nghiêm trọng dẫn đến gửi dữ liệu ra ngoài trong phạm vi rà soát. Bản 1.0.1 đã xử lý KL-01. Bảy mục khác còn mở. Số dòng trong phần phân tích gốc tương ứng với bản 1.0.0.

| Mã | Ưu tiên | Phát hiện | Bằng chứng |
| --- | --- | --- | --- |
| KL-01 | Cao | Trường bổ sung trong thư viện JSON có thể bị mất khi lưu | Đã sửa ở 1.0.1 |
| KL-02 | Trung bình | Xóa phím tắt trực tiếp trong tệp vẫn có thể để lại tên và tổ hợp phím | Đã tái hiện |
| KL-03 | Trung bình | Không đọc được trạng thái lệnh nhưng vẫn cho nhấp | Đọc mã |
| KL-04 | Trung bình | Bỏ qua menu sâu mà không báo kết quả thiếu | Đã tái hiện |
| KL-05 | Trung bình | Bảng đã ghim có thể giữ nội dung cũ sau khi quyền Trợ năng thay đổi | Đọc mã |
| KL-06 | Trung bình | Cần làm rõ luồng giao diện và dữ liệu trao đổi khi nâng lên Swift 6 | Cảnh báo trình biên dịch |
| KL-07 | Thấp | Bỏ sót phím chữ khi ứng dụng chỉ trả mã phím ảo | Đã tái hiện |
| KL-08 | Thấp | Bộ dịch có thể dịch nhầm tên riêng của ứng dụng | Đã tái hiện |

Ưu tiên cao áp dụng cho khả năng mất dữ liệu ngoài ý muốn. Ưu tiên trung bình ảnh hưởng đến quyền riêng tư cục bộ, tính đúng đắn hoặc khả năng bảo trì. Ưu tiên thấp ảnh hưởng đến nhãn hiển thị hoặc một biến thể đầu vào. Đây là thứ tự xử lý đề xuất cho dự án.

## KL-01 · Lưu thư viện có thể làm mất trường ngoài lược đồ

**Vị trí** — [ShortcutLibrary.swift, dòng 46–74](../Sources/KeyLens/Model/ShortcutLibrary.swift#L46) và [Shortcut.swift, dòng 24–42](../Sources/KeyLens/Model/Shortcut.swift#L24).

Thư viện chỉ giải mã ba trường `bundleID`, `title` và `keys`. Trước khi ghi, ứng dụng so sánh các bản ghi đã chuẩn hóa với bản trong bộ nhớ. Một thay đổi ở trường lạ, chẳng hạn `note`, có thể bị bỏ qua trong phép so sánh. Khi lưu, bộ mã hóa chỉ ghi ba trường đã biết. Ghi nguyên tử giúp tránh tệp dở dang nhưng không giữ lại trường đã bị loại khi giải mã.

**Tái hiện** — Trên một bản sao tạm, thêm một phím tắt hợp lệ rồi bổ sung trường `note` vào tệp bằng trình soạn thảo. Thêm phím tắt thứ hai qua thư viện. Lần lưu thành công, trường `note` biến mất. Không có bằng chứng mất ba trường hợp lệ trong phép thử này.

**Đã sửa ở 1.0.1** — [ShortcutDocument.swift](../Sources/KeyLens/Model/ShortcutDocument.swift) giữ nguyên từng đối tượng JSON UTF-8 bên cạnh dữ liệu đã chuẩn hóa. Khi ghi, KeyLens có thể sắp lại khoảng trắng giữa các bản ghi. [ShortcutLibrary.swift](../Sources/KeyLens/Model/ShortcutLibrary.swift) so sánh nội dung gốc theo byte ngay trước khi thay tệp nguyên tử, trong một lượt ghi được điều phối bằng `NSFileCoordinator`. Tệp mới xuất hiện hoặc bị xóa cũng gây xung đột. Nếu xung đột, người dùng cần tải lại trước khi thử lại. Không tự ghi đè bản ghi trùng khi nhập và không xóa nhiều bản ghi có cùng định danh qua một nút xóa.

**Giới hạn** — Ứng dụng khác không tham gia điều phối tệp vẫn có thể ghi trong khoảng rất ngắn giữa lúc so sánh và thay tệp. Bản sửa ngăn mất trường khi lưu về sau. Muốn phục hồi dữ liệu đã mất từ trước cần có bản gốc hoặc bản sao lưu.

## KL-02 · Dữ liệu cũ còn trong tùy chọn sau khi sửa JSON bên ngoài

**Vị trí** — [ShortcutLibrary.swift, dòng 30–38](../Sources/KeyLens/Model/ShortcutLibrary.swift#L30), [dòng 91–96](../Sources/KeyLens/Model/ShortcutLibrary.swift#L91) và [Shortcut.swift, dòng 29](../Sources/KeyLens/Model/Shortcut.swift#L29).

Mã định danh của phím tắt tự tạo chứa cả tên lệnh và tổ hợp phím. Tính năng ẩn còn lưu tên để khôi phục sau này. Xóa bằng nút trong KeyLens dọn cả hai danh sách, còn tải lại sau khi sửa tệp bên ngoài chỉ cập nhật danh sách tùy chỉnh.

**Tái hiện** — Thêm, đánh dấu rồi ẩn một phím tắt mẫu. Thay tệp thử bằng `[]`, tải lại và tạo lại thư viện với cùng bộ tùy chọn thử. Danh sách tùy chỉnh trống nhưng tên cũ vẫn có trong mục ẩn và mã dấu trang. Đây là dữ liệu người dùng chủ động khai báo, không phải lịch sử gõ phím.

**Đề xuất** — Đối chiếu các tham chiếu tùy chỉnh sau mỗi lần đọc thành công. Chỉ dọn tham chiếu loại tùy chỉnh khi có đủ bằng chứng mục đã bị xóa. Không dọn khi tệp lỗi, chưa truy cập được hoặc khi mục thuộc menu ứng dụng. Trước khi có bản sửa, ưu tiên xóa trực tiếp trong KeyLens.

## KL-03 · Trạng thái lệnh chưa biết được coi là có thể chạy

**Vị trí** — [MenuReader.swift, dòng 60–69](../Sources/KeyLens/Scanner/MenuReader.swift#L60) và [dòng 12–19](../Sources/KeyLens/Scanner/MenuReader.swift#L12).

Khi thuộc tính `AXEnabled` thiếu hoặc trả về giá trị lỗi, biểu thức `as? Bool ?? true` đánh dấu lệnh đang hoạt động. Cả lần quét và lần xác minh trước khi gọi `AXPress` dùng cùng phép chuyển đổi. PID, ứng dụng phía trước, tên, phím và Secure Input vẫn được kiểm tra. Chưa xác nhận một ứng dụng thực tế nào thực thi lệnh đã bị vô hiệu hóa.

**Đề xuất** — Phân biệt ba trạng thái được phép, bị vô hiệu hóa và chưa xác định. Chỉ cho nhấp khi có xác nhận rõ ràng. Giữ khả năng tra cứu trong hai trường hợp còn lại. Kiểm thử với lỗi đọc riêng từng thuộc tính và ứng dụng không hỗ trợ thuộc tính đó.

## KL-04 · Quét bị giới hạn nhưng giao diện không cảnh báo

**Vị trí** — [MenuReader.swift, dòng 119–139](../Sources/KeyLens/Scanner/MenuReader.swift#L119) và [OverlayView.swift](../Sources/KeyLens/Overlay/OverlayView.swift).

Nhóm dấu trang và lịch sử của trình duyệt được giới hạn độ sâu để tránh làm chậm máy. Khi đạt độ sâu tối đa, hàm trả về ngay. Cờ `limited` chỉ được đặt ở một số nhánh khác như hết thời gian hay số lượng phần tử.

**Tái hiện** — Tạo cây Safari giả lập với đường dẫn `Bookmarks › Folder › Nested`. Chỉ mục cuối có phím tắt. Kết quả trống và `limited == false`. Bản xuất Markdown cũng chỉ có thể chứa kết quả đã thu được.

**Đề xuất** — Ghi nhận lý do dừng nếu có nhánh con bị cắt. Dùng phép thăm dò tối đa một phần tử khi cần phân biệt lá với nhánh. Giữ các giới hạn hiện tại và xác nhận menu tiếp theo vẫn được quét.

## KL-05 · Thay đổi quyền Trợ năng trong lúc ghim

**Vị trí** — [main.swift, dòng 31–46](../Sources/KeyLens/main.swift#L31), [ActivationMonitor.swift, dòng 112–116](../Sources/KeyLens/Activation/ActivationMonitor.swift#L112) và [MenuScanner.swift, dòng 21–30](../Sources/KeyLens/Scanner/MenuScanner.swift#L21).

Bộ hẹn giờ theo dõi quyền ngừng sau khi quyền đã được cấp. Khi ghim, vòng kiểm tra vẫn kiểm tra Secure Input nhưng bỏ qua phần còn lại. Nếu macOS giữ tiến trình hoạt động khi thu hồi quyền, bảng có thể tiếp tục hiển thị dữ liệu đã đọc cho đến lúc đóng hoặc kiểm tra lại. Quét mới và thực hiện lệnh đều kiểm tra quyền. Chưa thử thu hồi quyền trên máy thật.

**Đề xuất** — Khi bảng mở, kiểm tra lại quyền theo chu kỳ hợp lý hoặc khi ứng dụng hoạt động trở lại. Nếu mất quyền, đóng bảng, hủy thao tác chờ, giải phóng Esc và dọn bộ nhớ đệm. Kiểm thử riêng theo từng phiên bản macOS.

## KL-06 · Cảnh báo khi kiểm tra đồng thời nghiêm ngặt

**Vị trí** — [MenuScanner.swift, dòng 34–60](../Sources/KeyLens/Scanner/MenuScanner.swift#L34), [OverlayController.swift, dòng 71](../Sources/KeyLens/Overlay/OverlayController.swift#L71) và [Markdown.swift, dòng 27](../Sources/KeyLens/Overlay/Markdown.swift#L27).

Bản dựng với `-strict-concurrency=complete` thành công trong chế độ ngôn ngữ hiện tại. Swift 6.3.1 báo cảnh báo tại 41 vị trí khác nhau trong 7 tệp, gồm cách dùng AppKit bên ngoài ngữ cảnh được khai báo là luồng chính và các đối tượng không tuân thủ `Sendable` đi qua hàng đợi. Một vị trí có thể phát ra nhiều cảnh báo. Con số này không đại diện cho 41 lỗi chạy thực tế.

**Đề xuất** — Cô lập lớp quản lý cửa sổ và hộp thoại bằng `@MainActor`. Giữ các tham chiếu AX trên hàng đợi tuần tự, chuyển dữ liệu hiển thị và mã định danh sang giao diện. Kiểm tra lại khi đóng, mở và quét liên tiếp. Không bỏ cảnh báo hàng loạt bằng cách ép kiểu an toàn luồng.

## KL-07 · Thiếu phím chữ khi chỉ có mã ảo

**Vị trí** — [KeyLabel.swift, dòng 27–38](../Sources/KeyLens/Scanner/KeyLabel.swift#L27).

**Tái hiện** — Gọi bộ định dạng với `character = nil`, `modifiers = 0`, `glyph = nil` và `virtualKey = 0`. Kết quả là `nil`. Mã ảo này tương ứng phím A trên bố cục ANSI Mỹ. Khi đọc menu thực tế, mục có nhãn phím rỗng bị bỏ qua. Tần suất ứng dụng trả về đúng tổ hợp thuộc tính này chưa được đo.

**Đề xuất** — Chỉ khi menu thiếu ký tự, cân nhắc chuyển mã ảo dựa trên bố cục bàn phím hiện tại. Không truy vấn nội dung người dùng gõ. Thử bố cục Mỹ và một bố cục khác trước khi áp dụng.

## KL-08 · Dịch nhầm tên riêng

**Vị trí** — [MenuTranslation.swift, dòng 41–54](../Sources/KeyLens/Localization/MenuTranslation.swift#L41).

**Tái hiện** — `Hide Notes` hiển thị thành “Ẩn ghi chú” vì phần sau tiền tố trùng khóa từ điển. Với ứng dụng Notes, nhãn mong đợi là “Ẩn Notes”. Lệnh AX vẫn dùng tên gốc.

**Đề xuất** — Truyền tên ứng dụng làm ngữ cảnh khi dịch. Giữ nguyên phần đuôi nếu trùng tên ứng dụng trong các lệnh ẩn, thoát hoặc giới thiệu. Kiểm tra cả trường hợp “Hide Sidebar” vẫn cần dịch.

## Kết luận theo yêu cầu ban đầu

- Gói Swift không khai báo phụ thuộc ngoài. Trong mã ứng dụng chưa tìm thấy trình khách mạng, kết nối socket, cập nhật từ xa hay thu thập số liệu. Đây là kết quả kiểm tra mã và liên kết thư viện, chưa bao gồm đo lưu lượng thực tế.
- Bộ kích hoạt quan sát phím bổ trợ và nhấp chuột. Việc phát hiện phím khác dùng thời gian từ lần hoạt động gần nhất. Chu kỳ danh nghĩa khoảng 16,7 ms khi giữ phím và 50 ms khi ghim để kiểm tra Secure Input. Hệ điều hành có thể trì hoãn bộ hẹn giờ.
- Hệ thống có giới hạn quét theo thời gian, độ sâu và số lượng. Dữ liệu dùng lại trong 12 giây được kiểm tra theo tiến trình. Cửa sổ thời gian này không phải hạn xóa bắt buộc khỏi RAM.
- Ngôn ngữ, chế độ ghim, ẩn, đánh dấu và xuất tệp đều có mã triển khai. Xem [phạm vi kiểm thử](KIEM-THU.md) để phân biệt các hành vi đã được kiểm tra với các hành vi còn cần xác minh trên macOS.
