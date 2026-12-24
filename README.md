# ElitePDF

ElitePDF is a simple desktop tool for combining selected PDF pages and images into a new PDF file.

## Features

- Add PDF and image files (`.pdf`, `.jpg`, `.jpeg`, `.png`, `.bmp`, `.jfif`)
- Drag and drop files into the app
- Preview pages with thumbnails
- Select single or multiple pages
- Delete selected pages
- Save selected pages as a new PDF
- Light/Dark theme support

## Requirements

- Windows
- .NET Framework 4.7.2

## Build

1. Open the solution in Visual Studio.
2. Restore NuGet packages.
3. Build the project in `Debug` or `Release` mode.

## Download for Windows

Every push to `master` builds a Windows x64 version and publishes it as a GitHub Release. Download the latest `ElitePDF-win-x64.zip` from [Releases](https://github.com/oguzhantarhan/ElitePDF/releases/latest), extract it, and run `ElitePDF.UI.exe`. The app requires Windows and .NET Framework 4.7.2; it is not a browser-hosted web app.

## Run

Run `ElitePDF.UI.exe` from:

- `ElitePDF.UI/bin/x64/Debug/` or
- `ElitePDF.UI/bin/x64/Release/`

## Installer

If you use the setup project, build `ElitePDFSetup` to generate an `.msi` installer.

## License

This project is provided as-is.
