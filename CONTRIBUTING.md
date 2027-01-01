# Contributing to Kolinsky

Thanks for helping. Bug reports, fixes, translations and small features are all welcome.

## Before you start

For anything bigger than a small fix, open an issue first and describe what you
want to change. That way nobody spends a weekend on a change that won't be merged.

Search the existing issues before you open a new one.

## Set up

You need Windows, the .NET 8 SDK and the Microsoft Edge WebView2 Runtime.

    git clone https://github.com/saa-999/Kolinsky.git
    cd Kolinsky
    dotnet build Kolinsky.sln
    dotnet test Kolinsky.sln

Run the app from `src/Kolinsky/bin/Debug/net8.0-windows/Kolinsky.exe`, or open
`Kolinsky.sln` in Visual Studio or Rider and start the `Kolinsky` project.

## How the code is laid out

- `src/Kolinsky.Core` has the logic that does not need a window: options,
  history, settings, the request limit and update checks. It has no WPF code,
  so it can be tested.
- `src/Kolinsky` is the WPF app: the window, the theme in `App.xaml`, the
  WebView2 bridge to perchance.org and the updater.
- `src/Kolinsky/Web/translate` has the Arabic to English translator. Its
  engine and model come from other projects under their own license; see
  `NOTICE.txt` there before you change or update them.
- `src/Kolinsky.Mcp` is the MCP server (`Kolinsky.Mcp.exe`). MCP clients start
  it over stdio; it forwards image requests to the running app over a named
  pipe (`McpPipe` in the core library, `Services/McpHost.cs` in the app).
- `tests/Kolinsky.Core.Tests` has the xUnit tests for the core library.

## Rules for changes

1. Keep every pull request about one thing.
2. Add or update tests when you change code in `Kolinsky.Core`.
3. `dotnet build` must finish with no warnings, and `dotnet test` must pass.
   CI checks both.
4. Follow `.editorconfig`. Private fields start with `_`, and namespaces are
   file scoped.
5. Every text the user can see goes in `Localization/Loc.cs`, in both English
   and Arabic. If you can't write the Arabic, say so in the pull request and
   someone will add it.
6. Check your change in both languages. Arabic runs right to left, so layout
   bugs often show up only there.
7. UI changes should use the colors, fonts and styles already in `App.xaml`
   instead of new ones. Add a screenshot to the pull request.
8. Don't add a new NuGet package without asking in an issue first.

## Things we won't merge

- Changes that remove or raise the wait between images or the hourly limit.
  They keep the app from overloading a free community service.
- Changes that download or run code from anywhere other than GitHub releases
  of this repository.
- Anything that collects data about users. The app has no analytics and should
  stay that way.

## Commit messages

Write them in plain English, short, in the present tense: "Fix crash when
history is empty", not "Fixed some stuff".

## Pull requests

Fork the repository, make a branch, push it and open a pull request against
`main`. Fill in the template. A maintainer will review it, and may ask for
changes before merging.

By sending a pull request you agree that your work is released under the
[MIT License](LICENSE).
