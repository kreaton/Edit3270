# Edit 3270

[![Release](https://img.shields.io/github/v/release/kreaton/Edit3270)](https://github.com/kreaton/Edit3270/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows and Linux](https://img.shields.io/badge/platform-Windows%20%7C%20Linux-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![Avalonia](https://img.shields.io/badge/UI-Avalonia-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/Edit3270?style=flat&logo=github&color=yellow)](https://github.com/kreaton/Edit3270/stargazers)

⭐ If Edit 3270 earns a place on your machine, [star it on GitHub](https://github.com/kreaton/Edit3270) — it's free, made by one developer, and stars are how other people find it. I'd also be grateful if you <a href="https://www.buymeacoffee.com/phejndorf"><img src="https://img.shields.io/badge/buy%20me%20a%20coffee-FFDD00?style=flat&logo=buymeacoffee&logoColor=black" alt="buy me a coffee ☕" align="top"></a> to show your appreciation.

⬇️ **[Download for Windows](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270-win-Setup.exe)** · **[Download for Linux](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270.AppImage)** · [How to install](#install) · [HOWTO guide](HOWTO.md)

**The mainframe editors, for the files on your PC.**

A text editor that looks and works like ISPF/PDF Edit on an IBM 3270 terminal, and like XEDIT when you ask for it. Line commands go over the line numbers, primary commands go on the command line, and nothing happens until you press Enter. It edits ordinary text files; there is no mainframe or host connection involved.

![Edit 3270 with the COBOL sample](images/screenshot.png)

## Install

### Windows

**[Download the installer](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270-win-Setup.exe)** and run it. If your PC doesn't have the .NET 10 Desktop Runtime yet, the installer adds it.

The installer isn't code-signed and not many people have downloaded it yet, so expect warnings along the way.

The [illustrated install guide](https://kreaton.github.io/WindowsApps/#install) shows each step, and also covers [other blockers](https://kreaton.github.io/WindowsApps/#blocked) such as Smart App Control, antivirus and work PCs.

### Linux

**[Download the AppImage](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270.AppImage)**, a single file for 64-bit Intel and AMD PCs that includes .NET. Make it executable and start it:

```bash
chmod +x Edit3270.AppImage
./Edit3270.AppImage
```

Keep it in a folder you can write to, such as `~/Applications`, so it can update itself. Linux support is new: it has been tested on Ubuntu 24.04 and 26.04 with the Xfce window manager, and on 24.04 with the GNOME one, on virtual X11 screens only. If you try it on something else, please [report how it goes](https://github.com/kreaton/Edit3270/issues).

### Updates

**You only need to install it once: the app updates itself.** It checks for a newer version each time it starts, downloads it in the background and installs it when you close the app.

## Five things to know

1. It is a block-mode terminal. Type anywhere, then press Enter to send the screen.
2. Line commands go over the line numbers: `i`, `d`, `r`, `cc`..`cc` with `a` or `b`.
3. Commands go on the command line: `find`, `change old new all`, `x all`, `save`.
4. F3 saves and closes. `CANCEL` closes without saving.
5. F1 lists every command and key.

New to this kind of editor, or rusty? The **[HOWTO guide](HOWTO.md)** has recipes for common tasks. The editor starts on a folder of samples to practise on: the same small report in COBOL, BAL, REXX, C and Java, and a JCL job.

## What it does

- **ISPF and XEDIT styles**, and you can switch an open file between them at any time
- **Line commands**, single and in blocks: insert, delete, repeat, copy, move, overlay, exclude, shift, upper and lower case, split and reflow text, labels
- **Find and change** with words, columns, labels, picture strings, hexadecimal and regular expressions
- **Exclude lines** to see and work on only the ones that matter
- **MASK** to start every new line with the same text
- **TABS** to set where the Tab key stops, and `TABS ON X'09'` to line up tab characters while keeping them in the file
- **SORT, BOUNDS, COLS, CUT and PASTE, CREATE, REPLACE and COPY**, with 200 steps of undo
- **Colors** for COBOL, JCL, BAL, REXX, C, Java, C#, SQL, Python, JSON, XML and others, or an all green or amber screen
- **Screen sizes** of the 3278 models 2 to 5, and any size up to 100 x 250
- **Switches on the title bar** for the colors and the screen size. They are remembered, and the window fits itself to the screen size
- **Keeps your files as they were**: encoding (UTF-8, UTF-16, Latin-1), byte order mark and line endings

Not included: the HEX display, edit macros (REXX), a real split screen (F2 goes to the file list instead), and data set or host access.

## Starting it from a command line

    Edit3270.exe [options] [file ... | folder]

On Linux, use `./Edit3270.AppImage` instead of `Edit3270.exe`.

| Option | |
|---|---|
| `--xedit` | open files in XEDIT style |
| `--view` | read only |
| `--color`, `--green`, `--amber` | color or monochrome terminal |
| `--model 2` | 24x80; also `3` (32x80), `4` (43x80) and `5` (27x132) |

The colors and screen size you choose in the editor are remembered. These options change them for one run only.

With a folder you get a list of its files. With no name at all you get the samples, copied to `Edit3270 samples` in your Documents folder. Files you have changed there are never overwritten.

## Good to know

- The **(i)** on the title bar shows the version, build time and commit, and can check for updates and install them right away.
- The only network traffic is the update check against this repository's releases.

## Credits

Made by Per Hejndorf, with Claude (Anthropic).

- [IBM 3270 font](https://github.com/rbanffy/3270font), by Ricardo Banffy and others ([licence](Edit3270/Assets/3270-FONT-LICENSE.txt))
- [Avalonia](https://avaloniaui.net) (MIT), for the window and drawing
- [Velopack](https://velopack.io) (MIT), for installs and updates

© 2026 Per Hejndorf

---

## For developers

The app is built with Avalonia on .NET 10. Installs and updates use Velopack.

| Folder | What's there |
|---|---|
| `Edit3270/Core/` | The editor itself, with no window code: screen buffer, files, commands, help text |
| `Edit3270/Core/EditorSession*.cs` | One open file: layout and Enter processing, primary, line and XEDIT commands |
| `Edit3270/TerminalView.cs` | Draws the 3270 screen and turns keys into terminal actions |
| `Edit3270/HeaderBar.cs`, `AboutWindow.cs` | The title bar and the About box |
| `Edit3270/Updater.cs` | Background download and install on exit |
| `Edit3270.Tests` | xUnit tests that drive the editor through its screen, like a terminal user |
| `samples/` | The sample files, installed with the app |
| `tools/make_icon.py` | Draws `app.ico` and `app.icns` in `Edit3270/Assets/` (Python with Pillow) |

### Build and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). You can also open `Edit3270.slnx` in a Visual Studio version that supports .NET 10.

```powershell
dotnet run --project Edit3270 -- myfile.txt
```

```powershell
dotnet test Edit3270.Tests
```

### Releases

Every push to `main` builds, tests and publishes the next version for Windows and Linux as one GitHub release (`.github/workflows/release.yml`, which runs `Edit3270/BuildRelease.ps1` with [Velopack](https://velopack.io)). To push without releasing, add `[skip ci]` to the commit message. To build the packages locally without publishing, run `Edit3270\BuildRelease.ps1 -LocalOnly`. It needs the vpk tool at the same version as the Velopack package:

```powershell
dotnet tool install -g vpk --version 1.3.39-g8d2844f
```

There is also a Mac version, which is built but not released yet. GitHub builds it for Apple and Intel processors (`.github/workflows/mac.yml`, which runs `Edit3270/BuildMac.sh`) and keeps the packages with the run.

The repository must stay public, because the update check reads its releases without logging in.

### Versioning

`BuildRelease.ps1` continues from the latest GitHub release (the first was 1.0.0) and passes the version to the build; local builds are 1.0.0. The .NET SDK adds the git commit, and [`Directory.Build.props`](Directory.Build.props) stamps the build time.

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/Edit3270/blob/changelog/CHANGELOG.md) for what changed in each release. It is rebuilt from the commit history after every release (`.github/workflows/changelog.yml`).

## License & Authorship

This project is distributed under the terms of the [MIT License](LICENSE).

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

Edit 3270 is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by IBM, Microsoft, GitHub or any other rights holder. It contains no IBM code. Product names and logos are trademarks of their respective owners and are used only to identify the products the editor is modelled on and the tools the project works with.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library and service the project uses, with version, licence, source and whether it was modified. It also records where the icon and images came from and how they are licensed.
<!-- notices:end -->
