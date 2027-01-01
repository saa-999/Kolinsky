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
| ✍️ **Just describe it** | Write what the picture should show, in English or Arabic. |
| 🎨 **10 styles** | Pick one from buttons that show a small picture of each style: photo, cinematic, anime, digital art, oil painting, watercolor, pixel art, 3D render, pencil sketch and flat icon. |
| 🖼️ **Up to 4 images in one click** | Choose 2, 3 or 4 next to **Generate**. They are made one after another. |
| 📖 **Comic from a story** | Write a short story in Arabic or English. Kolinsky splits it into 2 to 8 scenes you can edit, makes a picture for each one and puts them together as one comic to save or copy. [See how](docs/USAGE.md#make-a-comic-from-a-story). |
| 🔤 **Arabic descriptions** | Arabic text is translated to English on your computer, with no internet needed for the translation. You can edit the English and generate again. [Read more](docs/USAGE.md#descriptions-in-arabic). |
| 📐 **Sizes** | From 512×512 up to 768×768, square, portrait or landscape. |
| 🎚️ **Control** | Choose how closely the image follows your text, and list things to avoid. |
| 🎲 **Seeds** | Reuse a seed to get a similar image again. |
| 🪟 **Transparent background** | Get a cut-out image, ready for stickers, icons and designs. |
| 🕘 **History** | Every image is kept. Save it, copy it, or reuse its settings. |
| 🤖 **Works with AI apps** | Claude Desktop, VS Code, ChatGPT Desktop and other MCP apps can make images with Kolinsky. [Set it up](docs/USAGE.md#use-kolinsky-from-ai-apps-mcp). |
| 🔄 **Updates itself** | Checks for a new version once a day and installs it in one click. |
| 🌐 **English and العربية** | Switch the language from the top of the window. |

## Install

1. Download the zip from the [latest release](https://github.com/saa-999/Kolinsky/releases/latest).
2. Unzip it into a folder in Documents.
3. Open `Kolinsky.exe`.

That's it. Type what you want to see and press **Generate**.

### Use Kolinsky from AI apps (MCP)

Kolinsky includes a local Model Context Protocol (MCP) server. Compatible AI
apps can use it to generate images, list available styles and retrieve images
from your history.

#### 1. Enable the server

1. Download and extract the [latest release](https://github.com/saa-999/Kolinsky/releases/latest).
2. Open `Kolinsky.exe`, click the gear at the top right and turn on
   **Let AI apps use Kolinsky**.
3. Keep `Kolinsky.Mcp.exe` in the same folder as `Kolinsky.exe`.

The server is a local **stdio** process started by your MCP client. There is
no HTTP address, port, API key or separate server to host. You do not need
to start `Kolinsky.Mcp.exe` manually.

#### 2. Configure your MCP client

Click **Copy for Claude Desktop** or **Copy for VS Code** in Kolinsky's
settings to copy the configuration with the correct executable path.
Alternatively, use the examples below and replace the path with your own.

<details open>
<summary><b>Claude Desktop</b></summary>

Open Settings → Developer → Edit Config
(`claude_desktop_config.json`).

```json
{
  "mcpServers": {
    "kolinsky": {
      "command": "C:\\Users\\you\\Documents\\Kolinsky\\Kolinsky.Mcp.exe"
    }
  }
}
```

If you already have an `mcpServers` object, add only the `kolinsky` entry.
Save and fully restart Claude Desktop.

</details>

<details open>
<summary><b>VS Code</b></summary>

Open or create `.vscode/mcp.json` in your project. For user-wide setup,
run **MCP: Open User Configuration** from the Command Palette.

```json
{
  "servers": {
    "kolinsky": {
      "type": "stdio",
      "command": "C:\\Users\\you\\Documents\\Kolinsky\\Kolinsky.Mcp.exe"
    }
  }
}
```

Save the file and start the server from VS Code's MCP controls if prompted.
Use an MCP-enabled chat that supports tool calls.

</details>

<details>
<summary><b>ChatGPT Desktop (Windows, local plugin)</b></summary>

1. Install the [Codex CLI](https://developers.openai.com/codex/cli) if you
   do not already have it.
2. In Kolinsky's settings, enable **Let AI apps use Kolinsky** and click
   **Set up ChatGPT Desktop**. Kolinsky prepares a local plugin marketplace
   with the path to your installed MCP executable and copies a PowerShell command.
3. Open PowerShell and run that command. It registers the local marketplace
   with Codex. Restart ChatGPT Desktop.
4. Open **Plugins**, select the **Kolinsky (local)** marketplace, and install
   **Kolinsky**. Start a chat that runs locally on this Windows PC, select
   the plugin, and ask it to list the available styles.

This uses the existing stdio MCP server; it does not open a port, start a
public server or require a tunnel. ChatGPT must be allowed to run local
plugins. When invoked, ChatGPT receives the MCP tool results, which can
include your image history or generated images while MCP is enabled. It is desktop-only: installing it does not make it
available in ChatGPT web, mobile, or cloud-only chats. Moving Kolinsky to
another folder requires preparing the setup again and refreshing the
marketplace. To remove the connection, disable Kolinsky in ChatGPT or turn
off **Let AI apps use Kolinsky**.

See OpenAI's [local plugin setup guide](https://developers.openai.com/plugins/build/plugins#install-a-local-plugin-manually)
and the [detailed Kolinsky guide](docs/USAGE.md#chatgpt-desktop).

</details>

Other MCP clients that can launch local stdio servers can use the same
executable path, with their own configuration format.

#### 3. Use the tools

| Tool | Purpose |
| --- | --- |
| `generate_image` | Generate an image from a prompt, optionally with style, size, seed and other settings. |
| `list_styles` | List the supported style keys. |
| `list_history` | List recently generated images. |
| `get_image` | Retrieve a saved image by its history ID. |

For a first check, ask your AI app:

> Use Kolinsky to list the available image styles.

Then try:

> Use Kolinsky to generate a cinematic image of a red fox in a snowy
> forest, landscape 768x512.

The generated image is returned to the AI app and saved in Kolinsky's
history. If Kolinsky is closed, the first generation request opens it
minimized.

Only enable MCP for clients you trust, since they can access your image
history while the setting is enabled. The same shared limits still apply:
one image at a time, eight seconds between images and at most 40 per hour.
If the provider asks you to confirm you're human, complete the check in the
Kolinsky window and try again.

For more details and troubleshooting, see the
[MCP user guide](docs/USAGE.md#use-kolinsky-from-ai-apps-mcp).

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
<summary><b>Can I write in Arabic?</b></summary>
<br>
Yes. The image page understands English best, so Kolinsky translates your text
to English first. The translator is Mozilla's open one, it comes with the app
and it runs on your computer, so your text goes to no translation service.
Slang and local names can come out wrong. The English text shows under the
box, and you can edit it. The translator makes the download about 28 MB.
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
<summary><b>Can I use it from Claude Desktop, VS Code or ChatGPT Desktop?</b></summary>
<br>
Yes. Kolinsky ships with an MCP server. Turn on <b>Let AI apps use Kolinsky</b>
in the gear menu and follow the <a href="#2-configure-your-mcp-client">setup instructions</a>
for your app. The <a href="docs/USAGE.md#use-kolinsky-from-ai-apps-mcp">user guide</a>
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

[MIT](LICENSE). The Arabic translator that comes with the app is from
Mozilla and the Bergamot project, under the MPL 2.0. See its
[notice](src/Kolinsky/Web/translate/NOTICE.txt).

<div align="center">
<br>
If Kolinsky is useful to you, a ⭐ on GitHub helps other people find it.
</div>
