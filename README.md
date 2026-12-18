# Kolinsky

<img src="docs/icon.webp" width="160" alt="Kolinsky icon">

Kolinsky is a free image generator for Windows. It runs on Perchance
(perchance.org), so you can make any image you can describe, with no
account and no paid plan. Type a description and the picture shows up
in a few seconds.

<img src="docs/screenshot.png" width="820" alt="Kolinsky window">

## Examples

All of these were made with Kolinsky:

<img src="docs/examples/1.png" width="250"> <img src="docs/examples/2.png" width="250"> <img src="docs/examples/3.png" width="250">
<img src="docs/examples/4.png" width="250"> <img src="docs/examples/5.png" width="250"> <img src="docs/examples/6.webp" width="250">

## Features

- Describe the image you want. English descriptions give the best results.
- Pick a style: photo, cinematic, anime, digital art, oil painting,
  watercolor, pixel art, 3D render, pencil sketch or flat icon.
- Choose a size from 512x512 to 768x768.
- Set how closely the image follows your text.
- Use a seed to get a similar image again.
- Make images with a transparent background.
- Every image goes into a history list, where you can save it, copy it,
  or reuse its settings.
- The app updates itself when a new version comes out.
- The interface is in English and Arabic.

The [user guide](docs/USAGE.md) explains every option and what to do when
something goes wrong.

## Download

Get `Kolinsky-win-x64-<version>.zip` from the
[latest release](https://github.com/saa-999/Kolinsky/releases/latest), unzip
it into a folder in your user folder (not `Program Files`), and run
`Kolinsky.exe`.

You need:

- 64-bit Windows
- .NET 8 Desktop Runtime
- Microsoft Edge WebView2 Runtime (already installed on most PCs)

## Updates

Kolinsky checks GitHub for a new version once a day. When there is one, a bar
appears at the top of the window, and "Update now" installs it and restarts
the app. The download is checked against the SHA-256 checksum GitHub publishes
before anything is replaced. You can turn automatic checks off with the gear
button at the top right.

## Limits

The app waits 8 seconds between images and makes at most 40 images an
hour, so it doesn't overload the free service.

Kolinsky is not made by Perchance. It uses a free community page on
perchance.org, which can change or stop working at any time.

## Responsibility

You are responsible for the images you make with Kolinsky and for how
you use them. The author does not control what users generate and is
not responsible for any misuse. Do not use Kolinsky to break the law or
to harm anyone, for example by making fake images of real people.

## Privacy

Your images, history and settings stay on your computer, in
`%LOCALAPPDATA%\Kolinsky`. The app has no accounts and no analytics. It
connects only to perchance.org to make images and to GitHub to check for
updates.

## Build from source

You need the .NET 8 SDK.

    dotnet build Kolinsky.sln -c Release
    dotnet test Kolinsky.sln -c Release

## Contributing

Bug reports, fixes and translations are welcome. Read
[CONTRIBUTING.md](CONTRIBUTING.md) before you open a pull request, and follow
the [code of conduct](CODE_OF_CONDUCT.md).

Found a security problem? Don't open a public issue; see
[SECURITY.md](SECURITY.md).

## License

MIT. See [LICENSE](LICENSE).
