# KeyLens

[![GPL-3.0-only](docs/gpl-3.0.svg)](LICENSE) · Copyright © 2026 Lekimphi

<img src="docs/keylens.png" alt="Kính lúp phóng to phím K trên bàn phím" width="88" align="right">

Tra cứu phím tắt của ứng dụng đang dùng trên **macOS và Windows**. KeyLens dịch tên lệnh sang tiếng Việt ngay trên máy. Bạn có thể đánh dấu lệnh hay quên, ẩn lệnh đã thuộc và xuất danh sách ra Markdown.

Offline keyboard shortcut viewer for macOS and Windows, with Vietnamese and English labels. [English quick start](#english-quick-start)

## Tải bộ cài

| Hệ điều hành | Tải trực tiếp | Kiểm tra | Mở bảng |
| --- | --- | --- | --- |
| Windows 10 22H2 hoặc 11, x64 | **[KeyLens 1.1.3 · EXE](https://github.com/lekkmphi/KeyLens/releases/download/windows-v1.1.3/KeyLens-1.1.3-Windows-x64-Setup.exe)** | [SHA-256](https://github.com/lekkmphi/KeyLens/releases/download/windows-v1.1.3/KeyLens-1.1.3-Windows-x64-Setup.exe.sha256) | `Ctrl + Alt + Space` |
| macOS 13 trở lên, Intel và Apple Silicon | **[KeyLens 1.1.2 · PKG](https://github.com/lekkmphi/KeyLens/releases/download/v1.1.2/KeyLens-1.1.2-macOS-universal.pkg)** | [SHA-256](https://github.com/lekkmphi/KeyLens/releases/download/v1.1.2/KeyLens-1.1.2-macOS-universal.pkg.sha256) | Nhấn ⌘ hai lần và giữ lần thứ hai |

[Cài đặt và nâng cấp](#cài-đặt-và-nâng-cấp) · [Lịch sử thay đổi](CHANGELOG.md) · [Tất cả bản phát hành](https://github.com/lekkmphi/KeyLens/releases) · [Quyền riêng tư](PRIVACY.md)

**Khi nâng cấp**, thoát KeyLens từ thanh menu hoặc khay hệ thống. Nếu có phím tự đặt, hãy [sao lưu thư viện](#phím-tắt-cá-nhân) trước khi cài. KeyLens không tự tải bản cập nhật. Chọn đúng tệp theo hệ điều hành, tránh tải nhầm gói mã nguồn ZIP.

## Có gì mới

**Giới thiệu / About Us** hiển thị tác giả **Lekimphi**, phiên bản đang dùng và liên kết đến [KeyLens trên GitHub](https://github.com/lekkmphi/KeyLens). Mở **Cài đặt → Giới thiệu** hoặc chọn **Giới thiệu** từ biểu tượng KeyLens trên thanh menu Mac hay khay hệ thống Windows. Chọn **GPL-3.0-only** để đọc giấy phép ngoại tuyến. Chọn liên kết GitHub để mở trình duyệt mặc định.

<details>
<summary>Xem trang Giới thiệu trên macOS và Windows</summary>

<img src="docs/macos-about.png" width="626" alt="Trang Giới thiệu của KeyLens trên macOS ở chế độ tối">

![Trang Giới thiệu trong Cài đặt trên Windows](docs/windows-about.png)

</details>

**KeyLens phát hành theo GPL-3.0-only dưới tên Lekimphi.** Đọc giấy phép ngoại tuyến từ **Giấy phép…** ở thanh menu Mac hoặc **Cài đặt → Giấy phép · GPLv3** trên Windows. Tải mã nguồn tương ứng với [macOS 1.1.2](https://github.com/lekkmphi/KeyLens/archive/refs/tags/v1.1.2.zip) hoặc [Windows 1.1.3](https://github.com/lekkmphi/KeyLens/archive/refs/tags/windows-v1.1.3.zip).

**Thả phím để tiếp tục xem, nhấn Esc để đóng.** Đây là mặc định trên cả hai nền tảng, kể cả khi nâng cấp. Bạn có thể đổi trong **Cài đặt → Cài đặt chung → Đóng bảng**.

| Lựa chọn | macOS | Windows |
| --- | --- | --- |
| Nhấn Esc | Bảng tự ghim sau khi kích hoạt bằng ⌘ | Bảng tự ghim sau khi nhấn Ctrl + Alt + Space |
| Thả phím | Đóng khi thả ⌘ | Đóng khi thả Ctrl hoặc Alt. Chỉ thả Space vẫn giữ bảng mở |

Trên Windows, chọn **Áp dụng và đóng**. Lựa chọn áp dụng từ lần gọi bằng phím tiếp theo. Mở từ thanh menu hoặc khay hệ thống luôn giữ bảng mở. Nếu Esc đang được ứng dụng khác dùng, nhấp ×.

**Windows** chia lệnh thành các nhóm có thể thu gọn. Nhấp vào bánh răng góc dưới bên trái để chọn giao diện hệ thống, sáng hoặc tối, cỡ chữ 13–17, số cột tự động hoặc 1–4 và màu hàng xen kẽ. Màn hình hẹp có thể hiển thị ít cột hơn.

Trên **macOS**, tìm biểu tượng bàn phím có kính lúp trên thanh menu để vào Cài đặt.

![KeyLens Windows với 105 phím mặc định Photoshop và 13 phím Windows trong giao diện tối](docs/windows-dark.png)

<details>
<summary>Xem giao diện sáng và cài đặt trên Windows</summary>

![Bảng phím tắt sáng với dữ liệu mẫu Photoshop](docs/windows-light.png)

![Cài đặt giao diện, ngôn ngữ, cỡ chữ và số cột](docs/windows-settings.png)

</details>

## Cài đặt và nâng cấp

Tải cả bộ cài và tệp `.sha256` cùng hàng vào một thư mục. Nếu mã không khớp, dừng cài đặt và tải lại từ [GitHub Releases](https://github.com/lekkmphi/KeyLens/releases). Hai bộ cài chưa ký bằng chứng thư phát hành. Gói PKG chưa được Apple công chứng. Không cần tắt các tính năng bảo vệ hệ thống.

### Windows

1. Mở PowerShell tại thư mục tải về và chạy đoạn sau. Chỉ tiếp tục khi kết quả là `True`.

   ```powershell
   $file = 'KeyLens-1.1.3-Windows-x64-Setup.exe'
   $expected = ((Get-Content "$file.sha256" -Raw) -split '\s+')[0]
   (Get-FileHash $file -Algorithm SHA256).Hash -eq $expected
   ```

2. Chạy tệp EXE. Bộ cài đã có .NET và mặc định cài vào `%LOCALAPPDATA%\Programs\KeyLens` cho người dùng hiện tại. Có thể chọn khởi động cùng Windows.
3. Mở KeyLens từ Start, chuyển sang ứng dụng muốn tra cứu rồi nhấn **Ctrl + Alt + Space**. Nếu tổ hợp này đang bận, nhấp đúp biểu tượng KeyLens ở khay hệ thống. Thả tổ hợp phím để tiếp tục xem. Nhấn **Esc** để đóng.
4. Thử nhập `bien doi tu do`, `Free Transform` hoặc `Ctrl+T` trong ô tìm kiếm khi đang xem Photoshop bằng tiếng Việt. Di chuột lên một dòng để xem nguồn. Chỉ **Menu · Nhấp đúp** cho phép chạy lệnh.

**Photoshop** có thể không cung cấp đầy đủ menu cho Windows. Ảnh mẫu hiển thị 105 phím Photoshop và 13 phím Windows có sẵn. Nếu đã đổi phím, dùng **Edit → Keyboard Shortcuts → Summarize** trong Photoshop rồi mở tệp HTML qua biểu tượng bàn phím của KeyLens. Xem [hướng dẫn Photoshop](https://github.com/lekkmphi/KeyLens/blob/feature/windows-port/windows/README.md#photoshop).

### macOS

1. Mở Terminal trong thư mục chứa hai tệp vừa tải. Chỉ tiếp tục khi kết quả là `OK`.

   ```sh
   shasum -a 256 -c KeyLens-1.1.2-macOS-universal.pkg.sha256
   ```

2. Mở tệp PKG, cài vào `/Applications` và mở KeyLens từ thư mục Ứng dụng. Chỉ chạy một bản KeyLens tại một thời điểm.
3. Trong **Cài đặt hệ thống → Quyền riêng tư & Bảo mật → Trợ năng**, bật quyền cho KeyLens. Sau khi đổi vị trí hoặc cài lại ứng dụng, macOS có thể yêu cầu cấp lại quyền.
4. Trong TextEdit, nhấn ⌘ hai lần nhanh và giữ lần hai. Khi bảng hiện ra, thả ⌘ và nhấn Esc để đóng. Có thể chọn giữ ⌘ một lần với độ trễ 1 giây, 1,5 giây hoặc 2 giây ở **Cài đặt chung**. Chọn **Thả phím ⌘** nếu chỉ muốn xem trong lúc giữ phím.
5. Nhấp một lần để chạy lệnh menu đang khả dụng. Nếu bảng không hiện, kiểm tra quyền Trợ năng, danh sách ứng dụng bị bỏ qua và trạng thái Secure Input.

## Phím tắt cá nhân

Trong **Phím tắt của tôi**, bạn có thể thêm thủ công hoặc nhập tệp JSON. Mục tự tạo chỉ dùng để tra cứu. Chọn tiếng Việt để dịch các lệnh nằm trong từ điển. Tên do bạn đặt và tên chưa có bản dịch được giữ nguyên.

| Nền tảng | Tệp cần sao lưu nếu có | Ví dụ trường `bundleID` |
| --- | --- | --- |
| Windows | `%LOCALAPPDATA%\KeyLens\shortcuts.json` và `preferences.json` trong cùng thư mục | `photoshop`, `chrome` |
| macOS | `~/Library/Application Support/KeyLens/shortcuts.json` | `com.apple.Safari` |

Nếu chỉnh tệp bên ngoài, chọn **Tải lại**, xem kỹ thay đổi rồi mới lưu. KeyLens giữ các trường bổ sung như `note`. Bản cài mới không khôi phục được nội dung đã mất trước đó. Trên Mac, lần chạy đầu có thể sao chép dữ liệu MyKeyClu khi chưa có dữ liệu tương ứng của KeyLens. Trên Windows, có thể nhập thủ công tệp cũ từ `%APPDATA%\KeyLens\shortcuts.json`.

## Giấy phép

**Copyright © 2026 Lekimphi.** Mã nguồn và tài nguyên gốc của KeyLens được phát hành theo [GNU General Public License phiên bản 3](LICENSE) (`GPL-3.0-only`). Bạn có thể sử dụng, sửa đổi và phân phối lại theo các điều khoản của GPLv3. Khi phân phối bản đã sửa, hãy giữ thông báo bản quyền, ghi rõ thay đổi và thực hiện nghĩa vụ cung cấp mã nguồn tương ứng theo giấy phép.

KeyLens is licensed under GNU GPL version 3 only, without warranty. See [LICENSE](LICENSE) and [NOTICE](NOTICE). Third-party components retain their own licenses. Each [release](https://github.com/lekkmphi/KeyLens/releases) provides the corresponding source code and build scripts for its platform and tag.

## Mã nguồn và kiểm thử

| Nền tảng | Mã nguồn | Dựng bộ cài |
| --- | --- | --- |
| macOS | [Nhánh main](https://github.com/lekkmphi/KeyLens/tree/main) · Swift, AppKit, SwiftUI | `./Scripts/package_macos.sh` |
| Windows | [Nhánh feature/windows-port](https://github.com/lekkmphi/KeyLens/tree/feature/windows-port/windows) · .NET 10, WPF | `./windows/build.ps1` trên Windows |

[Kiểm thử và đóng gói](docs/KIEM-THU.md) · [Báo cáo rà soát macOS và các lỗi còn mở](docs/RA-SOAT-MA-NGUON.md) · [Hướng dẫn Windows](https://github.com/lekkmphi/KeyLens/blob/feature/windows-port/windows/README.md)

## English quick start

Open **Settings → About Us** or choose **About Us** from the Mac menu bar or Windows system tray. You can check the installed version, see the author **Lekimphi** and read the GPL offline. Selecting the GitHub link opens [the project](https://github.com/lekkmphi/KeyLens) in your default browser.

The panel stays open after you release the shortcut. Press **Esc** to close. In **Settings → General → Close panel**, choose release mode to close when you release ⌘ on macOS or Ctrl or Alt on Windows.

**Windows 10 22H2 or 11 x64** — Download the [EXE](https://github.com/lekkmphi/KeyLens/releases/download/windows-v1.1.3/KeyLens-1.1.3-Windows-x64-Setup.exe) and [checksum](https://github.com/lekkmphi/KeyLens/releases/download/windows-v1.1.3/KeyLens-1.1.3-Windows-x64-Setup.exe.sha256). Verify the download with the PowerShell command above. Quit the previous version, run the installer, then launch KeyLens from Start. Press **Ctrl + Alt + Space** over the target app. Search by command or key combination. Hover to check the source. Only **Menu · Double-click** can invoke a command.

**macOS 13 or later** — Download the [universal PKG](https://github.com/lekkmphi/KeyLens/releases/download/v1.1.2/KeyLens-1.1.2-macOS-universal.pkg) and [checksum](https://github.com/lekkmphi/KeyLens/releases/download/v1.1.2/KeyLens-1.1.2-macOS-universal.pkg.sha256). Verify with the Terminal command above. Quit KeyLens, install the package, then enable Accessibility. Double-tap ⌘ and hold the second press. Both installers are unsigned. The Mac package is not notarized.

The following development and usage notes cover the macOS edition.

## Build and launch

The [universal installer](https://github.com/lekkmphi/KeyLens/releases/tag/v1.1.2) installs KeyLens in Applications on Intel and Apple Silicon Macs. The package is unsigned and not notarized. To reproduce the installer locally, run `./Scripts/package_macos.sh`. The package and its checksum are written to `dist/`. This does not replace a running development build.

Use a Mac with Xcode 15 or later or the equivalent Command Line Tools, including Swift 5.9 or later. With the toolchain already installed, the build works offline.

```sh
./build_app.sh
open ./KeyLens.app
```

The script builds an optimized executable for the current Mac, draws the icon locally, assembles the bundle, signs it ad hoc, and verifies the signature. Quit any running copy before rebuilding. For a stable installation, move the app to Applications before granting permissions or enabling login at startup. A rebuild or move may require granting Accessibility again. To use an existing local signing identity, set `CODE_SIGN_IDENTITY` when running the script. The app is not notarized.

1. Open the **keyboard and magnifying glass** menu bar icon and choose **Settings → General**. Settings opens automatically if Accessibility is missing.
2. Select **Open System Settings** and enable KeyLens under **Privacy & Security → Accessibility**. macOS controls this permission. If the app is missing, add the built bundle with the **+** button. If necessary, quit and reopen the app.
3. Switch to an app such as TextEdit. Tap **⌘** twice within 0.45 seconds and hold the second press for 0.2 seconds. Release ⌘ once the panel appears. Press Esc to close.

## Using the panel

- **Activation** also supports holding ⌘ alone for 1.0, 1.5 or 2.0 seconds. Other modifiers, key activity, outside clicks or a change of frontmost app cancel an unpinned gesture. Clicks inside the overlay operate its controls.
- The panel is pinned by default. In release mode, **Pin** keeps the current panel open after ⌘ is released. Press Esc, click the pin again or click the close button to dismiss it. **Show Shortcuts** in the status menu opens a pinned panel. If another utility reserves Esc, click × to close.
- Click a **group name** to expand or collapse it. Hover or right-click a row to **bookmark** or **hide** it. Bookmarks also appear in their original group. Restore a hidden row under **My Shortcuts → Hidden**.
- Click an enabled menu command to close the panel and run its Accessibility press action. The same app must still be in front. If the command was removed, renamed, disabled or changed, refresh the list. No keystrokes are simulated.
- Use **Scan again** to bypass the short-lived cache. **Export to Markdown** writes the visible set of shortcuts, including custom entries and collapsed groups, once per command. Hidden rows are excluded. Choose a local destination.
- **Appearance** controls the theme, font size, column count and alternating row colors. The number of columns adapts to the available screen width.
- Choose English or Tiếng Việt in **General**. With Tiếng Việt selected, a built-in offline dictionary translates known English menu groups, commands and submenu paths. Hover over a translated row to see its original name. Bookmarks, hidden rows and Markdown exports follow the same choice. English displays the original menu text. Unknown labels and custom titles are preserved. The selected app, its menu commands and the key combinations are unchanged.
- **Ignored Apps** accepts an application bundle or an identifier. Launch at login is optional and uses `SMAppService.mainApp`. macOS may request approval in Login Items.

## Custom shortcuts

Use **My Shortcuts → Custom** to choose an application, enter a label and a key combination, then select **Add**. To merge a JSON array, use **Import JSON**. Here is an example for Safari.

```json
[
  { "bundleID": "com.apple.Safari", "title": "Scroll down one screen", "keys": "Space" },
  { "bundleID": "com.apple.Safari", "title": "Scroll up one screen", "keys": "⇧Space" }
]
```

See `Resources/shortcuts.example.json` for a ready-to-import file. Entries are matched by bundle identifier, title and keys. Exact duplicates are skipped. Custom rows are reference-only because they have no Accessibility menu element. They can still be bookmarked, hidden and exported.

The app creates `~/Library/Application Support/KeyLens/shortcuts.json` on the first save. Use **Show file** to find it and **Reload** after editing it. Files must be local, with at most 5,000 entries and 2,000,000 bytes. Use single-line labels up to 240 characters and key descriptions up to 64 characters. Invalid imports fail as a unit. Reload any external changes before saving from the app.

## Privacy and scanning limits

- There are no update checks, network clients, telemetry, third-party libraries or external services. The app uses macOS Accessibility, local files, preferences and system dialogs. Use a folder outside cloud-sync services to keep exports solely on this Mac.
- The event monitors accept modifier changes and mouse-down notifications. While a gesture is active, the app checks the system's elapsed time since anonymous key activity about once per display frame. It receives no ordinary key-down or key-up events for activation. It never reads key characters, logs keystrokes, asks for focused controls or reads password fields. A temporary Carbon Esc hot key exists only while pinned.
- Secure Input blocks activation, stops scanning and closes an open overlay, including a pinned one. Some terminals and password managers keep Secure Input enabled beyond a single field.
- Only the menu bar hierarchy is queried. Scans run on a serial background queue, with bounded batches, depth, per-group budgets and a 2.5-second overall time budget between AX calls. Browser bookmarks and history have stricter limits. Some applications expose incomplete or dynamic menus. Large or slow menus can produce partial results.
- Up to six snapshots are cached in memory by bundle identifier and checked against the process ID, with a 12-second reuse window. Menu metadata is written to local preferences only for user-selected bookmarks and hidden entries. Preferences also store the language, display options, activation settings and ignored bundle identifiers. Markdown is written only on explicit export.

## Verification

With a Swift 6 toolchain that includes Swift Testing, run the following from the project directory.

```sh
./Scripts/test.sh
codesign --verify --strict KeyLens.app
```

The test script locates the testing framework shipped with the standalone Command Line Tools or uses Xcode's standard paths. The installed testing framework may require a newer macOS version than the app. Tests use temporary files, isolated preferences and an offscreen sample panel. To also render English and Vietnamese sample panels under `.build`, run `KEYLENS_PREVIEW=1 ./Scripts/test.sh`.

For a live check after granting Accessibility, try each gesture in TextEdit, interrupt a hold with another modifier, pin and dismiss with Esc, and click a harmless command such as **New**. Check that ignoring TextEdit suppresses activation and that Secure Input prevents the panel from appearing. Test login registration separately if you want the app to start with macOS.
