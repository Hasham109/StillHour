# Full Screen Time

A calm, flexible, pure-black **native Windows desktop application** (C# / WPF) that turns a Windows 10 or Windows 11 monitor into a customizable desk clock with live battery monitoring, a built-in timer/stopwatch, and an interactive drag-and-resize interface layout editor.

- **Pure black canvas (`#000000`)** with zero clutter, gradients, cards, or web wrappers.
- **Live local time & date** driven directly from the Windows system clock with drift-free scheduling and tabular numerals.
- **Real Windows battery status** via Win32 `GetSystemPowerStatus` (`Kernel32.dll`), rendered as a crisp WPF vector battery with proportional fill, percentage, charging bolt, plugged-in AC indicator, low/critical accents, and `N/A` / `No battery` handling.
- **Built-in Countdown Timer & Stopwatch** with one-click presets (`5m`–`60m`), custom `Hours / Min / Sec` steppers, `+1m` quick extend, optional completion chime, and a subtle monochrome progress rail.
- **Interactive Interface Layout Editor** to **drag and resize** Time, Date, Battery, and Timer anywhere on screen with magnetic center alignment guides, corner resize handles, visibility toggles, clock weight (`Light` / `Regular` / `Bold`), display brightness (`35%`–`100%`), keyboard nudging, and one-click reset.
- **Native borderless full-screen mode** with multi-monitor support, per-monitor DPI v2 awareness, and optional `Keep screen awake` via `SetThreadExecutionState`.
- **Works completely offline** with zero third-party app dependencies, zero telemetry, and local JSON UI preferences.

---

## Keyboard shortcuts

| Shortcut | Action |
| :--- | :--- |
| `F11` | Toggle full-screen and normal window mode |
| `Esc` | Exit Edit Layout Mode → close Timer or Settings → exit full-screen mode (never closes the app unexpectedly) |
| `S` | Open or close the Settings panel |
| `T` | Open or close the Timer panel |
| `E` | Enter or exit interactive Interface Layout Edit Mode |
| `Arrow keys` / `Shift + Arrows` | Nudge the selected widget while in Edit Layout Mode |
| `+` / `-` / `0` | Resize the selected widget (or reset its scale to 100%) in Edit Layout Mode |
| `Alt + F4` | Close the application using standard Windows behavior |

Move the mouse (or press `Tab`) to reveal the quiet bottom-left Settings, Timer, and Edit Layout buttons plus the shortcut hint; all transient controls fade out after 5 seconds of inactivity.

---

## Project structure

```text
FullScreenTime.sln
├── FullScreenTime.Windows/               # Native C# WPF desktop application (net10.0-windows)
│   ├── Assets/FullScreenTime.ico         # Multi-resolution monochrome application icon
│   ├── Controls/
│   │   ├── BatteryIndicator.*            # Reusable vector battery + percentage + charging indicator
│   │   ├── EditableCanvasWidget.*        # Drag-to-move & 4-corner resize canvas wrapper
│   │   └── TimerDisplay.*                # Tabular countdown/stopwatch display with hover actions
│   ├── Converters/                       # Fill width and visibility value converters
│   ├── Models/                           # AppSettings, LayoutSettings, BatteryStatus, ClockSnapshot, TimerSnapshot, MonitorInfo
│   ├── Native/                           # Win32 P/Invoke (Kernel32 power APIs, User32 monitor APIs, DWM dark title bar)
│   ├── Resources/Styles.xaml             # Shared monochrome design tokens, typography, slider, pills, and accessible control styles
│   ├── Services/                         # ClockService, BatteryStatusService, BatteryStatusParser, TimerService, CanvasLayoutMath, KeepAwakeService, DisplayMonitorService, SettingsService, ResponsiveLayoutCalculator
│   ├── ViewModels/                       # MainViewModel, ObservableObject, RelayCommand
│   ├── App.xaml(.cs)
│   ├── MainWindow.xaml(.cs)
│   └── app.manifest                      # PerMonitorV2 DPI awareness
└── FullScreenTime.Tests/                 # xUnit test suite for battery, clock, timer, layout math, settings, and ViewModel behavior
```

Preferences and custom layouts are stored locally at `%LOCALAPPDATA%\FullScreenTime\settings.json`. Corrupt or missing settings files automatically restore safe defaults.

---

## Build, test, run, and publish

Requires the **.NET 10.0 LTS SDK** on Windows 10/11.

### Build (Release)
```powershell
dotnet build FullScreenTime.sln -c Release
```

### Run automated tests
```powershell
dotnet test FullScreenTime.sln -c Release
```

### Run directly from source
```powershell
dotnet run --project FullScreenTime.Windows\FullScreenTime.Windows.csproj -c Release
```

### Publish self-contained Windows x64 `.exe`
Produces a standalone folder that runs on Windows 10/11 x64 without requiring a separate .NET Desktop Runtime installation:

```powershell
dotnet publish FullScreenTime.Windows\FullScreenTime.Windows.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -o publish\FullScreenTime-win-x64
```

Launch the published app from `publish\FullScreenTime-win-x64\FullScreenTime.exe`.
