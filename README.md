# KeyLens

![Biểu tượng bàn phím và kính lúp](docs/keylens.png)

KeyLens is an offline shortcut viewer for macOS and Windows. Both editions include English and Vietnamese labels.

| Hệ điều hành | Tải bộ cài | Mở bảng phím tắt |
| --- | --- | --- |
| macOS 13+, Intel và Apple Silicon | [KeyLens 1.0.2 · .pkg](https://github.com/lekkmphi/KeyLens/releases/tag/v1.0.2) | Nhấn ⌘ hai lần và giữ lần thứ hai |
| Windows 10 22H2 hoặc 11, x64 | [KeyLens 1.1.0 · .exe](https://github.com/lekkmphi/KeyLens/releases/tag/windows-v1.1.0) | Nhấn Ctrl + Alt + Space |

**Windows 1.1.0** · Bấm tiêu đề nhóm để thu gọn. Gõ tên lệnh tiếng Việt có dấu hoặc không dấu, tiếng Anh hay tổ hợp phím vào ô tìm kiếm. Mở bánh răng để chọn giao diện và số cột.

![KeyLens trên Windows với phím mặc định của Photoshop](docs/windows-dark.png)

**Windows** · [Mã nguồn và hướng dẫn cài đặt trên nhánh Windows](https://github.com/lekkmphi/KeyLens/tree/feature/windows-port/windows). The per-user installer bundles the .NET runtime. The Windows edition uses a registered hotkey and a system tray icon. It includes offline reference shortcuts for apps with incomplete menus. Both installers are unsigned. Check the SHA-256 file on each release page.

**Photoshop trên Windows** · Bản 1.1.0 phân biệt phím đọc từ menu và 105 phím mặc định có tên tiếng Việt. Nếu đã đổi phím, hãy [mở bảng phím xuất từ Photoshop](https://github.com/lekkmphi/KeyLens/blob/feature/windows-port/windows/README.md#photoshop).

**macOS** · The following instructions and review documents cover the Swift app. It uses AppKit, SwiftUI and Apple system APIs. The Swift package has no dependencies.

**Tài liệu tiếng Việt** · [Rà soát mã nguồn và các lỗi còn mở](docs/RA-SOAT-MA-NGUON.md) · [Quyền riêng tư](PRIVACY.md) · [Kiểm thử và đóng gói](docs/KIEM-THU.md)

## Cài đặt trên macOS

Tải [KeyLens 1.0.2 cho macOS](https://github.com/lekkmphi/KeyLens/releases/download/v1.0.2/KeyLens-1.0.2-macOS-universal.pkg) và [tệp kiểm tra SHA-256](https://github.com/lekkmphi/KeyLens/releases/download/v1.0.2/KeyLens-1.0.2-macOS-universal.pkg.sha256) vào cùng thư mục. Bộ cài dùng chung cho Mac Intel và Apple Silicon, yêu cầu macOS 13 trở lên.

1. Trong thư mục tải về, chạy `shasum -a 256 -c KeyLens-1.0.2-macOS-universal.pkg.sha256`. Chỉ tiếp tục nếu kết quả là `OK`.
2. Thoát KeyLens nếu đang chạy. Mở tệp `.pkg` và làm theo hướng dẫn của Trình cài đặt. Gói đặt ứng dụng ở `/Applications/KeyLens.app`.
3. Mở KeyLens từ thư mục Ứng dụng và cấp quyền Trợ năng nếu macOS yêu cầu. Nếu đang dùng bản tự dựng ở vị trí khác, chỉ mở một bản cùng lúc.

Gói cài đặt chưa có chữ ký Developer ID Installer và chưa được Apple công chứng. macOS có thể chặn mở gói. Có thể tự dựng từ mã nguồn theo hướng dẫn dưới đây. Không cần tắt tính năng bảo vệ của hệ thống.

**Editing the library in 1.0.1** — KeyLens preserves extra fields in UTF-8 JSON objects. If the file changes outside the app, use **Reload**, review the new content, then retry. Remove custom shortcuts in the app if you also want their hidden and bookmark references removed.

## Build and launch

The [universal installer](https://github.com/lekkmphi/KeyLens/releases/tag/v1.0.2) installs KeyLens in Applications on Intel and Apple Silicon Macs. The package is unsigned and not notarized. To reproduce the installer locally, run `./Scripts/package_macos.sh`. The package and its checksum are written to `dist/`. This does not replace a running development build.

Use a Mac with Xcode 15 or later or the equivalent Command Line Tools, including Swift 5.9 or later. With the toolchain already installed, the build works offline.

```sh
./build_app.sh
open ./KeyLens.app
```

The script builds an optimized executable for the current Mac, draws the icon locally, assembles the bundle, signs it ad hoc, and verifies the signature. Quit any running copy before rebuilding. For a stable installation, move the app to Applications before granting permissions or enabling login at startup. A rebuild or move may require granting Accessibility again. To use an existing local signing identity, set `CODE_SIGN_IDENTITY` when running the script. The app is not notarized.

1. Open the **⌘** menu bar icon and choose **Settings → General**. Settings opens automatically if Accessibility is missing.
2. Select **Open System Settings** and enable KeyLens under **Privacy & Security → Accessibility**. macOS controls this permission. If the app is missing, add the built bundle with the **+** button. If necessary, quit and reopen the app.
3. Switch to an app such as TextEdit. Tap **⌘** twice within 0.45 seconds and hold the second press for 0.2 seconds. Release to close.

## Using the panel

- **Activation** also supports holding ⌘ alone for 1.0, 1.5 or 2.0 seconds. Other modifiers, key activity, outside clicks or a change of frontmost app cancel an unpinned gesture. Clicks inside the overlay operate its controls.
- **Pin** keeps the panel open after ⌘ is released. Press Esc, click the pin again or click the close button to dismiss it. **Show Shortcuts** in the status menu opens a pinned panel. If another utility reserves Esc, pinning may be unavailable.
- Click a **group name** to expand or collapse it. Hover or right-click a row to **bookmark** or **hide** it. Bookmarks also appear in their original group. Restore a hidden row under **My Shortcuts → Hidden**.
- Click an enabled menu command to close the panel and run its Accessibility press action. The same app must still be in front. If the command was removed, renamed, disabled or changed, refresh the list. No keystrokes are simulated.
- Use **Scan again** to bypass the short-lived cache. **Export to Markdown** writes the visible set of shortcuts, including custom entries and collapsed groups, once per command. Hidden rows are excluded. Choose a local destination.
- **Appearance** controls the theme, font size, column count and alternating row colors. The number of columns adapts to the available screen width.
- Choose English or Tiếng Việt in **General**. With Tiếng Việt selected, a built-in offline dictionary translates known English menu groups, commands and submenu paths. Hover over a translated row to see its original name. Bookmarks, hidden rows and Markdown exports follow the same choice. English displays the original menu text. Unknown labels and custom titles are preserved. The selected app, its menu commands and the key combinations are unchanged.

## Tiếng Việt

Trong **Cài đặt chung → Ngôn ngữ**, chọn **Tiếng Việt**. KeyLens dịch tên lệnh ngay trên máy, kể cả khi Chrome dùng tiếng Anh. Ví dụ, **File → New Tab** hiển thị thành **Tệp → Mở thẻ mới**. Rê chuột lên lệnh để xem tên gốc. Các lệnh chưa khớp từ điển hoặc quy tắc dịch và tên phím tắt tự đặt vẫn giữ nguyên.

Khi khởi chạy lần đầu, KeyLens sao chép cài đặt, dấu trang, mục đã ẩn và tệp phím tắt từ MyKeyClu nếu có. Dữ liệu đã có trong KeyLens được giữ nguyên. macOS có thể yêu cầu cấp lại quyền **Trợ năng** cho KeyLens. Nếu muốn mở ứng dụng khi đăng nhập, hãy kiểm tra tùy chọn này trong **Cài đặt chung**.

Từ bản 1.0.1, KeyLens giữ trường bổ sung như `note` khi lưu JSON UTF-8. Nếu tệp đã thay đổi bên ngoài, hãy chọn **Phím tắt của tôi → Tải lại**, xem nội dung mới rồi thử lại thao tác vừa bị chặn. Khi nhiều bản ghi trùng cùng một phím tắt, KeyLens yêu cầu kiểm tra tệp trước khi xóa.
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
