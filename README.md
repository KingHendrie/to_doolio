# ToDoolio

A lightweight WPF task manager for Windows with built-in time tracking, daily planning, and per-project time summaries.

## Features

- **Daily task view** — navigate between days, mark tasks complete, add feedback
- **Time tracking** — start/stop a timer per task; exact minutes are stored and rounded to a configurable billing interval only at summary time
- **Time profiles** — define projects and categories with accent colours; assign tasks to them
- **Time summary** — date-range report grouped by project and category, showing both billed (rounded) and actual minutes
- **Planning prompt** — scheduled evening nudge to add tasks for the next day
- **Morning reminder** — scheduled notification showing today's task list
- **System tray** — minimises to tray instead of closing; accessible via tray icon

## Requirements

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) (build) or .NET 8 Desktop Runtime (run only)

## Building

**Visual Studio 2022+**

Open `ToDoolio.sln` and press F5. Make sure the startup project is set to `ToDoolio` if it isn't already.

**Command line**

```bash
dotnet build ToDoolio.sln
dotnet run --project ToDoolio.csproj
```

To produce a self-contained release build:

```bash
dotnet publish ToDoolio.sln -c Release -r win-x64 --self-contained
```

The output lands in `bin\Release\net8.0-windows\win-x64\publish\`.

## Configuration

The app creates a JSON config file on first run at:

```
%AppData%\ToDoolio\config.json
```

Open it via **Open Config** in the sidebar. Available settings:

| Key | Default | Description |
|-----|---------|-------------|
| `PlanningPromptTime` | `"16:00"` | Time of day to prompt for next-day tasks |
| `MorningReminderTime` | `"08:00"` | Time of day to show today's task list |
| `DataDirectory` | `%AppData%\ToDoolio` | Where task files are stored |
| `MinimizeToTray` | `true` | Minimise to tray instead of closing |
| `StartWithWindows` | `false` | Launch on Windows startup |
| `TimeRoundingIntervalMinutes` | `15` | Billing rounding interval (0 = no rounding) |
| `LogLevel` | `"Info"` | `Debug`, `Info`, `Warning`, `Error`, or `None` |

## Time tracking

Each start/stop session records the exact elapsed minutes. Rounding is applied **at display time**, not at storage time — so two sessions of 3m and 4m store 7m total and display as:

```
⏱ 15m logged · 7m actual
```

with a 15-minute rounding interval. This means you are never billed twice for the same interval just because you paused.

## Data storage

Tasks are stored as JSON files, one per day:

```
%AppData%\ToDoolio\tasks_yyyy-MM-dd.json
```

Time projects are stored in:

```
%AppData%\ToDoolio\time_projects.json
```

## License

MIT
