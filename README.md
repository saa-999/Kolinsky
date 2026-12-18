# Kolinsky

<img src="docs/icon.webp" width="160" alt="Kolinsky icon">

Kolinsky is a free image generator for Windows. It runs on Perchance
(perchance.org), so you can make any image you can describe, with no
account and no paid plan. Type a description and the picture shows up
in a few seconds.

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
- The interface is in English and Arabic.

## Download

Get `Kolinsky-win-x64-v0.2.0.zip` from the Releases page, unzip it,
and run `Kolinsky.exe`.

You need:

- 64-bit Windows
- .NET 8 Desktop Runtime
- Microsoft Edge WebView2 Runtime (already installed on most PCs)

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

## Build from source

You need the .NET 8 SDK.

    dotnet build Kolinsky.sln -c Release
    dotnet test Kolinsky.sln -c Release

## License

MIT. See [LICENSE](LICENSE).
