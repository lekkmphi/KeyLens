import ApplicationServices
import ServiceManagement
import SwiftUI

struct GeneralSettings: View {
    @ObservedObject var preferences: Preferences
    @ObservedObject var language: LocalizationManager
    @State private var trusted = AXIsProcessTrusted()
    @State private var login = SMAppService.mainApp.status
    @State private var loginError = false

    var body: some View {
        Form {
            Section {
                Picker(language("Language", "Ngôn ngữ"), selection: $language.language) {
                    Text("English").tag(Language.en)
                    Text("Tiếng Việt").tag(Language.vi)
                }
                Toggle(language("Launch at login", "Mở khi đăng nhập"), isOn: Binding(
                    get: { login == .enabled || login == .requiresApproval }, set: setLogin
                ))
                if login == .requiresApproval {
                    Button(language("Approve in Login Items…", "Cho phép trong Mục đăng nhập…")) {
                        SMAppService.openSystemSettingsLoginItems()
                    }
                }
                if loginError {
                    Text(language("Couldn’t change login items. Open the app from Applications and try again.",
                                  "Không thể thay đổi mục đăng nhập. Mở ứng dụng từ thư mục Ứng dụng rồi thử lại."))
                        .foregroundStyle(.orange).font(.callout)
                }
            } footer: {
                if language.language == .vi {
                    Text("KeyLens dịch các lệnh tiếng Anh có trong từ điển ngay trên máy. Rê chuột lên lệnh để xem tên gốc.")
                }
            }
            Section {
                Picker(language("Activation", "Cách kích hoạt"), selection: $preferences.mode) {
                    Text(language("Double-tap and hold ⌘", "Nhấn hai lần và giữ ⌘")).tag(ActivationMode.doubleTap)
                    Text(language("Hold ⌘", "Nhấn giữ ⌘")).tag(ActivationMode.singleHold)
                }
                if preferences.mode == .singleHold {
                    Picker(language("Hold delay", "Thời gian giữ"), selection: $preferences.holdDelay) {
                        ForEach([1.0, 1.5, 2.0], id: \.self) { delay in
                            Text(String(format: "%.1f s", delay)).tag(delay)
                        }
                    }.pickerStyle(.segmented)
                }
                Picker(language("Close panel", "Đóng bảng"), selection: $preferences.dismissMode) {
                    Text(language("Press Esc", "Nhấn Esc")).tag(DismissMode.escape)
                    Text(language("Release ⌘", "Thả phím ⌘")).tag(DismissMode.release)
                }.pickerStyle(.segmented)
            } footer: {
                Text(preferences.dismissMode == .escape
                     ? language("Once the panel opens, release ⌘. Press Esc to close it.",
                                "Khi bảng hiện ra, bạn có thể thả ⌘. Nhấn Esc để đóng bảng.")
                     : language("Release ⌘ to close the panel. Pin it to keep it open.",
                                "Thả ⌘ để đóng bảng. Chọn Ghim nếu muốn giữ bảng mở."))
            }
            Section {
                HStack {
                    Image(systemName: trusted ? "checkmark.circle.fill" : "exclamationmark.triangle.fill")
                        .foregroundStyle(trusted ? Color.green : Color.orange)
                    Text(language("Accessibility", "Trợ năng"))
                    Spacer()
                    if trusted {
                        Text(language("Allowed", "Đã cấp quyền")).foregroundStyle(.secondary)
                    } else {
                        Button(language("Open System Settings…", "Mở Cài đặt hệ thống…"), action: requestPermission)
                            .buttonStyle(.borderedProminent)
                    }
                }
            } footer: {
                Text(language("KeyLens needs Accessibility to detect ⌘ and read menu commands. It never reads typed characters.",
                              "KeyLens cần quyền Trợ năng để nhận biết phím ⌘ và đọc lệnh trên trình đơn. Ứng dụng không đọc ký tự bạn nhập."))
            }
        }
        .formStyle(.grouped)
        .onReceive(NotificationCenter.default.publisher(for: NSApplication.didBecomeActiveNotification)) { _ in
            refresh()
        }
        .task {
            while !Task.isCancelled {
                refresh()
                if trusted { return }
                try? await Task.sleep(nanoseconds: 1_000_000_000)
            }
        }
    }

    private func refresh() {
        trusted = AXIsProcessTrusted()
        login = SMAppService.mainApp.status
    }

    private func requestPermission() {
        let options = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: true] as CFDictionary
        trusted = AXIsProcessTrustedWithOptions(options)
        if !trusted, let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility") {
            NSWorkspace.shared.open(url)
        }
    }

    private func setLogin(_ enabled: Bool) {
        loginError = false
        do {
            if enabled { try SMAppService.mainApp.register() }
            else { try SMAppService.mainApp.unregister() }
        } catch { loginError = true }
        refresh()
    }
}

struct AppearanceSettings: View {
    @ObservedObject var preferences: Preferences
    @ObservedObject var language: LocalizationManager

    var body: some View {
        Form {
            Section {
                Picker(language("Theme", "Giao diện"), selection: $preferences.theme) {
                    Text(language("System", "Hệ thống")).tag(Theme.system)
                    Text(language("Light", "Sáng")).tag(Theme.light)
                    Text(language("Dark", "Tối")).tag(Theme.dark)
                }.pickerStyle(.segmented)
                Stepper(language("Font size", "Cỡ chữ") + "    \(preferences.fontSize) pt",
                        value: $preferences.fontSize, in: 11...18)
                Picker(language("Columns", "Số cột"), selection: $preferences.columns) {
                    ForEach(1...5, id: \.self) { n in Text(String(n)).tag(n) }
                }.pickerStyle(.segmented)
                Toggle(language("Alternating row colors (Zebra)", "Tô màu xen kẽ các dòng (Zebra)"), isOn: $preferences.zebra)
            } footer: {
                Text(language("The number of columns adapts to fit smaller screens.",
                              "Số cột tự điều chỉnh để vừa với màn hình nhỏ."))
            }
            Section(language("Preview", "Xem trước")) {
                let sample = [language("New Window", "Cửa sổ mới"), language("Open…", "Mở…"), language("Save", "Lưu")]
                VStack(spacing: 1) {
                    ForEach(sample.indices, id: \.self) { i in
                        HStack {
                            Text(sample[i]).font(.system(size: CGFloat(preferences.fontSize)))
                            Spacer()
                            KeyCap(keys: ["⌘N", "⌘O", "⌘S"][i], size: CGFloat(preferences.fontSize))
                        }.padding(.horizontal, 9).frame(height: CGFloat(preferences.fontSize + 16))
                            .background(.primary.opacity(preferences.zebra && i.isMultiple(of: 2) ? 0.055 : 0),
                                        in: RoundedRectangle(cornerRadius: 6))
                    }
                }
            }
        }.formStyle(.grouped)
    }
}
