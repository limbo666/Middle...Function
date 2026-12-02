<p align="center">
  <img src="src/no_middle.png" alt="Middle... Function Logo" width="110" />
</p>

<h1 align="center">Middle... Function</h1>

<p align="center">
  A lightweight Windows system tray utility that globally disables middle mouse clicks while keeping scroll wheel functionality intact—and lets you remap middle-click to key combinations or Windows actions per application or globally.
</p>

<p align="center">
  <strong>Created by Nikos Georgousis</strong> • Dec 2026 • <a href="https://georgousis.info">Hand Water Pump</a> • <a href="LICENSE">Apache License 2.0</a>
</p>

---

## Features

- **System Tray Control**: Left-click the tray icon to toggle global interception **ON / OFF**, or right-click for quick actions (`Block Middle Click`, `Start with Windows`, `Settings...`, `About...`, `Exit`).
- **Global Low-Level Hook (`WH_MOUSE_LL`)**: Swallows `WM_MBUTTONDOWN`, `WM_MBUTTONUP`, and `WM_MBUTTONDBLCLK` cleanly without affecting scroll wheel (`WM_MOUSEWHEEL`) or other buttons.
- **Per-App & Global (`*`) Rules**:
  - Target a specific program (e.g. `chrome`, `code`, `explorer`) with optional window title filtering, or choose **`*` (Any Active Window)** as a global fallback.
  - Fire **Key / Key Combinations** (captured via **Record Key Combination**) or built-in **Windows Actions** (`Minimize Active Window`, `Close Active Window`, `Maximize / Restore`, `Minimize/Maximize/Close Window Under Mouse (Even Inactive)`, `Show Desktop`, `Task View`, `Browser Back/Forward`, `New/Close Tab`, `Media Controls`, `Pass Through`, etc.).
- **Always-On Sanitization**:
  - Active-window rules only fire when the target app is **both focused and under the mouse cursor**—preventing accidental triggers on the taskbar, desktop, or unfocused windows.
  - Under-mouse rules sanitize against the Windows Desktop (`Progman` / `WorkerW`), Taskbar (`Shell_TrayWnd`), and the app itself.
- **Built-In Diagnostics**: Live foreground/cursor window inspector, active rule matcher, and real-time middle-click event log.
- **Start with Windows**: Optional `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` toggle.

---

## Screenshots

| General Settings | App Rules |
| :---: | :---: |
| ![General Settings](docs/screenshots/settings-general.png) | ![App Rules](docs/screenshots/settings-rules.png) |

| Rule Editor | Diagnostics |
| :---: | :---: |
| ![Rule Editor](docs/screenshots/rule-editor.png) | ![Diagnostics](docs/screenshots/settings-diagnostics.png) |

| About |
| :---: |
| ![About](docs/screenshots/about.png) |

---

## Repository Structure

```text
├── src/
│   ├── Core/
│   │   ├── ActionExecutor.cs        # SendInput & WM_SYSCOMMAND action execution
│   │   ├── AppRule.cs               # Rule models & WindowsActionKind definitions
│   │   ├── AppSettings.cs           # JSON persistence (%AppData%\MiddleClickBlocker)
│   │   ├── MouseHookService.cs      # WH_MOUSE_LL hook, sanitization & rule routing
│   │   ├── StartupManager.cs        # Windows Registry Run key manager
│   │   └── WindowInspector.cs       # Foreground & cursor window/process inspection
│   ├── UI/
│   │   ├── AboutForm.cs             # About dialog with logo & credentials
│   │   ├── ModernControls.cs        # Custom dark-theme WinForms controls
│   │   ├── RuleEditorDialog.cs      # Add/Edit rule modal with hotkey recorder
│   │   ├── SettingsForm.cs          # Tabbed Settings, App Rules & Diagnostics UI
│   │   ├── Theme.cs                 # Dark pine/green/lime/orange theme & DWM dark bar
│   │   ├── TrayApplicationContext.cs# Tray icon, context menu & lifecycle
│   │   └── TrayIconFactory.cs       # Embedded icon/logo loader & paused icon renderer
│   ├── MiddleFunction.csproj        # .NET 8 Windows Forms project + auto patch bump
│   ├── Program.cs                   # Single-instance entry point
│   ├── no_middle.ico                # App & tray icon
│   ├── no_middle.png                # About & README logo
│   └── version.txt                  # Auto-incremented patch version tracker
├── docs/
│   └── screenshots/                 # Application UI screenshots
├── MiddleFunction.slnx              # Root solution file
├── .gitignore
├── LICENSE                          # Apache License 2.0
└── README.md
```

---

## Requirements & Dependencies

- **OS:** Windows 10 or Windows 11 (x64 / x86 / ARM64)
- **SDK / Runtime:** [.NET 8.0 SDK / Desktop Runtime (`net8.0-windows`)](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Third-Party NuGet Packages:** None (uses built-in WinForms, GDI+, `Microsoft.Win32.Registry`, and Win32 P/Invoke against `user32.dll`, `kernel32.dll`, `dwmapi.dll`).

---

## Build & Run

### Build from Repository Root
```powershell
dotnet build -c Release
```
Compiled executable:
`src\bin\Release\net8.0-windows\Middle... Function.exe`

### Run Locally
```powershell
& ".\src\bin\Release\net8.0-windows\Middle... Function.exe"
```

### Publish Single-File Executable (Optional)
```powershell
dotnet publish src\MiddleFunction.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

---

## Usage Notes

1. Launch `Middle... Function.exe` — it starts quietly in the **Windows System Tray**.
2. **Left-click** the tray icon to toggle global middle-click blocking **ON / OFF**.
3. **Right-click** the tray icon for `Block Middle Click`, `Start with Windows`, `Settings...`, `About...`, and `Exit`.
4. **Elevated Windows (UIPI):** Windows prevents standard-user hooks from intercepting input or sending commands to Administrator windows (such as Task Manager). Run `Middle... Function.exe` as Administrator if you need interception over elevated apps.

---

## License

Licensed under the [Apache License 2.0](LICENSE).  
Copyright © 2026 **Nikos Georgousis** — [Hand Water Pump](https://georgousis.info)
