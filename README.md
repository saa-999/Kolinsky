<div align="center">

<img src="docs/logo.png" width="140" alt="Kolinsky logo">

# Kolinsky

**Free AI image generator for Windows.**<br>Type what you want to see. Get the picture in seconds. No account, no paid plan.

<sub>POWERED BY</sub><br>
<a href="https://perchance.org"><img src="docs/perchance.png" width="44" alt="Perchance logo"></a><br>
<a href="https://perchance.org"><b>Perchance</b></a>

[![Latest release](https://img.shields.io/github/v/release/saa-999/Kolinsky?style=flat-square&label=release&color=0a64ff)](https://github.com/saa-999/Kolinsky/releases/latest) [![Downloads](https://img.shields.io/github/downloads/saa-999/Kolinsky/total?style=flat-square&color=2ea043)](https://github.com/saa-999/Kolinsky/releases) [![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4?style=flat-square)](#requirements) [![.NET 8](https://img.shields.io/badge/.NET-8-512bd4?style=flat-square)](https://dotnet.microsoft.com/download/dotnet/8.0) [![License: MIT](https://img.shields.io/github/license/saa-999/Kolinsky?style=flat-square&color=8250df)](LICENSE)

[**Download**](https://github.com/saa-999/Kolinsky/releases/latest) · [User guide](docs/USAGE.md) · [Report a bug](https://github.com/saa-999/Kolinsky/issues/new/choose) · [Request a feature](https://github.com/saa-999/Kolinsky/issues/new/choose)

<br>

<img src="docs/demo.gif" width="860" alt="Demo: typing a description, picking the Cinematic style and 768x512 size, pressing Generate, and the image appearing in the window and in the history">

<sub>Real use, no audio. The wait for the image is shown at 12x speed. <a href="docs/demo.mp4">Watch in full quality (MP4)</a></sub>

</div>

## Examples

Every picture below was made with Kolinsky.

<p align="center">
  <img src="docs/examples/1.png" width="410" alt="Portrait of a smiling man in a hoodie">
  <img src="docs/examples/2.png" width="410" alt="Portrait of a smiling woman in a sweater">
</p>
<p align="center">
  <img src="docs/examples/3.png" width="200" alt="Pencil sketch of a cartoon puppy">
  <img src="docs/examples/4.png" width="200" alt="Photo of a fluffy puppy">
  <img src="docs/examples/5.png" width="200" alt="Woman in a green summer dress">
  <img src="docs/examples/6.webp" width="200" alt="Woman in workout clothes at a gym">
</p>

## Powered by Perchance

<a href="https://perchance.org"><img src="docs/perchance.png" width="96" align="right" alt="Perchance logo"></a>

Every image in Kolinsky is made by [Perchance](https://perchance.org), a free
platform for random generators and AI images. Perchance does the hard part;
Kolinsky gives it a simple Windows window with styles, sizes, history and
saving.

Kolinsky is an unofficial app. It is not made by, endorsed by or affiliated
with Perchance. If you enjoy the images, go and say thanks to the Perchance
community.

## Features

|  |  |
| --- | --- |
| ✍️ **Just describe it** | Write what the picture should show. English descriptions work best. |
| 🎨 **10 styles** | Photo, cinematic, anime, digital art, oil painting, watercolor, pixel art, 3D render, pencil sketch and flat icon. |
| 📐 **Sizes** | From 512×512 up to 768×768, square, portrait or landscape. |
| 🎚️ **Control** | Choose how closely the image follows your text, and list things to avoid. |
| 🎲 **Seeds** | Reuse a seed to get a similar image again. |
| 🪟 **Transparent background** | Get a cut-out image, ready for stickers, icons and designs. |
| 🕘 **History** | Every image is kept. Save it, copy it, or reuse its settings. |
| 🤖 **Works with AI apps** | Claude Desktop, VS Code and other MCP apps can make images with Kolinsky. [Set it up](docs/USAGE.md#use-kolinsky-from-ai-apps-mcp). |
| 🔄 **Updates itself** | Checks for a new version once a day and installs it in one click. |
| 🌐 **English and العربية** | Switch the language from the top of the window. |

## Install

1. Download the zip from the [latest release](https://github.com/saa-999/Kolinsky/releases/latest).
2. Unzip it into a folder in Documents.
3. Open `Kolinsky.exe`.

That's it. Type what you want to see and press **Generate**.

### Use it from Claude Desktop or VS Code

1. In Kolinsky, click the gear at the top right and turn on "Let AI apps use Kolinsky".
2. Click "Copy for Claude Desktop" (or "Copy for VS Code").
3. Paste it into the app's MCP config and restart the app.

### Requirements

- Windows 10 or 11, 64-bit
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) (already installed on most PCs)

The [user guide](docs/USAGE.md) explains every option and what to do when
something goes wrong.

## FAQ

<details>
<summary><b>Is it really free?</b></summary>
<br>
Yes. Kolinsky uses a free community image page on
<a href="https://perchance.org">perchance.org</a>. There is no account, no
plan and no credit card.
</details>

<details>
<summary><b>Why does it wait between images?</b></summary>
<br>
So it doesn't overload the free service. The app waits 8 seconds between
images and makes at most 40 images an hour.
</details>

<details>
<summary><b>How do updates work?</b></summary>
<br>
Once a day Kolinsky checks GitHub for a new version. When there is one, a bar
appears at the top of the window and <b>Update now</b> installs it and
restarts the app. The download is checked against the SHA-256 checksum GitHub
publishes before anything is replaced. You can turn the check off with the gear
button at the top right.
</details>

<details>
<summary><b>Can I use it from Claude Desktop or VS Code?</b></summary>
<br>
Yes. Kolinsky ships with an MCP server. Turn on <b>Let AI apps use Kolinsky</b>
in the gear menu, copy the setup for your app and paste it into the app's MCP
config. The <a href="docs/USAGE.md#use-kolinsky-from-ai-apps-mcp">user guide</a>
has the steps. AI apps follow the same limits as the window.
</details>

<details>
<summary><b>Where are my images and settings stored?</b></summary>
<br>
On your computer, in <code>%LOCALAPPDATA%\Kolinsky</code>. The app has no
accounts and no analytics. It connects only to perchance.org to make images and
to GitHub to check for updates.
</details>

<details>
<summary><b>It stopped making images. What now?</b></summary>
<br>
Kolinsky is not made by Perchance, and the page it uses can change or stop
working at any time. Try another <b>Connection</b> option at the top of the
window, check the <a href="docs/USAGE.md">user guide</a>, and if it still
fails, <a href="https://github.com/saa-999/Kolinsky/issues/new/choose">open a bug report</a>.
</details>

## Responsibility

You are responsible for the images you make with Kolinsky and for how you use
them. The author does not control what users generate and is not responsible
for any misuse. Do not use Kolinsky to break the law or to harm anyone, for
example by making fake images of real people.

## Build from source

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/saa-999/Kolinsky.git
cd Kolinsky
dotnet build Kolinsky.sln -c Release
dotnet test Kolinsky.sln -c Release
```

## Contributing

Bug reports, fixes and translations are welcome. Read
[CONTRIBUTING.md](CONTRIBUTING.md) before you open a pull request, and follow
the [code of conduct](CODE_OF_CONDUCT.md). Found a security problem? Don't open
a public issue; see [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE)

<div align="center">
<br>
If Kolinsky is useful to you, a ⭐ on GitHub helps other people find it.
</div>
