# prompt.md — Full Screen Time (Native Windows App)

## 1. Your role
Act as a senior Windows desktop application engineer, C#/.NET developer, and product-focused UI/UX designer. Build a polished, lightweight, reliable **native Windows desktop application** named **Full Screen Time**.

Do not build a website, web app, PWA, browser extension, or mobile app. The finished product must run as a normal Windows application and be launchable from a Windows `.exe` file.

## 2. Product vision
Create a calm, premium-looking full-screen digital clock for a Windows laptop or desktop. The entire display should have a **pure black background** and show only three essential things:

1. Large, live local time.
2. Current weekday and date.
3. A clearly visible **battery icon with the actual battery percentage**, plus charging / plugged-in status when available.

The app should feel like a minimal desk clock or always-on display. It should be elegant and readable from a distance, with no clutter or unnecessary features.

## 3. Technology requirements
Use the following native Windows stack:

- **Language:** C#.
- **Desktop UI:** Windows Presentation Foundation (WPF) using XAML.
- **Runtime:** The current supported .NET LTS SDK available in the development environment. Inspect installed SDKs before choosing the target framework.
- **Platform:** Windows 10 and Windows 11.
- **Architecture:** Keep the code straightforward and easy to understand. Use a small MVVM-style separation or a similarly simple structure; do not overengineer it.
- **Battery access:** Use the Windows power-status API through C# P/Invoke (`GetSystemPowerStatus` from `Kernel32.dll`). Do not use a browser API.
- **Graphics:** Use WPF vector shapes / paths for the battery icon. Do not depend on remote icon fonts, image URLs, or a large UI library.

### Strictly do not use
- React, Next.js, Vue, Angular, HTML, CSS, JavaScript, or TypeScript for the app UI.
- Electron, Tauri, a browser window, or WebView2 as the main application shell.
- A website wrapped inside a desktop window.
- Any backend, database, login, account, analytics, advertising, or internet service.

The app must work offline after it is built and installed.

## 4. Inspect the repository first
Before coding:

1. Inspect the repository structure, available files, installed .NET SDKs, and existing project configuration.
2. If this repository contains the earlier web-based prototype of this same clock, replace that prototype with the requested native WPF Windows application. Do not preserve browser-only implementation choices just for compatibility.
3. If the repository contains unrelated software, do not delete or rewrite unrelated files. Create a dedicated Windows desktop project folder such as `FullScreenTime.Windows`.
4. If a WPF project already exists, improve it instead of creating a duplicate.
5. Do not stop after making a plan or mockup. Implement the working application, build it, run available tests, and fix errors.

## 5. Visual design system

### Overall appearance
- Background: absolute black (`#000000`) across the entire application window.
- Main time: white (`#FFFFFF`) or a very slightly softened white.
- Date: muted light gray, such as `#A0A0A0`.
- Battery icon and percentage: white / light gray, with restrained status accents only when meaningful.
- Use a clean Windows-available sans-serif typeface. Prefer Segoe UI or Segoe UI Variable when installed, with a safe fallback.
- Use tabular / lining numerals where possible so changing digits do not cause horizontal movement.
- No gradients, glassmorphism, cards, drop shadows, decorative illustrations, or bright backgrounds.
- No scrolling. The default clock screen should contain no visible panels or borders.
- Keep generous negative space. The clock is the main focus.

### Main composition
- Center the time horizontally and vertically, slightly above the exact vertical midpoint if needed to balance the date below it.
- Display the weekday and full date directly underneath the time.
- Place the battery indicator in the **top-right corner**, with comfortable edge spacing. Keep it visible at all times on the main screen.
- The battery indicator must contain both a recognizable battery icon and a numeric percentage, for example: battery icon + `85%`.
- The charging symbol should be integrated into or immediately beside the battery icon. Do not make the user open settings to see battery percentage or charging state.
- Keep the layout balanced on 1366×768, 1920×1080, 2560×1440, ultrawide, and high-DPI displays.

### Suggested layout

```text
┌──────────────────────────────────────────────────────────────┐
│                                             [▰ 85%  ⚡]        │
│                                                              │
│                                                              │
│                         10:42 PM                             │
│                  Thursday, 31 December 2026                  │
│                                                              │
│                                                              │
│                                                              │
└──────────────────────────────────────────────────────────────┘
```

The example time, date, and percentage are only visual placeholders. The running app must always use actual system values.

### 5.1 UX principles — quality bar
Treat this as a small, finished consumer product, not a coding demo. The interface must feel professional, calm, deliberate, and immediately understandable.

Prioritize these principles in order:
1. **At-a-glance clarity:** users should understand the time, date, and battery state in under one second.
2. **Visual hierarchy:** time is the unmistakable primary element; date is secondary; battery is persistent but compact.
3. **Restraint:** every visible element must serve a purpose. Do not add decoration just to fill empty space.
4. **Consistency:** use the same spacing, typography, control sizes, focus treatment, and interaction behavior throughout.
5. **Comfort:** avoid glare, flashing, sudden movement, tiny labels, and controls that are difficult to discover or operate.
6. **Predictability:** fullscreen, settings, and exit behavior must be easy to learn and must never trap the user.

Do not interpret “professional” as adding gradients, colorful widgets, glass effects, dashboard cards, or unnecessary animation. The pure-black clock canvas is a defining product requirement and must remain pure black.

### 5.2 Design tokens
Define reusable WPF resources / styles rather than styling every control independently.

**Color tokens**
- `Canvas`: `#000000` — the entire default clock screen.
- `PrimaryText`: `#F5F5F5` — time and important values.
- `SecondaryText`: `#A6A6A6` — date and supporting text.
- `TertiaryText`: `#777777` — low-priority hints only; never use for essential information.
- `ControlSurface`: `#151515` — settings overlay surface only.
- `ControlBorder`: `#303030` — subtle settings/control boundary.
- `Focus`: `#8AB4F8` — clear keyboard focus indicator.
- `Warning`: `#E6B655` — low battery only.
- `Critical`: `#F07878` — critical battery only.

Keep the normal clock view monochrome. Warning colors should appear only when the battery state requires attention. Verify text contrast; do not use the tertiary token for readable essential labels.

**Typography**
- Prefer `Segoe UI Variable` where available; fall back to `Segoe UI`.
- Use a consistent typographic family throughout the application.
- Time: large, medium-to-semibold weight, clean numerals, and tabular / lining numeral support where available.
- Date: regular weight, clearly smaller than the time, but still comfortably readable.
- Battery percentage: medium weight and large enough to read at a glance; never make it tiny decorative metadata.
- Settings title: clear and modest. Setting labels: plain language, regular weight. Supporting descriptions: smaller but still readable.
- Avoid thin font weights, excessive letter spacing, all-caps labels, and mixing multiple typefaces.

**Spacing and shape**
- Use a consistent spacing scale based on 4-DIP increments (4, 8, 12, 16, 24, 32, 48, 64).
- Give the main clock generous breathing room.
- Use restrained corner radii for settings controls and overlays only. The main clock screen should not be enclosed in a card.
- Maintain comfortable monitor-edge insets; the battery indicator must not touch the screen edge.
- Use shared styles for buttons, toggles, focus states, and text.

### 5.3 Layout and responsive behavior
- Use a WPF `Grid` with predictable alignment and star sizing rather than hardcoded canvas coordinates.
- The time/date group must remain visually centered as a group, with the time as the anchor and the date close enough to read as one unit.
- Keep the battery indicator anchored to the top-right safe area, independent of the centered clock group.
- Use a responsive `Viewbox` or carefully bounded sizing so the time scales smoothly across screen resolutions without clipping or becoming absurdly large on ultrawide monitors.
- Set sensible maximum and minimum time sizes. Preserve enough side padding for long 24-hour time strings and optional seconds.
- On small windows, reduce the time size before allowing overlap. The battery indicator must never collide with the time or date.
- Respect Windows display scaling and per-monitor DPI. Design and test in device-independent units (DIPs), not assumed physical pixels.
- Keep safe insets on all edges, including when the taskbar is visible in normal-window mode.
- Support portrait monitors as well as landscape monitors if the selected display is portrait.
- Avoid layout shifts when the clock changes from a shorter digit to a wider digit. Use tabular numerals or a fixed-width time container.

### 5.4 Main-screen information hierarchy
The default clock view should have exactly three information groups:

1. **Time:** the dominant visual element, centered and immediately readable from a distance.
2. **Date:** directly below the time, in a softer gray and at a clearly secondary size.
3. **Battery:** a compact but readable battery icon plus numeric percentage, anchored top-right and always visible.

Do not add a logo, greeting, quote, weather, calendar, battery history, seconds by default, notification feed, or instructional paragraph to the default screen.

The battery group should use a consistent horizontal arrangement: vector battery icon, percentage text, and a small charging symbol when appropriate. Keep enough spacing so the icon and percentage do not visually merge. The percentage must remain visible even when the mouse is idle.

### 5.5 Battery component polish
- Draw the icon with crisp vector geometry and consistent stroke thickness. Avoid emoji, text glyphs, or platform-dependent Unicode battery symbols.
- Scale the inner fill accurately to the real percentage, clipping it inside the battery outline with a small, even inset.
- Use rounded but restrained corners. Keep the battery terminal clearly visible.
- Keep the charging bolt distinct from the fill and outline so it remains legible at small sizes.
- The percentage text must match the measured value and update at the same time as the fill.
- When percentage is unknown or no battery exists, use a neutral muted icon and `N/A` / `No battery`; do not leave a misleading empty battery graphic.
- For low/critical states, combine a restrained accent with an accessible status label or tooltip. Do not flash, pulse, or shake the icon.
- Add a tooltip / accessible description such as `Battery 85%, charging` or `Battery 42%, on battery power`. Keep the permanent display concise.

### 5.6 Settings and interaction design
The clock screen should be usable without reading a manual. Keep controls hidden until requested, but make their discovery straightforward.

- Reveal a subtle settings affordance when the user moves the mouse, or open settings with the documented keyboard shortcut.
- Use a small gear icon with an accessible name such as `Open settings`. Do not make the gear permanently compete with the time.
- Show a compact dark settings panel (`#151515`) with a subtle border, clear title, grouped options, and a plainly labeled Close button. Keep the panel visually separate from the pure-black clock canvas without using glassmorphism or bright decorative colors.
- Use familiar native-feeling controls: a clearly labeled toggle for on/off preferences and a two-option segmented choice or radio group for 12-hour / 24-hour time.
- Put the setting name first and a short explanation below only when the behavior may be unclear.
- Keep labels and controls aligned consistently. Make the whole row easy to click where practical.
- Use minimum 36-DIP control heights and preferably 40–44 DIP interactive targets for primary controls.
- Show the current selected state clearly. Changes should take effect immediately and persist automatically; avoid a confusing Save button for simple preferences.
- Provide clear keyboard focus, hover, pressed, and disabled states. Do not rely on hover alone to communicate an available action.
- Hide transient controls after roughly 4–6 seconds of inactivity only when the settings panel is closed and no control has focus. Never auto-hide an open settings panel while the user is interacting with it.
- Clicking the clock canvas should not unexpectedly change settings or close the application.

### 5.7 Motion and feedback
- Default to no animation on the clock itself. A time digit changing should not cause the layout to jump.
- If the settings panel animates, use a subtle opacity transition of about 120–180 ms. Avoid large slides, zooms, spring/bounce effects, and parallax.
- Respect reduced-motion / animation accessibility preferences where practical; when in doubt, use no animation.
- Do not animate the battery fill continuously. Update it only when the actual system value changes.
- Provide immediate visual feedback for toggles and buttons without distracting the user.
- Never flash the screen for low battery or when the charging state changes.

### 5.8 UX quality checks
Before completion, inspect the running interface at common display sizes and DPI settings. Check the following manually:
- The time is the first thing the eye notices.
- The date is readable but not competing with the time.
- Battery icon and percentage can be understood instantly and remain visible.
- The screen looks intentional and balanced, not empty due to poor alignment and not crowded by extra elements.
- The black background is uniform edge-to-edge.
- Text and icons remain crisp at 100%, 125%, 150%, and 200% scaling.
- Settings are easy to discover, read, operate, and dismiss.
- Keyboard-only use is possible and focus is always visible.
- No control is clipped, overlaps another element, or sits uncomfortably close to a screen edge.
- The visual quality remains consistent in fullscreen and normal-window modes.

## 6. Clock and date functionality

- Read the current local date and time from the Windows system clock using `DateTime.Now` or an equivalent local-time API.
- Never hardcode the time, date, weekday, timezone, or sample values.
- Update the clock accurately. Default to minute-level updates when seconds are hidden; update once per second when seconds are enabled.
- Avoid timer drift: calculate the displayed time from the current system clock on every update rather than incrementing a stored time value.
- Default to a clean 12-hour format with AM/PM. Offer a 24-hour option in the settings panel.
- Seconds should be optional and **off by default** to keep the display calm.
- Show a friendly full date including weekday, day, month, and year, for example `Thursday, 31 December 2026`.
- Use the user's Windows regional / culture settings where practical for date formatting, while retaining the selected 12-hour or 24-hour time preference.
- Use a WPF `DispatcherTimer` or another suitable UI-thread-safe timer. Stop or dispose it correctly when the window closes.
- Refresh the date correctly across midnight and after the system resumes from sleep.

## 7. Battery icon and live battery percentage — essential feature
This feature is a core requirement, not an optional decoration.

### 7.1 Actual Windows battery data
- Retrieve the real battery state from Windows using P/Invoke to call `GetSystemPowerStatus` in `Kernel32.dll`.
- Define the native `SYSTEM_POWER_STATUS` structure with the correct field order and data types. Verify the C# structure layout and marshaling carefully.
- Read at least these fields:
  - `ACLineStatus`
  - `BatteryFlag`
  - `BatteryLifePercent`
- Do not use `navigator.getBattery()`, browser APIs, simulated values, random values, or a hardcoded percentage.
- Encapsulate the native API call in a small service such as `BatteryStatusService` so the UI does not contain P/Invoke code.
- Handle a failed API call safely. Do not crash the clock if battery data cannot be read.

### 7.2 Battery indicator appearance
Create a polished battery indicator using WPF vector drawing (for example, a rounded rectangular battery body, a small terminal on its right edge, and an inner fill level).

The indicator must show:
- A recognizable battery outline.
- An inner fill amount proportional to the actual battery percentage.
- The numeric percentage as visible text, e.g. `85%`.
- A small lightning-bolt overlay or adjacent charging symbol when Windows reports that the battery is charging.

The icon and number must update together. For example, at 42%, the filled area should visually represent approximately 42% of the battery body and the text should say `42%`.

### 7.3 Charging and power states
Interpret Windows power information accurately:
- `BatteryLifePercent` values from `0` to `100` are valid percentage readings.
- `BatteryLifePercent == 255` means the percentage is unknown. Do not display `255%` or guess a replacement.
- `BatteryFlag` bit `8` indicates charging. Show the lightning bolt when this bit is set.
- `ACLineStatus == 1` means AC power is connected; `ACLineStatus == 0` means it is disconnected; `255` means unknown.
- Do not assume that being connected to AC always means the battery is actively charging. Distinguish **Charging** from **Plugged in** where the data permits.
- If the system reports no battery (`BatteryFlag` includes `128`) or the computer is a desktop without battery hardware, show a restrained `N/A` / `No battery` state or a muted battery icon with `N/A`. Never invent a percentage.
- If the reading is temporarily unavailable, preserve the last valid value only briefly if appropriate, then show a clear unavailable state. Do not silently keep displaying an old value forever.

### 7.4 Automatic updates
- Refresh the battery state when the app opens.
- Listen for Windows power status notifications (`WM_POWERBROADCAST` / `PBT_APMPOWERSTATUSCHANGE`) and query `GetSystemPowerStatus` again when the notification arrives.
- Also use a modest fallback refresh interval (around 15–30 seconds) in case a notification is missed. Do not poll every second.
- Refresh after the computer resumes from sleep or hibernation.
- Ensure event handlers and timers are removed / stopped when the app closes.
- Keep battery refresh independent from the clock timer so battery errors cannot interrupt time updates.

### 7.5 Battery visual states
Support these states without clutter:
- Normal battery: standard white / light-gray icon and percentage.
- Charging: same icon plus a small lightning bolt.
- Plugged in but not actively charging: subtle plug / AC indicator or a small `Plugged in` tooltip / status, without falsely showing a charging bolt.
- Low battery: use a restrained warning accent when the percentage is low (for example, 15% or below); do not flash or animate aggressively.
- Critical battery: stronger but still tasteful warning accent when very low (for example, 5% or below).
- Unknown or no battery: muted icon and `N/A` / `No battery`.

Keep the icon and percentage compact but readable from normal laptop viewing distance. Do not reduce the percentage to tiny unreadable text.

## 8. Native Windows full-screen behavior
The application must use a real native Windows window, not browser fullscreen.

- Launch directly into a borderless full-screen clock view by default.
- Use WPF window settings and, where required, Win32 monitor information to cover the selected display correctly.
- Support the primary monitor by default. If practical, allow the user to choose another monitor from a minimal settings panel.
- Hide the title bar and standard window chrome while in full-screen mode.
- Keep the black background edge-to-edge with no visible margins.
- Do not force the app to remain always-on-top unless that is required for the active full-screen mode. If topmost behavior is used, allow the user to disable it in settings.
- Provide a normal-window mode for troubleshooting and easy resizing.
- Handle display resolution changes, display scaling / DPI changes, and monitor changes without clipping the clock or battery indicator.

### Keyboard shortcuts
- `F11`: toggle between full-screen and normal window mode.
- `Esc`: exit full-screen mode and return to a normal window. Do not close the app unexpectedly.
- `Alt + F4`: close the application using standard Windows behavior.
- Optional: `S` opens settings when focus is not inside a text input.
- Do not intercept common Windows shortcuts such as `Alt + Tab`, `Ctrl + Shift + Esc`, or the Windows key.

Make it obvious how to leave full-screen mode. Never trap the user in the application.

## 9. Minimal controls and settings
The default clock view must remain minimal and show only the time, date, and battery indicator. Do not permanently display a toolbar or settings panel.

### Settings access
- Reveal a small gear affordance on mouse movement, positioned consistently in a quiet corner away from the battery indicator.
- Also allow settings to open through the `S` shortcut when focus is not inside a text input or another interactive control.
- Give the gear an accessible name and tooltip: `Open settings`.
- The settings panel should open near the gear without covering the time/date group when practical. On smaller screens, reposition it so it remains fully visible.
- Provide a clearly visible Close button and allow `Esc` to close the panel first. If the panel is closed, `Esc` should exit fullscreen as described in section 8.
- Do not close settings merely because the pointer leaves the panel. Close only through the Close button, the settings shortcut, or an intentional click outside the panel if that behavior is implemented accessibly.

### Settings included
Include only these settings:
- **Time format:** 12-hour / 24-hour choice.
- **Show seconds:** toggle, off by default.
- **Start in fullscreen:** toggle, on by default.
- **Always on top:** optional toggle, off by default.
- **Keep screen awake:** optional toggle only if implemented reliably using the native approach in section 10.
- **Monitor:** optional selector only if secondary-monitor support is implemented correctly.

### Settings behavior
- Use plain, user-friendly wording. Avoid technical terminology in labels.
- Add a short supporting description only where it prevents confusion.
- Changes should apply immediately and be saved automatically.
- Keep controls aligned, with consistent spacing and clearly visible selected states.
- Use accessible focus indicators and support Tab, Shift+Tab, Enter, Space, and Escape as appropriate.
- Provide a clear `Close app` action, visually separated from ordinary preferences so accidental clicks are unlikely. Confirm before exiting only if the app has unsaved changes; this app should normally save settings immediately and therefore should not need an exit confirmation.
- Hide transient on-screen hints after approximately 4–6 seconds of inactivity. Do not hide a settings panel while it is open or has keyboard focus.

Do not add themes, wallpaper settings, weather, alarms, stopwatch, calendar widgets, account settings, or other unrelated features. The app's simplicity is intentional.

## 10. Optional keep-awake setting
- Add an optional setting called `Keep screen awake` only if it can be implemented using a supported Windows-native approach.
- Prefer a Windows-supported power request mechanism (for example, `SetThreadExecutionState`) while the option is enabled.
- Do not permanently change Windows power-plan settings.
- Restore normal behavior when the app closes or the option is disabled.
- Clearly communicate that this option prevents automatic display/system idle sleep only while enabled; it should not disable critical battery safeguards or override user shutdown actions.
- If implementation would add unnecessary complexity or create unreliable behavior, omit this feature rather than shipping a broken implementation. The clock and battery display remain the priority.

## 11. Architecture and suggested project structure
Keep the project small, readable, and maintainable. A suggested structure is:

```text
FullScreenTime.Windows/
├── App.xaml
├── App.xaml.cs
├── MainWindow.xaml
├── MainWindow.xaml.cs
├── Models/
│   └── BatteryStatus.cs
├── Services/
│   ├── BatteryStatusService.cs
│   └── ClockService.cs
├── ViewModels/
│   └── MainViewModel.cs
├── Controls/
│   └── BatteryIndicator.xaml
├── Converters/
│   └── BatteryLevelToWidthConverter.cs
├── Resources/
│   └── Styles.xaml
└── FullScreenTime.Windows.csproj
```

This is a suggested layout, not a reason to create empty or unnecessary files. Adapt it to the actual project and keep the implementation easy to explain.

Responsibilities:
- `MainWindow`: full-screen window behavior, keyboard shortcuts, and display lifecycle.
- `MainViewModel`: time/date text, display preferences, and battery state exposed for binding.
- `ClockService`: current local time and safe update scheduling.
- `BatteryStatusService`: P/Invoke call, parsing Windows power status, and notifications / refresh scheduling.
- `BatteryIndicator`: reusable XAML vector icon plus percentage and charging visuals.

Use `INotifyPropertyChanged` or a small existing MVVM toolkit only if it genuinely simplifies the project. Avoid adding packages for functionality that can be implemented cleanly with built-in .NET and WPF features.

## 12. Preferences and local data
- Persist only user interface preferences, such as 12/24-hour mode, seconds visibility, startup fullscreen, and always-on-top preference.
- Use a small local settings file or the standard .NET application settings approach.
- Do not store battery history, usage analytics, user identity, or personal data.
- Handle a missing, corrupt, or inaccessible preferences file gracefully by restoring safe defaults.
- Do not require a login or an internet connection.

## 13. Accessibility and usability
Accessibility is part of the visual design and implementation, not a last-minute checklist.

- Maintain strong contrast between all text / icons and the black background. Essential information must never use the tertiary text color.
- Use readable font sizes and scalable WPF layout units. Do not use tiny captions for the battery percentage or settings labels.
- Ensure the interface remains usable at Windows display scaling values such as 100%, 125%, 150%, and 200%.
- Provide meaningful accessible names / automation properties for the battery indicator, settings button, toggles, time-format selector, and close action.
- Expose battery state to assistive technology as a clear phrase, such as `Battery 85 percent, charging`.
- Support keyboard operation and visible focus indicators whenever controls are shown. The user must be able to operate and close the settings panel without a mouse.
- Do not communicate charging or low-battery status through color alone; use a bolt, label, or accessible description as well.
- Respect reduced-motion preferences where practical. Avoid flashing, continuous movement, and unnecessary animation.
- Ensure the clock stays readable on smaller screens and does not overlap the battery indicator.
- Keep focus order logical: settings access, settings controls in visual order, then close / exit actions.
- Do not use color-only states, hover-only labels, or ambiguous unlabeled icons for important actions.
- The app must not trap focus or prevent standard Windows task switching and system shortcuts.
- Make fullscreen exit discoverable through a subtle transient hint when appropriate, such as `F11 Full screen · Esc Exit full screen`; do not leave a permanent instruction over the clock.

## 14. Performance and reliability
- Keep memory and CPU use very low. This is a clock, not a continuously animated dashboard.
- Update time only at the cadence required by the chosen seconds setting.
- Do not poll the battery every second.
- Avoid unnecessary third-party dependencies.
- Keep UI updates on the WPF Dispatcher thread.
- Handle P/Invoke failures, missing battery hardware, unknown battery values, display changes, and resume-from-sleep events gracefully.
- A battery service failure must never stop the clock.
- A full-screen transition failure must never crash the app.
- Do not write secrets or personal data to logs. Keep diagnostics local and minimal.

## 15. Build, package, and run
The output must be a genuine Windows desktop application.

- Build and run the WPF project locally using the installed .NET SDK.
- Produce a Release build.
- Publish a Windows x64 self-contained build so the app can run on a Windows machine without requiring the user to separately install the .NET desktop runtime, where supported by the chosen target framework.
- Provide a clear output folder containing the runnable `.exe` and required files.
- If practical, also provide an optional MSIX installer, but do not let installer packaging delay or replace a working `.exe` build.
- Add a simple application icon if practical. Keep it consistent with the minimal clock identity.
- Document exact build, run, and publish commands in the README.
- Do not claim that an installer or executable was created unless the build/publish command actually succeeded.

## 16. Testing and acceptance criteria
Before marking the task complete, verify each item that can be tested in the current environment:

- [ ] The project is a native C# WPF Windows desktop application.
- [ ] The application does not depend on a browser, web server, or internet connection.
- [ ] The app launches into a pure-black full-screen clock view.
- [ ] The current Windows local time is displayed and updates correctly.
- [ ] The weekday and full date are correct.
- [ ] 12-hour and 24-hour formats both work.
- [ ] Seconds can be turned on and off.
- [ ] The battery indicator visibly includes a recognizable battery icon and numeric percentage.
- [ ] The percentage is obtained from the real Windows battery status and is never hardcoded or simulated.
- [ ] The battery icon fill corresponds to the real percentage.
- [ ] The charging bolt appears when Windows reports charging.
- [ ] Plugged-in-but-not-charging is not mislabeled as charging.
- [ ] No-battery and unknown-percentage states display `N/A` / `No battery` without fake values.
- [ ] Battery data refreshes when power status changes and after resume from sleep.
- [ ] Battery update failures do not affect the clock.
- [ ] `F11` toggles full-screen / normal mode.
- [ ] `Esc` exits full-screen mode without unexpectedly closing the app.
- [ ] `Alt + F4` closes the application normally.
- [ ] The app works at common resolutions and Windows scaling settings.
- [ ] The time and battery indicator never overlap.
- [ ] User preferences persist and corrupt preferences fall back safely.
- [ ] The Release build succeeds.
- [ ] A runnable Windows `.exe` is produced if the current environment supports Windows desktop builds.
- [ ] No unhandled exceptions, obvious memory leaks, or unnecessary background CPU activity remain.

If the development environment is not Windows and cannot run WPF, still implement the complete Windows project and perform every static / build check possible. Clearly state what could not be executed or device-tested. Do not pretend that a Windows runtime test was performed.

## 17. Final handoff
When finished, provide:

1. A concise summary of the native Windows application that was built.
2. The project folder and important files created or changed.
3. The exact commands to build, run, and publish the application.
4. The exact location of the generated `.exe` if the build succeeded.
5. The test/build commands executed and their actual results.
6. Any limitations, especially if battery hardware was unavailable for testing or if the current environment could not run Windows WPF applications.

Do not stop at a design description. Implement the working application and verify it as far as the environment allows.

## 18. Official technical references
Use these Microsoft documents when implementing and verify API signatures / field layouts against them:

- WPF overview: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/
- `GetSystemPowerStatus`: https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getsystempowerstatus
- `SYSTEM_POWER_STATUS` structure: https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-system_power_status
- `PBT_APMPOWERSTATUSCHANGE`: https://learn.microsoft.com/en-us/windows/win32/power/pbt-apmpowerstatuschange

---

**Final design principle:** deliver a polished, professional native Windows desk clock with a pure-black canvas, beautifully proportioned live time, a clearly readable full date, and a permanently visible battery icon with the real percentage and charging state. Its hierarchy, spacing, typography, settings, and interactions must feel intentional and effortless. Keep the experience calm and minimal; nothing unnecessary should compete for attention.
