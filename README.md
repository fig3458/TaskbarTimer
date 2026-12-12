# TaskbarTimer

Lightweight Windows floating countdown / count-up widget that sits near the taskbar.

## Features

- Transparent text overlay (no background chrome)
- Multiple timers stacked as separate lines
- Modes: workday commute countdown, count-up from a date, countdown to a date
- Compact / full styles, bold text, optional outline
- Survives “Show Desktop”
- Tray icon + right-click menu
- Optional auto-start

## Requirements

- Windows 10 / 11
- .NET Framework 4.8 (included with modern Windows)

## Build

```bat
build.bat
```

Produces `TaskbarTimer.exe` (no installer, no extra runtime).

## Usage

1. Run `TaskbarTimer.exe`
2. Drag the floating text; right-click for menu
3. Open **Settings** to add / enable / reorder timers
4. Only the floating widget uses TopMost; the settings window does not

## Config

Saved to `%AppData%\TaskbarTimer\config.xml`

## License

MIT
