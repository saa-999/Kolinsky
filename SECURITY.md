# Security policy

## Supported versions

Only the latest release gets security fixes. Kolinsky updates itself, so
please keep automatic updates on or update when the app tells you to.

## Reporting a problem

Please don't open a public issue for a security problem.

Report it privately instead: open the repository's **Security** tab and choose
**Report a vulnerability**. Include what you found, how to reproduce it, and
which version you used.

You should get a reply within 7 days. Once the problem is confirmed, a fix is
released as soon as possible, and you will be credited in the release notes
unless you would rather not be.

## What the app does that matters for security

Knowing this helps you judge whether something is a real problem.

- The app talks to two places: perchance.org, through an embedded Microsoft
  Edge WebView2 browser, to make images, and api.github.com and github.com to
  check for and download updates.
- Updates come only from the releases of this repository, only over HTTPS and
  only from GitHub hosts. Before installing, the app checks the downloaded zip
  against the SHA-256 checksum GitHub publishes for it, and stops if they don't
  match or if there is no checksum.
- To install an update, the app writes a small script to the temp folder,
  closes, and the script copies the new files over the old ones and starts the
  app again.
- Images, history, settings and browser data are stored only on your computer,
  in `%LOCALAPPDATA%\Kolinsky`.
- The app has no accounts and no analytics, and sends nothing about you
  anywhere.

## Out of scope

- Problems in perchance.org itself. Report those to Perchance.
- Problems in WebView2 or .NET. Report those to Microsoft.
- Someone with full access to your Windows account changing the app's files.
