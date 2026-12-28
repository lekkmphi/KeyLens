# KeyLens for Windows (preview)

This folder contains a **native Windows 10/11 desktop port** of KeyLens, built with C# / .NET 8 Windows Forms and Windows UI Automation. It is independent of the macOS Swift implementation. No external NuGet packages, cloud services, telemetry or update requests are used by the app.

## Install

Download `KeyLens-Setup.exe` from the [Windows preview releases](https://github.com/lekkmphi/KeyLens/releases). The unsigned x64 Inno Setup installer includes the .NET 8 runtime, installs for the current user, creates a Start menu shortcut, and offers optional desktop and sign-in shortcuts. Uninstallation removes the application and shortcuts but retains personal settings and library files. CI verifies installation, app initialization and uninstallation before publishing; interactive gestures and UI Automation providers still need manual testing.

## Build

Install the **.NET 8 SDK** on Windows (x64). From the repository root:

```powershell
dotnet publish .\windows\KeyLens.Windows\KeyLens.Windows.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Run `windows\KeyLens.Windows\bin\Release\net8.0-windows\win-x64\publish\KeyLens.Windows.exe`.

The tray icon provides **Show Shortcuts**, **Scan again**, **Export Markdown**, **Settings** and **Exit**. Double-tap **Ctrl** within 450 ms to open the overlay; in Settings you can switch to holding Ctrl alone for 1.0, 1.5 or 2.0 seconds. Right-click a shortcut to bookmark or hide it. Esc closes the overlay; Pin keeps it visible. Custom shortcuts are informational and cannot be executed.

Custom entries use the macOS-compatible JSON schema but the Windows process name in `bundleID`, for example:

```json
[
  { "bundleID": "notepad", "title": "New tab", "keys": "Ctrl+N" },
  { "bundleID": "chrome", "title": "Address bar", "keys": "Ctrl+L" }
]
```

Files are stored locally at `%APPDATA%\KeyLens\shortcuts.json` and `settings.json`. The library import has 2 MB / 5,000-entry limits, validates fields and refuses conflicting external edits. Export uses an explicit Save dialog. Other than local files and system UI Automation, the app has no network interactions.

## Important differences and limitations

- Windows does not expose a global macOS-style menu bar. This port reads **UI Automation MenuBar → MenuItem** elements and their `AcceleratorKey` property. Apps using ribbon, command palettes, custom-painted menus, Electron menu internals or incomplete providers can return an empty or partial list.
- No password-field contents or typed characters are read or stored. A low-level keyboard hook checks **virtual key codes** for Ctrl activation; unlike the macOS implementation, Windows cannot provide the exact same activation behavior using modifier-change notifications alone. It immediately passes events through.
- The Windows key is reserved by Windows, so the default gesture is Ctrl. Some elevated applications cannot be inspected or activated from a standard, non-elevated process. KeyLens is deliberately not configured to request administrator privileges or UIAccess.
- The scanner never opens menus to discover dynamically populated submenu entries. UIA scanning uses a bounded traversal and a best-effort 2.5-second deadline, but a third-party UI Automation provider may block a COM call beyond that deadline. Restart the app if a provider hangs.
- Click-to-execute is intentionally restricted: before invoking an exposed UIA command, the application, title, accelerator and enabled state are rechecked. **The overlay does not automatically restore foreground focus to the source application, so execution may be unavailable until a future revision improves focus handoff.** Viewing, export, hidden items and bookmarks do not require execution.
- The Windows port currently has **a limited Vietnamese interface toggle** but does not yet embed the complete macOS menu-translation dictionary. The OS/provider menu text is displayed unchanged.
- This preview has no dark theme setting or code-signing certificate. Autostart is an optional installer task. The Windows workflow builds and tests the self-contained installer before publishing a prerelease.

## Verify

Run the project on Windows 10/11 and test against a standard Notepad with an accessible classic menu, if installed. Verify that the hook never blocks normal typing; Ctrl with another key never opens the panel; ignored process names suppress activation; bookmark/hide/restore and import/export work; and that elevated applications fail gracefully. `dotnet build` cannot run on a machine without the .NET SDK or a Windows host, so this port must be compiled and manually smoke-tested on Windows before calling it production ready.
