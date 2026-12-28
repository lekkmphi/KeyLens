import SwiftUI
import UniformTypeIdentifiers

struct AppField: View {
    @Binding var bundleID: String
    @ObservedObject var language: LocalizationManager

    var body: some View {
        HStack {
            TextField("com.apple.Safari", text: $bundleID)
                .accessibilityLabel(language("Bundle identifier", "Mã định danh ứng dụng"))
            Button(language("Choose app…", "Chọn ứng dụng…")) {
                let dialog = NSOpenPanel()
                dialog.allowedContentTypes = [.applicationBundle]
                dialog.canChooseDirectories = false
                dialog.directoryURL = URL(fileURLWithPath: "/Applications")
                if dialog.runModal() == .OK, let url = dialog.url,
                   (try? ShortcutLibrary.requireLocal(url)) != nil,
                   let id = Bundle(url: url)?.bundleIdentifier { bundleID = id }
            }
        }
    }
}

struct LibrarySettings: View {
    @ObservedObject var library: ShortcutLibrary
    @ObservedObject var language: LocalizationManager
    @State private var draft = CustomShortcut(bundleID: "", title: "", keys: "")
    @State private var hidden = false
    @State private var failure: LibraryError?
    @State private var imported: Int?

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            Picker("", selection: $hidden) {
                Text(language("Custom", "Tùy chỉnh") + " (\(library.custom.count))").tag(false)
                Text(language("Hidden", "Đã ẩn") + " (\(library.hidden.count))").tag(true)
            }.labelsHidden().pickerStyle(.segmented)
            if hidden {
                hiddenItems
            } else {
                customItems
            }
        }
        .padding(20)
        .alert(language("Couldn’t update shortcuts", "Không thể cập nhật phím tắt"),
               isPresented: Binding(get: { failure != nil }, set: { if !$0 { failure = nil } })) {
            Button("OK", role: .cancel) {}
        } message: {
            Text(errorDescription)
        }
    }

    private var errorDescription: String {
        switch failure {
        case .ambiguousRemoval:
            return language("Multiple entries match this shortcut. No entries were deleted. Check the duplicates in shortcuts.json, then reload.",
                            "Có nhiều bản ghi trùng phím tắt này. Chưa xóa bản ghi nào. Hãy kiểm tra các mục trùng trong shortcuts.json rồi chọn Tải lại.")
        case .changedOnDisk:
            return language("The shortcut file changed outside KeyLens. Nothing was saved. Click Reload, check the changes and try again.",
                            "Tệp phím tắt đã thay đổi bên ngoài KeyLens. Chưa ghi dữ liệu. Hãy chọn Tải lại, kiểm tra thay đổi rồi thử lại.")
        case .duplicate: return language("This shortcut already exists.", "Phím tắt này đã tồn tại.")
        case .tooLarge: return language("Use at most 5,000 entries and 2 MB.", "Tối đa 5.000 mục và 2 MB.")
        case .unsafeFile: return language("Choose a local file.", "Chọn tệp trên máy.")
        case .invalid:
            return language("Check the JSON format, bundle ID, command name and keys.",
                            "Kiểm tra định dạng JSON, mã ứng dụng, tên lệnh và phím tắt.")
        default:
            return language("Check shortcuts.json and its file permissions, then reload.",
                            "Kiểm tra tệp shortcuts.json và quyền truy cập, sau đó tải lại.")
        }
    }

    private var customItems: some View {
        VStack(alignment: .leading, spacing: 10) {
            AppField(bundleID: $draft.bundleID, language: language)
            HStack {
                TextField(language("Command name", "Tên lệnh"), text: $draft.title)
                TextField(language("Keys (e.g. ⌘K)", "Phím (ví dụ ⌘K)"), text: $draft.keys).frame(width: 146)
                Button(language("Add", "Thêm")) {
                    update {
                        try library.add(draft)
                        draft.title = ""
                        draft.keys = ""
                    }
                }
                .buttonStyle(.borderedProminent)
                .disabled(draft.keys.isEmpty || draft.title.isEmpty || draft.bundleID.isEmpty || library.loadFailed)
            }
            if library.loadFailed {
                Text(errorDescription).font(.caption).foregroundStyle(.orange)
            } else {
                Text(language("Custom shortcuts are for reference. KeyLens never sends keystrokes.",
                              "Phím tắt tùy chỉnh chỉ để tra cứu. KeyLens không gửi thao tác bàn phím."))
                    .font(.callout).foregroundStyle(.secondary)
            }
            List(library.custom) { record in
                HStack {
                    detail(record.title, record.bundleID, record.keys)
                    ToolButton(symbol: "trash", label: language("Delete", "Xóa"), size: 23) {
                        update { try library.remove(record) }
                    }.disabled(library.loadFailed)
                }
            }
            .overlay { if library.custom.isEmpty { empty } }
            .clipShape(RoundedRectangle(cornerRadius: 8))
            HStack {
                Button(language("Import JSON…", "Nhập JSON…"), action: importFile).disabled(library.loadFailed)
                Button(language("Reload", "Tải lại")) { library.reload(); imported = nil }
                Spacer()
                if let count = imported { Text(language("Added \(count)", "Đã thêm \(count)")).foregroundStyle(.secondary) }
                Button(language("Show file", "Hiển thị tệp")) {
                    NSWorkspace.shared.activateFileViewerSelecting([library.url])
                }.disabled(!FileManager.default.fileExists(atPath: library.url.path))
            }
        }
        .textFieldStyle(.roundedBorder)
    }

    private var hiddenItems: some View {
        List(library.hidden) { record in
            HStack {
                detail(language.command(record), record.bundleID, record.keys)
                Button(language("Restore", "Hiện lại")) { library.restore(record) }
            }
        }
        .overlay { if library.hidden.isEmpty { empty } }
        .clipShape(RoundedRectangle(cornerRadius: 8))
    }

    private var empty: some View {
        Text(language("No shortcuts here yet", "Chưa có phím tắt nào")).foregroundStyle(.secondary)
    }

    private func detail(_ title: String, _ id: String, _ keys: String) -> some View {
        HStack {
            VStack(alignment: .leading, spacing: 3) {
                Text(verbatim: title).lineLimit(1).truncationMode(.middle)
                Text(verbatim: id).font(.caption).foregroundStyle(.secondary)
            }
            Spacer()
            KeyCap(keys: keys)
        }.padding(.vertical, 4)
    }

    private func update(_ action: () throws -> Void) {
        imported = nil
        do { try action() }
        catch { failure = error as? LibraryError ?? .unreadable }
    }

    private func importFile() {
        let dialog = NSOpenPanel()
        dialog.allowedContentTypes = [.json]
        guard dialog.runModal() == .OK, let url = dialog.url else { return }
        update { imported = try library.importFile(url) }
    }
}

struct IgnoredAppsSettings: View {
    @ObservedObject var preferences: Preferences
    @ObservedObject var language: LocalizationManager
    @State private var bundleID = ""

    var body: some View {
        VStack(alignment: .leading, spacing: 13) {
            Text(language("KeyLens stays closed when these apps are in front.",
                          "KeyLens sẽ không hiện khi bạn dùng các ứng dụng này.")).foregroundStyle(.secondary)
            HStack {
                AppField(bundleID: $bundleID, language: language)
                Button(language("Add", "Thêm")) {
                    preferences.ignored.insert(bundleID)
                    bundleID = ""
                }.buttonStyle(.borderedProminent)
                    .disabled(!CustomShortcut.validBundle(bundleID) || preferences.ignored.contains(bundleID))
            }.textFieldStyle(.roundedBorder)
            List(preferences.ignored.sorted(), id: \.self) { id in
                HStack {
                    Image(systemName: "app.dashed").foregroundStyle(.secondary)
                    Text(verbatim: id)
                    Spacer()
                    ToolButton(symbol: "minus.circle", label: language("Remove", "Xóa")) {
                        preferences.ignored.remove(id)
                    }
                }
            }
            .overlay {
                if preferences.ignored.isEmpty {
                    Text(language("No ignored apps", "Không có ứng dụng bị bỏ qua")).foregroundStyle(.secondary)
                }
            }
            .clipShape(RoundedRectangle(cornerRadius: 8))
        }.padding(20)
    }
}
