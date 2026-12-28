# Kiểm thử và đóng gói KeyLens

## Bộ cài đang phát hành

Đã tải lại hai bộ cài cùng hai tệp `.sha256` từ liên kết công khai trên GitHub và so sánh từng byte với bản đóng gói. Cả hai bộ cài đều đạt phép kiểm tra SHA-256. Các mã này dùng để phát hiện sai khác giữa các tệp. Cả hai bộ cài đều chưa có chữ ký số của nhà phát hành.

| Bộ cài | Kích thước (byte) | SHA-256 |
| --- | ---: | --- |
| [Windows 1.1.2 x64](https://github.com/lekkmphi/KeyLens/releases/download/windows-v1.1.2/KeyLens-1.1.2-Windows-x64-Setup.exe) | 66.151.748 | `603bd798c6d474c690ff3b59a89d49026e8aabdcb64a8e3f7b3b1bba0b2e7167` |
| [macOS 1.1.1 Universal](https://github.com/lekkmphi/KeyLens/releases/download/v1.1.1/KeyLens-1.1.1-macOS-universal.pkg) | 1.761.849 | `07cc67ade9cc68532c63e25cabf689ed1d0b397b1dd5ec1c05704e209c40cb27` |

Xem [cách kiểm tra trên từng hệ điều hành](../README.md#cài-đặt-và-nâng-cấp) và [lịch sử thay đổi](../CHANGELOG.md).

## Windows 1.1.2

Trình kiểm thử đối chiếu hai tệp trong `KeyLens-Legal` với [LICENSE](../LICENSE) và [NOTICE](../NOTICE). Kiểm tra riêng sự hiện diện của các thông báo .NET trong thư mục cài đặt.

[GitHub Actions lượt 52280320030](https://github.com/lekkmphi/KeyLens/actions/runs/52280320030) đã dựng bản x64 từ [mã phát hành](https://github.com/lekkmphi/KeyLens/tree/windows-v1.1.2/windows), cài vào thư mục tạm, chạy `--self-test` trên bản đã cài và gỡ thành công.

- [Checks.cs](https://github.com/lekkmphi/KeyLens/blob/windows-v1.1.2/windows/KeyLens/Checks.cs) tạo menu Win32 nhiều cấp, thử phím nằm trong nhãn lệnh, kiểm tra dữ liệu mặc định khi thiếu menu, đọc HTML mẫu và giữ trường JSON bổ sung.
- Kiểm tra tìm kiếm không dấu, tổ hợp phím chứa dấu cộng, nhóm thu gọn, ghim và đóng bảng, mô phỏng nhả Ctrl và Alt riêng lẻ, lưu lựa chọn, xóa nội dung tìm kiếm khi đóng, lưu cài đặt và tải lại.
- Đã xem ảnh giao diện kết xuất từ cửa sổ thử. Chưa thử trực tiếp trên Photoshop, chưa xác nhận tương tác khay hệ thống hoặc nhiều màn hình trên mọi cấu hình Windows.

Để dựng lại, dùng bản sao mới của nhánh `feature/windows-port` trên Windows với .NET 10 SDK, PowerShell và Inno Setup 6. Chạy `./windows/build.ps1` từ thư mục gốc. Bộ cài và tệp kiểm tra nằm trong `artifacts/installer`. Xem [quy trình tự động](https://github.com/lekkmphi/KeyLens/blob/windows-v1.1.2/.github/workflows/windows.yml).

## macOS 1.1.1

Sau khi giải nén PKG, tập lệnh đối chiếu từng byte của `Contents/Resources/LICENSE.txt` và `NOTICE.txt` với mã nguồn trước khi tạo tệp SHA-256.

Đạt 26/26 bài kiểm thử trên Apple Silicon. Hai bài bổ sung kiểm tra mặc định Esc, lưu tùy chọn, tự ghim, hủy đăng ký và trường hợp Esc đang bận bằng đối tượng mô phỏng. Tập lệnh [package_macos.sh](../Scripts/package_macos.sh) đã dựng cho Intel và Apple Silicon, kiểm tra chữ ký ad hoc của ứng dụng và đối chiếu tệp thực thi trong gói sau khi giải nén. Chưa chạy trực tiếp trên máy Intel hay macOS 13. Gói chưa được Apple công chứng.

Chạy `./Scripts/package_macos.sh` trên Mac để tạo tệp PKG và mã SHA-256 trong `dist/`. Xem [mã nguồn macOS 1.1.1](https://github.com/lekkmphi/KeyLens/tree/v1.1.1).

### Kiểm tra thủ công hai cách đóng

1. Mở bảng bằng phím trên từng nền tảng. Thả toàn bộ phím sau khi thấy bảng. Bảng cần giữ nguyên đến khi nhấn Esc hoặc nhấp nút đóng.
2. Đổi **Đóng bảng** sang chế độ thả phím và mở lại. Thả ⌘ trên Mac hoặc một trong hai phím Ctrl và Alt trên Windows. Kiểm tra cả thao tác ghim trước khi thả.
3. Khởi động lại ứng dụng để kiểm tra lựa chọn đã lưu. Khi KeyLens đóng bảng, kiểm tra Esc hoạt động lại trong ứng dụng đang dùng.

Các bài tự động dùng trạng thái phím mô phỏng. Chưa xác nhận toàn bộ tổ hợp trên bàn phím thật.

## Lịch sử kiểm thử macOS

### Bản sửa 1.0.1

Đạt 24/24 bài kiểm thử, gồm sáu bài mới trong [LibraryTests.swift](../Tests/KeyLensTests/LibraryTests.swift). Hai bài đầu đã thất bại trên mã 1.0.0 trước khi sửa.

| Trường hợp | Kết quả cần giữ |
| --- | --- |
| Chỉ thay trường `note` bên ngoài | Chặn lưu, giữ tệp và trạng thái, cho phép lưu sau khi tải lại |
| Nhập trường lồng nhau, số lớn, ký tự thoát | Bản ghi nhập và tệp nguồn giữ nguyên sau khi thêm, xóa mục khác |
| Thay khoảng trắng hai lần liên tiếp | Chặn nhập hoặc xóa trên dữ liệu cũ, giữ lại mục ẩn |
| Mảng rỗng xuất hiện hoặc tệp bị xóa | Nhận ra khác biệt giữa tệp chưa có và tệp chứa `[]` |
| Hai thư viện cùng mở một tệp | Bản mở sau không ghi đè thay đổi chưa tải lại |
| Hai bản ghi cùng định danh, khác ghi chú | Nhập trùng không ghi tệp, xóa nhập nhằng bị chặn, cả hai ghi chú được giữ |

### Kết quả rà soát bản 1.0.0

| Hạng mục | Kết quả | Phạm vi |
| --- | --- | --- |
| Bộ kiểm thử trong kho | 18/18 đạt | Swift Testing, bao gồm 3 giá trị độ trễ trong cùng một bài |
| 5 phép thử bổ sung ở bản sao tạm | 5/5 tái hiện hành vi đã nêu | KL-01, KL-02, KL-04, KL-07 và KL-08 trong [báo cáo](RA-SOAT-MA-NGUON.md) |
| Đóng gói từ các tệp nguồn đã chọn | Đạt | Dựng mới ở thư mục riêng, không dùng bản ứng dụng có sẵn |
| Kiểm tra chữ ký cục bộ | Đạt | Chữ ký ad hoc, chưa công chứng bởi Apple |
| Kiểm tra đích chạy và liên kết | Đạt | arm64, đích tối thiểu macOS 13.0, chỉ liên kết thư viện hệ thống |
| Kiểm tra chế độ đồng thời nghiêm ngặt | Dựng thành công, có cảnh báo | 41 vị trí cảnh báo trên Swift 6.3.1 |
| Cú pháp tập lệnh và Info.plist | Đạt | Hai tập lệnh Bash và tệp thông tin ứng dụng |

Năm phép thử bổ sung xác nhận hành vi hiện tại trên bản sao dùng một lần. Chúng không nằm trong 18 bài kiểm thử của kho và không phải bằng chứng các lỗi đã được sửa. Máy kiểm thử dùng Apple Silicon. Chưa chạy trực tiếp trên macOS 13 hay máy Intel.

## Tự chạy lại trên macOS

Dùng một thư mục mới có mã nguồn, Xcode hoặc Command Line Tools cùng Swift 6 và Swift Testing. Bản ứng dụng dùng tệp khai báo gói Swift 5.9. Phiên bản macOS tối thiểu của thư viện kiểm thử có thể cao hơn phiên bản tối thiểu của ứng dụng.

```sh
bash -n build_app.sh
bash -n Scripts/test.sh
plutil -lint Resources/Info.plist
./Scripts/test.sh
./build_app.sh
codesign --verify --strict --verbose=2 KeyLens.app
otool -L KeyLens.app/Contents/MacOS/KeyLens
otool -l KeyLens.app/Contents/MacOS/KeyLens | grep minos
```

Tập lệnh dựng ghi vào `KeyLens.app` trong thư mục hiện tại của dự án. Thoát ứng dụng nếu đang chạy từ đúng thư mục đó. Khi kiểm tra một bản đã cài, nên dùng bản sao mã nguồn riêng để không thay thế ứng dụng đang sử dụng.

Để xem ảnh bảng mẫu hai ngôn ngữ, chạy `KEYLENS_PREVIEW=1 ./Scripts/test.sh`. Hai tệp `.build/overlay-en.png` và `.build/overlay-vi.png` chứa lệnh giả lập. Để kiểm tra cảnh báo cho quá trình nâng cấp Swift, chạy `swift build --disable-automatic-resolution -Xswiftc -strict-concurrency=complete`. Số cảnh báo có thể thay đổi theo SDK và phiên bản trình biên dịch.

## Phạm vi tự động trên macOS

| Tệp | Nội dung |
| --- | --- |
| [ActivationTests.swift](../Tests/KeyLensTests/ActivationTests.swift) | Nhấn hai lần, giữ lần hai, hết thời gian, hủy thao tác và ba độ trễ |
| [LibraryTests.swift](../Tests/KeyLensTests/LibraryTests.swift) | Tách dữ liệu theo ứng dụng, ẩn, hiện lại, đánh dấu, nhập và lưu JSON, xuất Markdown |
| [MenuTranslationTests.swift](../Tests/KeyLensTests/MenuTranslationTests.swift) | Tên lệnh tiếng Việt, đường dẫn menu con, giữ nguyên lệnh tự đặt, di chuyển dữ liệu bản cũ |
| [OverlayTests.swift](../Tests/KeyLensTests/OverlayTests.swift) | Dựng bảng ngoài màn hình và kiểm tra kích thước khi chuyển ngôn ngữ. Chưa so sánh từng điểm ảnh |
| [ScannerTests.swift](../Tests/KeyLensTests/ScannerTests.swift) | Biểu tượng phím, phím chức năng và quy tắc bổ trợ của menu macOS |
| [TraversalTests.swift](../Tests/KeyLensTests/TraversalTests.swift) | Menu con, mã định danh khi trùng tên, hủy quét và cây mô phỏng 10.000 dấu trang |

## Kiểm tra thủ công trước khi phát hành macOS

Dùng tài liệu trống và dữ liệu mẫu. Không đưa mật khẩu, tên tệp thật hay nội dung riêng tư vào ảnh chụp, báo cáo hoặc kho mã.

| Tình huống | Thao tác | Kết quả cần thấy |
| --- | --- | --- |
| Quyền Trợ năng | Khởi chạy lần đầu, quan sát trước và sau khi cấp quyền | Trạng thái đúng, thao tác kích hoạt hoạt động sau khi cấp quyền |
| Hủy kích hoạt | Trong chế độ Thả phím ⌘, nhấn hai lần rồi giữ ⌘ trong TextEdit. Thử thêm Shift, phím thường hoặc nhấp bên ngoài | Bảng đóng và không tự mở lại khi chỉ thả Shift |
| Giữ một lần | Thử lần lượt 1,0, 1,5 và 2,0 giây | Hiện khi đạt độ trễ và đóng theo chế độ đã chọn |
| Ghim và Esc | Dùng chế độ Nhấn Esc, thả ⌘, chuyển ứng dụng rồi nhấn Esc | Đóng đúng bảng. Esc trở về ứng dụng sau khi đóng |
| Secure Input | Dùng tùy chọn nhập bảo mật của Terminal trong phiên thử, không gõ dữ liệu nhạy cảm | Bảng ghim đóng, không kích hoạt lại đến khi chế độ bảo mật tắt |
| Thực thi lệnh | Chọn lệnh tạo tài liệu mới trong TextEdit. Thử lại từ bảng đã ghim khi ứng dụng khác ở phía trước | Chỉ thực hiện khi đúng ứng dụng và lệnh còn hợp lệ |
| Dấu trang lớn | Mở trình duyệt với dữ liệu mẫu và quét lại | Có giới hạn quét, kết quả thiếu cần được báo. Xem KL-04 |
| Chuyển ngôn ngữ | Chọn tiếng Việt, xem nhóm Tệp và Chỉnh sửa, rồi xuất Markdown | Tên nhóm và lệnh nhất quán, phím tắt không đổi, lệnh tự đặt được giữ nguyên |
| Danh sách bỏ qua | Thêm một ứng dụng thử, kiểm tra kích hoạt rồi bỏ khỏi danh sách | Không mở bảng trong lúc bị loại trừ |
| Mở khi đăng nhập | Trên tài khoản thử, bật, kiểm tra sau đăng nhập, rồi tắt lại | Trạng thái khớp với mục đăng nhập của macOS |

Các bước cần quyền hệ thống hoặc đăng nhập lại chưa được thực hiện trong lần rà soát này. Xem [quyền riêng tư](../PRIVACY.md) trước khi đính kèm dữ liệu chẩn đoán.
