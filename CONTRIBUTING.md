# Contributing to Kolinsky

Thanks for helping. Bug reports, fixes, translations and small features are all
welcome, and you don't need to write code to be useful.

- [Ways to help](#ways-to-help)
- [Before you write code](#before-you-write-code)
- [Set up](#set-up)
- [Run your build](#run-your-build)
- [Test the MCP server](#test-the-mcp-server)
- [How the app is designed](#how-the-app-is-designed)
- [Common changes, step by step](#common-changes-step-by-step)
- [Rules for changes](#rules-for-changes)
- [Things we won't merge](#things-we-wont-merge)
- [Commits and pull requests](#commits-and-pull-requests)
- [What happens after you open a pull request](#what-happens-after-you-open-a-pull-request)

Everyone here follows the [code of conduct](CODE_OF_CONDUCT.md).

## Ways to help

| You want to | Go to |
| --- | --- |
| Report something broken | [Bug report](https://github.com/saa-999/Kolinsky/issues/new?template=bug_report.yml) |
| Fix a word in Arabic or English | [Text or translation](https://github.com/saa-999/Kolinsky/issues/new?template=translation.yml), or a pull request |
| Suggest a feature | [Feature request](https://github.com/saa-999/Kolinsky/issues/new?template=feature_request.yml) |
| Ask a question | [Discussions](https://github.com/saa-999/Kolinsky/discussions) |
| Report a security problem | [SECURITY.md](SECURITY.md). Please don't open a public issue |
| Find something to work on | Issues marked [good first issue](https://github.com/saa-999/Kolinsky/labels/good%20first%20issue) or [help wanted](https://github.com/saa-999/Kolinsky/labels/help%20wanted) |

You can write issues in English or Arabic.

## Before you write code

1. Search the [open and closed issues](https://github.com/saa-999/Kolinsky/issues?q=is%3Aissue).
2. For a typo or a small bug fix, open a pull request right away.
3. For anything bigger, open an issue first and say what you want to change.
   Wait for a reply before you start, so you don't spend a weekend on a change
   that won't be merged.
4. If you want to work on an existing issue, say so in a comment, so two people
   don't do the same work.

## Set up

You need:

- Windows 10 or 11, 64-bit
- the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)
  (already on most PCs)

Fork the repository on GitHub, then:

```powershell
git clone https://github.com/YOUR-NAME/Kolinsky.git
cd Kolinsky
git checkout -b fix-empty-history
dotnet build Kolinsky.sln
dotnet test Kolinsky.sln
```

Visual Studio, Rider and VS Code all work. Open `Kolinsky.sln` and start the
`Kolinsky` project.

## Run your build

After `dotnet build`, run `src/Kolinsky/bin/Debug/net8.0-windows/Kolinsky.exe`.

Three things surprise people the first time:

- **Your build uses your real data.** It shares `%LOCALAPPDATA%\Kolinsky` (images,
  history and settings) with the Kolinsky you installed. Copy that folder
  somewhere safe before you test anything that deletes or changes history.
- **Close the installed Kolinsky first.** Only one copy at a time can serve AI
  apps.
- **Your build may offer an update.** A local build has an older version number
  than the latest release. Press **Later**. **Update now** would replace your
  build with the release. To avoid the bar, build with a high version number:
  `dotnet build Kolinsky.sln -p:Version=99.0.0`.

## Test the MCP server

A normal build puts `Kolinsky.exe` and `Kolinsky.Mcp.exe` in different folders,
and the app says the MCP file is missing. Publish both into one folder, the same
way a release does:

```powershell
dotnet publish src/Kolinsky/Kolinsky.csproj -c Release -r win-x64 --self-contained false -p:Version=99.0.0 -o publish/Kolinsky
dotnet publish src/Kolinsky.Mcp/Kolinsky.Mcp.csproj -c Release -r win-x64 --self-contained false -p:Version=99.0.0 -o publish/Kolinsky
```

Run `publish/Kolinsky/Kolinsky.exe`, click the gear, turn on **Let AI apps use
Kolinsky**, and connect a client as the [user guide](docs/USAGE.md#use-kolinsky-from-ai-apps-mcp)
says. Git ignores the `publish` folder.

If a client still runs `Kolinsky.Mcp.exe`, Windows locks the file and the next
publish fails. Close the client first.

In `Kolinsky.Mcp`, never write to standard output (`Console.WriteLine`). It
carries the MCP messages, and one extra line breaks the connection. Logs go to
standard error.

## How the app is designed

| Folder | What it holds |
| --- | --- |
| `src/Kolinsky.Core` | Logic with no window: options, styles, history, settings, limits, update checks, MCP messages. No WPF code, so it can be tested. |
| `src/Kolinsky` | The WPF app: the window, the theme in `App.xaml`, the texts, the WebView2 bridge to perchance.org and the updater. |
| `src/Kolinsky.Mcp` | The MCP server, `Kolinsky.Mcp.exe`. AI apps start it, and it passes image requests to the running app. |
| `tests/Kolinsky.Core.Tests` | xUnit tests for `Kolinsky.Core`. |

The main idea: **the app makes every image**. The MCP server never talks to
perchance.org. It asks the app through a named pipe, so the wait between images
and the hourly limit are counted in one place.

If your code can work without a window, put it in `Kolinsky.Core` and test it
there.

[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) shows how an image, an MCP request
and an update move through the code, and which file to open for each part.

## Common changes, step by step

### Add or fix a text

1. Open `src/Kolinsky/Localization/Loc.cs` and add a line to `Table` with the
   English text first and the Arabic text second.
2. In XAML, use `{Binding [YourKey], Source={x:Static loc:Loc.Instance}}`. In
   code, use `L["YourKey"]`.

### Add a style

1. Add a line to `StylePresets.All` in `src/Kolinsky.Core/StylePresets.cs`: a
   short key, the English name, the Arabic name and the words added to the
   prompt.
2. The window and the MCP `list_styles` tool pick it up from there.
3. Add it to the style list in `docs/USAGE.md`.

Never rename an existing key. Saved history and settings use it.

### Add a setting

1. Add a property with a safe default to `src/Kolinsky.Core/AppSettings.cs`.
2. Check its value in `Normalize()`, because people edit the file by hand.
3. Raise `CurrentVersion` only if an old saved value must be replaced.
4. Add the control to `MainWindow.xaml`, and a test for the default and the
   limits.

### Add or change an MCP tool

1. Tools are in `src/Kolinsky.Mcp/KolinskyTools.cs`. Write the description for the
   AI app that reads it: what the tool does, and what each parameter accepts.
2. Return an error as text that tells the person what to do next.
3. If the tool needs the app, add the message to `McpPipe.cs` in the core library
   and handle it in `Services/McpHost.cs`. Ignore messages you don't know, so an
   old app still works with a new server.
4. Take a history id from the caller, never a file path.
5. Update the tool table in `docs/USAGE.md`.

## Rules for changes

1. Keep every pull request about one thing. Don't reformat code you didn't
   change.
2. Add or update tests when you change code in `Kolinsky.Core`. For a bug, add a
   test that fails without your fix.
3. The build must have no warnings and the tests must pass. CI checks both.
4. Follow `.editorconfig`. Private fields start with `_`, and namespaces are file
   scoped.
5. Every text the user can see goes in `Loc.cs`, in both English and Arabic. If
   you can't write the Arabic, say so in the pull request and someone will add
   it. Messages for AI apps are in English only.
6. Check window changes in both languages. Arabic runs right to left, so layout
   bugs often show up only there.
7. Use the colors, fonts and styles already in `App.xaml`, and add a screenshot
   to the pull request.
8. Update `docs/USAGE.md` when you change what the user sees or does.
9. Don't add a new NuGet package without asking in an issue first.

## Things we won't merge

- Changes that remove or loosen the wait between images or the hourly limit. They
  keep the app from overloading a free community service.
- Changes that download or run code from anywhere other than GitHub releases of
  this repository.
- Anything that collects data about users. The app has no analytics and should
  stay that way.
- Changes that let an MCP client read files outside the Kolinsky history.

## Commits and pull requests

Write commit messages in plain English, short, in the present tense: "Fix crash
when history is empty", not "Fixed some stuff".

1. Push your branch to your fork and open a pull request against `main`.
2. Give it a title that says what changes for the user.
3. Fill in the template. Write `Closes #12` if it fixes an issue.
4. Open it as a draft if it isn't ready yet.
5. Leave **Allow edits by maintainers** on, so small fixes don't need another
   round.

By sending a pull request you agree that your work is released under the
[MIT License](LICENSE).

## What happens after you open a pull request

1. **CI runs.** It builds everything on Windows and runs the tests. On your first
   pull request, a maintainer may have to start it for you. If it fails, open
   the log, fix the problem and push again.
2. **A maintainer reviews it.** Kolinsky is a small project, so this can take a
   while. If you get comments, push new commits to the same branch instead of
   opening a new pull request.
3. **It is merged into `main`.** Nothing reaches users at this point.
4. **It ships in the next release.** Only the maintainer makes releases. A tag that
   starts with `v` publishes one at once, and every installed copy of Kolinsky
   then offers it as an update. Please don't push tags like that, and don't change
   version numbers in a pull request.

If a pull request isn't merged, the reviewer says why.
