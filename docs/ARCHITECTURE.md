# How Kolinsky works inside

This page is for people who want to change the code. To set up the project, see
[CONTRIBUTING.md](../CONTRIBUTING.md). To use the app, see the
[user guide](USAGE.md).

## The parts

```mermaid
flowchart LR
    AI["AI app<br>(Claude Desktop, VS Code, ChatGPT)"] -- stdio --> MCP["Kolinsky.Mcp.exe"]
    MCP -- "named pipe" --> APP["Kolinsky.exe"]
    USER["Person"] --> APP
    APP -- "hidden WebView2 browser" --> P["perchance.org"]
    APP -- "check and download updates" --> GH["GitHub releases"]
    APP --> DATA["%LOCALAPPDATA%\Kolinsky"]
    MCP -. "reads history and settings" .-> DATA
```

- `Kolinsky.exe` makes every image, writes the history and counts the limits.
- `Kolinsky.Mcp.exe` is small. It checks the request, asks the app for the image
  and sends the image back. It reads the history and the settings, but never
  writes them.
- Both use `Kolinsky.Core`, which has no window code.

## Which file to open

| To change | Open |
| --- | --- |
| What a request may contain | `src/Kolinsky.Core/GenerationOptions.cs` |
| Styles | `src/Kolinsky.Core/StylePresets.cs` |
| The wait between images and the hourly limit | `src/Kolinsky.Core/RequestThrottle.cs` |
| Saving and loading images | `src/Kolinsky.Core/HistoryStore.cs` |
| Settings and their defaults | `src/Kolinsky.Core/AppSettings.cs` |
| Where files are stored | `src/Kolinsky.Core/AppPaths.cs` |
| Addresses the app trusts | `src/Kolinsky.Core/PerchanceEndpoint.cs` |
| How the page is opened and its answer read | `src/Kolinsky/Services/PerchanceBridge.cs`, `src/Kolinsky/Web/host.html` |
| The window | `src/Kolinsky/MainWindow.xaml` and `MainWindow.xaml.cs` |
| Colors, fonts and control styles | `src/Kolinsky/App.xaml` |
| Texts in both languages | `src/Kolinsky/Localization/Loc.cs` |
| The tools AI apps see | `src/Kolinsky.Mcp/KolinskyTools.cs` |
| Messages between the MCP server and the app | `src/Kolinsky.Core/McpPipe.cs`, `src/Kolinsky.Mcp/AppConnection.cs`, `src/Kolinsky/Services/McpHost.cs` |
| The setup text for each AI app | `src/Kolinsky.Core/McpSetup.cs` |
| Updates | `src/Kolinsky.Core/UpdateInfo.cs`, `src/Kolinsky/Services/Updater.cs` |

## Making an image from the window

1. `MainWindow.ReadOptions` reads the form into `GenerationOptions` and checks it.
2. `RequestThrottle` says whether an image is allowed now.
3. `RunGenerationAsync` calls `PerchanceBridge.GenerateAsync`, which opens the
   image page in the hidden browser. Every request has its own id.
4. The page answers with a message that carries the id. Answers with another id
   are ignored.
5. `FetchImageAsync` takes the image from the message or downloads it, but only
   from the hosts in `PerchanceEndpoint`.
6. `HistoryStore.Add` saves the file and updates `index.json`.

There are two ways to open the page (`BridgeMode`). `Direct` opens it as the main
page and is the default. `Embedded` puts it in a frame inside `host.html`. If you
change how answers are read, test both.

## Making an image from an AI app

```mermaid
sequenceDiagram
    participant A as AI app
    participant M as Kolinsky.Mcp.exe
    participant K as Kolinsky.exe
    A->>M: generate_image
    M->>M: is MCP on? is the request valid?
    M->>K: start Kolinsky if it is closed
    M->>K: "generate" message
    K->>K: check again, check the limits, make the image
    K-->>M: history id and file path, or an error
    M-->>A: the image, or the error text
```

- Each pipe message is a 4-byte length and then JSON, up to 1 MB. The image itself
  is not sent through the pipe. The server reads the file.
- The app makes one image at a time. A second request gets an error, not a place in
  a queue.
- Every waiting time must be longer than the one below it, or the person sees a
  timeout instead of the real reason. The page gets `TimeoutSeconds` (180 by
  default), the MCP server waits `McpWaitTime` (120 seconds more), and the
  ChatGPT setup adds 30 seconds on top of that. If you change one, check the
  others.

## Installing an update

1. Once a day, `Updater.CheckAsync` reads the latest GitHub release.
   `UpdateInfo.Parse` skips drafts, pre-releases and releases with no Windows zip.
2. **Update now** downloads the zip and compares it with the SHA-256 checksum that
   GitHub publishes. If they don't match, the update stops.
3. The app asks running `Kolinsky.Mcp.exe` processes to exit, starts a small
   script and closes.
4. The script copies the new files over the old ones and starts the app again.

A mistake here can leave people with an app that can't fix itself, so test update
changes on a real published folder, not only with unit tests.

## Files on the user's PC

Everything is in `%LOCALAPPDATA%\Kolinsky`:

| Name | What it is |
| --- | --- |
| `settings.json` | Settings, written by the app |
| `history\index.json` | The list of images |
| `history\*.png` and other images | The images, 200 at most |
| `webview\` | Data of the hidden browser |
| `chatgpt-marketplace\` | Files for the ChatGPT Desktop setup |
| `update-error.txt` | A note left when an update couldn't copy its files |

Old versions of these files must keep working. People update from any version, so
give new fields a default and never rename existing ones.
