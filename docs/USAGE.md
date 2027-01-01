# Using Kolinsky

## Install

1. Download `Kolinsky-win-x64-<version>.zip` from the
   [latest release](https://github.com/saa-999/Kolinsky/releases/latest).
2. Unzip it into a folder you own, such as `Documents\Kolinsky`. Don't use
   `Program Files`, because the app can't update itself there.
3. Run `Kolinsky.exe`.

If Windows asks for the .NET 8 Desktop Runtime, install it from
[Microsoft's download page](https://dotnet.microsoft.com/download/dotnet/8.0).
Most Windows 11 PCs already have the WebView2 Runtime. If yours doesn't, the
app tells you, and you can get it from
[Microsoft](https://developer.microsoft.com/microsoft-edge/webview2/).

## Make an image

Type what you want in the big box at the top left and press **Generate**, or
press Ctrl + Enter. The image appears in the middle after a few seconds and is
added to the history on the right.

Write in English or Arabic. Be specific: "a red fox sleeping in snow, morning
light" gives a better result than "fox".

### Descriptions in Arabic

The image page understands English best, so Kolinsky translates an Arabic
description to English before it sends it. The same goes for an Arabic list of
things to avoid, and for requests from AI apps.

- The English text that was sent shows under the box. If a word came out wrong,
  press **Edit the English text**, fix it and generate again.
- The history keeps your own words. Searching it finds both languages.
- The translation is made on your computer and works without internet. Your
  text goes to no translation service. The translator is the open one from
  Mozilla that Firefox uses, and it comes with the app.
- Standard Arabic and common Saudi words work well. Slang and names of local
  things can come out wrong.

To send your text as you wrote it, click the gear button and turn off
"Translate Arabic descriptions to English".

To make several images at once, pick 2, 3 or 4 in the small box next to
**Generate**. They are made one after another, with the usual pause between
them, and the status bar shows which one is being made. **Cancel** (or Esc)
stops the rest. With a fixed seed, each image after the first takes the next
seed number, so you get different images instead of the same one four times.

## Options

Style adds a few words to the end of your description to push the look in one
direction: photo, cinematic, anime, digital art, oil painting, watercolor,
pixel art, 3D render, pencil sketch or flat icon. Each one is a button with a
small picture of the same cat in that style, so you can see the look before you
pick it. The pictures only show the look; they weren't made by the generator.
Choose "No style" to send your text as it is.

Size sets the image size. The page supports 512x512, 512x768, 768x512 and
768x768.

"How closely to follow the text" goes from 1 to 30. Low values give the
generator more freedom; high values stick closer to your words but can look
overcooked. 7 is a good start.

Seed controls the randomness. With "Random" on, every image is different.
Turn it off and keep the same number to get a similar image again from the
same description, which is useful when you want to change one word and compare.

Transparent background removes the background, which is handy for stickers,
icons and cut-outs. "WhatsApp sticker…" under the preview saves such an
image as a sticker: a WebP file of 512x512 pixels and at most 100 KB, which are
[WhatsApp's rules](https://github.com/WhatsApp/stickers). Empty space around
the subject is cut off so it fills the sticker. For an image with a
background, turn this option on and make it again first.

"Things to avoid" lists what you don't want in the image. It starts with a
few common ones, including NSFW content, blur, text and watermarks.

## History

Every image is saved on your computer. Click one in the history to show it
again, and double-click it (or press Enter) to open it in your image viewer.
Type in the search box above the list to find images by words from their
description, their style or their seed.

Right-click an image to:

- open it,
- make another like it (same description and settings, new random seed),
- copy its description,
- put its settings back in the form, including its seed,
- add it to your favorites, or remove it from them,
- delete it (or select it and press Delete).

Favorites have a star. You can also star the image shown with "Add to
favorites" under the preview. A starred image stays until you delete it
yourself, and the app asks you before it does.

"Clear all" deletes every saved image except your favorites.

The history keeps the newest 200 images. Favorites are kept on top of that and
don't count. Everything is stored in
`%LOCALAPPDATA%\Kolinsky`; "Open folder" under the preview takes you there.

Under the preview you can save the image somewhere else, copy it to paste into
another app, or copy its link. You can also drag the image from the preview
straight into a folder, a chat or an editor.

## Make a comic from a story

Click **Comic** at the top to open the comic window.

1. Write a short story, in Arabic or English, and press **Split into scenes**.
   Choose the number of scenes yourself (2 to 8) or leave it on Automatic. A
   full stop or a new line helps the app see where a scene ends.
2. Check the scenes before any picture is made. Each one has two boxes: the
   text that appears in the comic, and what to draw. Both start with the words
   of your story. The image page follows English best, so for an Arabic story
   write what to draw in English and leave the comic's text in Arabic. You can
   also add and remove scenes.
3. Press **Make the pictures**. They are made one after another with the usual
   pause, and they count toward the hourly limit like any other image.
4. Press **Save the comic…** for a PNG or JPEG file, or **Copy to share** and
   paste it into a chat.

If making the pictures stops half way, because you cancelled it or reached the
limit, press the button again and only the missing ones are made. The round
arrow under a scene makes a new picture for that scene alone.

An Arabic comic is read from right to left. With an odd number of scenes the
first picture takes the full width.

**Keeping a character the same.** The image page makes every picture from
scratch and doesn't remember the one before. Describe your characters in
"What do the characters look like?" and the app adds those words to every
scene, along with the same style and seed. Hair, clothes and colors then stay
close, but a face can still change from one scene to the next.

The splitting happens on your computer. Every picture is also saved to your
history. Closing the comic window only hides it; the story is gone once you
close Kolinsky, so save the comic first.

## AI chat

Click **AI chat** at the top to swap the image view for a chat page, and
**Back to images** to return. An image that is being made carries on in the
background.

The chat is Perchance's own page, `perchance.org/ai-character-chat`, shown as it
is. You type on the page yourself; Kolinsky doesn't read or change what you
write. Some things to know:

- It's free because the page shows ads. Perchance says its services are for
  people aged 18 and over.
- Chats are kept in Kolinsky's built-in browser on your computer. The page has
  its own export button if you want a copy.
- Links to other sites, ads included, open in your normal browser.
- If the page is stuck, press **Reload**. If it asks you to confirm you're
  human, do it on the page.

### Improve a description

Not sure how to describe an image in English? Write your idea in any language
and press **Improve description** under the box. Kolinsky copies the idea with a
ready request and opens the chat. Then:

1. Paste it in the chat with Ctrl + V and send it.
2. Copy the answer.
3. Press **Back to images** and paste it over your idea, which is already
   selected.

## Keyboard shortcuts

| Keys | What it does |
| --- | --- |
| Ctrl + Enter | Generate (in the description box) |
| Ctrl + S | Save the image shown as… |
| Ctrl + Shift + C | Copy the image shown |
| Esc | Cancel the image being made |
| Enter | Open the selected history image |
| Delete | Delete the selected history image |

## Limits

The app waits 8 seconds between images and makes at most 40 an hour. The
images come from a free community page, and the limits keep the app from
overloading it. If you hit a limit, the status bar tells you how long to wait.

## Connection

Kolinsky makes images through a hidden browser that opens perchance.org.
There are two ways to connect, in the menu at the top:

- "Open the page directly" is the default and works for most people.
- "Hidden frame" loads the page inside a local page. Try it if the direct way
  stops working.

"Show browser" shows the hidden browser. You rarely need it, but sometimes the
page asks you to confirm you are human. If an image takes longer than 30
seconds, the app opens the browser for you so you can do that.

## Updates

Kolinsky checks for a new version once a day when it starts. When one is out,
a bar appears under the title with "Update now", "What's new" and "Later".

"Update now" downloads the new version, checks that the file matches the
checksum GitHub published for it, closes the app, replaces the files and
opens the app again. Your history and settings stay as they are.

To turn automatic checks off, or to check right away, click the gear button at
the top right.

## Use Kolinsky from AI apps (MCP)

Kolinsky comes with an MCP server, `Kolinsky.Mcp.exe`, in the same folder as
`Kolinsky.exe`. With it, apps that support the Model Context Protocol, such as
Claude Desktop, VS Code and ChatGPT Desktop, can make images with Kolinsky and get them back in
the chat.

To set it up:

1. Click the gear button at the top right and turn on "Let AI apps use
   Kolinsky". It is off until you turn it on.
2. Click "Copy for Claude Desktop" or "Copy for VS Code". This copies a ready
   config with the right path to `Kolinsky.Mcp.exe`.
3. Paste it into the app's MCP config and restart that app.
   - Claude Desktop: Settings, Developer, Edit Config, then paste into
     `claude_desktop_config.json`. If the file already has an `mcpServers`
     section, add only the `"kolinsky"` entry to it.
   - VS Code: paste into `.vscode/mcp.json` in your project, or run
     "MCP: Open User Configuration" to use it in every project.

The config Claude Desktop needs looks like this, with your own path:

```json
{
  "mcpServers": {
    "kolinsky": {
      "command": "C:\\Users\\you\\Documents\\Kolinsky\\Kolinsky.Mcp.exe"
    }
  }
}
```

The AI app then has four tools:

| Tool | What it does |
| --- | --- |
| `generate_image` | Makes an image from a description. Takes the same options as the window: style, size, guidance, seed, things to avoid and transparent background. |
| `list_styles` | Lists the style names `generate_image` accepts. |
| `list_history` | Lists your most recent images. |
| `get_image` | Returns one image from your history. |

How it works:

- If Kolinsky is closed, the first image request opens it, minimized. It
  stays open after that, and you can close it whenever you like.
- Images made this way are saved to your history like any other, and the
  status bar shows which app asked for them.
- The limits are shared with the window: one image every 8 seconds and 40 an
  hour in total. When the limit is reached, the AI app is told how long to wait.
- If the page wants you to confirm you're human, Kolinsky comes to the front
  and opens the browser. Finish the check there and ask the AI app to try again.
- Kolinsky makes one image at a time. A request that arrives while it is busy
  gets an error instead of waiting in line.
- While the setting is off, every tool answers with a message that says where
  to turn it on.

### ChatGPT Desktop

Use a local plugin on Windows, not a URL in the remote MCP connector form.

1. Install the [Codex CLI](https://developers.openai.com/codex/cli) if needed,
   then enable MCP in Kolinsky and click **Set up ChatGPT Desktop**.
2. Paste the copied command into PowerShell and run it once. It uses
   `codex plugin marketplace add` to register the marketplace that Kolinsky
   prepared under `%LOCALAPPDATA%\Kolinsky\chatgpt-marketplace`.
3. Restart ChatGPT Desktop, open Plugins, select **Kolinsky (local)** and
   install Kolinsky. Use a chat running locally on this Windows PC.
4. Ask ChatGPT to use Kolinsky to list styles, then generate an image.

The files are a portable-format `plugin.json`, a local `mcp.json` pointing
to the installed `Kolinsky.Mcp.exe`, and a marketplace catalog. Kolinsky
does not edit your existing ChatGPT configuration or install anything
without the command you run. It needs no HTTP server, tunnel or credentials.
This does not work in mobile, web or cloud-only chats; local plugin
availability depends on your ChatGPT client and account.

If you move Kolinsky, prepare the setup again and refresh its registered
marketplace in Codex CLI or ChatGPT Desktop. To disconnect, uninstall or
disable the plugin in ChatGPT or turn off the MCP setting in Kolinsky.
Only install it in a trusted ChatGPT workspace: the existing MCP tools
can read your image history as well as generate images.

## Language

The button with the globe switches between Arabic and English. The layout
flips to right to left in Arabic.

## Problems

"Couldn't translate the description": try again, or write it in English. If it
keeps happening, download the full release zip again, because the files in
`Web\translate` may be missing.

"Could not start the browser": install the Microsoft Edge WebView2 Runtime and
start the app again.

"No answer from the page": click "Show browser" and see what the page shows.
If it asks you to confirm you're human, do it and try again. If not, switch
the connection in the top menu.

"Hourly limit reached": wait the number of minutes shown.

The update opens a web page instead of installing: the app is in a folder it
can't write to. Move the folder somewhere in your user folder, or download the
new zip yourself.

The AI app says Kolinsky didn't respond: open Kolinsky, check that "Let AI
apps use Kolinsky" is on in the gear menu, and check that `Kolinsky.exe` and
`Kolinsky.Mcp.exe` are in the same folder.

"The last update couldn't replace Kolinsky's files": something had a file in
the Kolinsky folder open while the update ran. Close other programs that use
that folder, such as an AI app running `Kolinsky.Mcp.exe`, and update again.

Still stuck? [Open an issue](https://github.com/saa-999/Kolinsky/issues/new/choose)
and say what you did, what you expected and what happened.
