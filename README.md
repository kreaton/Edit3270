# Edit 3270

[![Release](https://img.shields.io/github/v/release/kreaton/Edit3270)](https://github.com/kreaton/Edit3270/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows, Mac and Linux](https://img.shields.io/badge/platform-Windows%20%7C%20Mac%20%7C%20Linux-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![Avalonia](https://img.shields.io/badge/UI-Avalonia-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/Edit3270?style=flat&logo=github&color=yellow)](https://github.com/kreaton/Edit3270/stargazers)

⭐ If Edit 3270 earns a place on your machine, [star it on GitHub](https://github.com/kreaton/Edit3270) — it's free, made by one developer, and stars are how other people find it. I'd also be grateful if you <a href="https://www.buymeacoffee.com/phejndorf"><img src="https://img.shields.io/badge/buy%20me%20a%20coffee-FFDD00?style=flat&logo=buymeacoffee&logoColor=black" alt="buy me a coffee ☕" align="top"></a> to show your appreciation.

⬇️ **[Download for Windows](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270-win-Setup.exe)** · **Download for Mac: [Apple processor](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270-osx-arm64-Setup.pkg), [Intel](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270-osx-x64-Setup.pkg)** · **[Download for Linux](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270.AppImage)** · [How to install](#install) · [Build it yourself](#build-it-yourself) · [HOWTO guide](HOWTO.md)

⚠️ **The downloads are not code-signed. Read the [security warning](#install) before you install.**

**The mainframe editors, for the files on your PC.**

A text editor that looks and works like ISPF/PDF Edit on an IBM 3270 terminal, and like XEDIT when you ask for it. Line commands go over the line numbers, primary commands go on the command line, and nothing happens until you press Enter. It edits ordinary text files; there is no mainframe or host connection involved.

▶️ **[Watch the video on YouTube](https://youtu.be/zDTk3EEen0I)**

![Edit 3270 with the COBOL sample](images/screenshot.png)

## Install

> [!CAUTION]
> ## ⚠️ Security warning: installing unsigned programs is a risk
>
> **A program you install can do anything you can do on your computer**: read, change or delete your files, and send them to others. Your system's warnings are there to protect you. Don't make a habit of clicking past them.
>
> **These downloads are not code-signed.** Windows, macOS and Linux can't confirm who made them or that nobody has changed them. The warnings you will see are the same ones you would get for a harmful program.
>
> - **Only download from [this project's releases](https://github.com/kreaton/Edit3270/releases/latest)**, never from another site, an email or a message.
> - **Check the file.** The release page shows a **sha256** value next to each file. Compare it with your copy: `Get-FileHash <file>` in PowerShell, `shasum -a 256 <file>` on a Mac, `sha256sum <file>` on Linux. If they differ, delete the file.
> - **Never turn off** SmartScreen, Gatekeeper or your antivirus to install this or any other program.
> - **On a work computer**, ask your IT department first.
> - **If you're in doubt, don't install it.** You can read the source code and [build it yourself](#build-it-yourself) instead.

### How the code is checked

The source code on `main` is scanned with [CodeQL](https://codeql.github.com), GitHub's free security scanner, once a week and normally each time it changes. It reads the code without running it, and looks for known kinds of security mistakes, such as unsafe handling of files and input, weak encryption or passwords left in the code. It also scans the GitHub workflows that start the release builds, but not the build scripts they run. You can see [every scan](https://github.com/kreaton/Edit3270/actions/workflows/codeql.yml) and [its settings](.github/workflows/codeql.yml).

What that tells you about the risk of installing:

- **It lowers the risk of common programming mistakes** that a harmful file could take advantage of.
- **It doesn't prove the program is safe.** CodeQL looks for mistakes, not bad intentions. It isn't an antivirus, and it can miss things.
- **It checks the source code, not the file you download**, and not the code inside the libraries the program uses. It runs alongside the release build, so a release doesn't wait for the result.
- **A green check mark means that the scan finished**, not that it found nothing. GitHub shows the findings only to the project's developers.

So count it as one good sign, not a guarantee. You still have to decide whether you trust this project, and the advice above still applies.

### Windows

**[Download the installer](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270-win-Setup.exe)** and run it. If your PC doesn't have the .NET 10 Desktop Runtime yet, the installer adds it.

Expect these warnings, because the installer isn't signed and not many people have downloaded it yet:

1. **The browser** may hold the download back. In Edge, point at the file in the Downloads panel, click **⋯** and choose **Keep**, then **Show more** and **Keep anyway**.
2. **"Windows protected your PC"** may appear when you start the installer. Click **More info**, then **Run anyway**.

The [illustrated install guide](https://kreaton.github.io/WindowsApps/#install) shows each step, and also covers [other blockers](https://kreaton.github.io/WindowsApps/#blocked) such as Smart App Control, antivirus and work PCs.

### Mac

Download the installer for your Mac. **Apple menu > About This Mac** shows which processor it has:

- **[Apple processor](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270-osx-arm64-Setup.pkg)** (M1 or newer)
- **[Intel processor](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270-osx-x64-Setup.pkg)**

.NET is included. macOS stops the installer the first time, because it isn't signed with an Apple certificate:

1. Open the downloaded file. macOS says it can't verify it. Click **Done**, not Move to Trash.
2. Open **System Settings > Privacy & Security**, scroll down to the message about the file and click **Open Anyway**.
3. Confirm with your password or Touch ID, and follow the installer.

Or remove the mark that macOS puts on downloaded files, in Terminal, and then open the installer (for Intel, write `x64` instead of `arm64`):

```bash
xattr -d com.apple.quarantine ~/Downloads/Edit3270-osx-arm64-Setup.pkg
```

A Mac managed by a company or school may not allow this. Mac support is new: it has been tested on GitHub's build machines with macOS 15 (Intel) and macOS 26 (Apple processor), not yet on a Mac in daily use. If you try it, please [report how it goes](https://github.com/kreaton/Edit3270/issues). The [HOWTO](HOWTO.md) covers the keys that differ.

### Linux

**[Download the AppImage](https://github.com/kreaton/Edit3270/releases/latest/download/Edit3270.AppImage)**, a single file for 64-bit Intel and AMD PCs that includes .NET. There is nothing to install and no signing warning, but Linux doesn't run a downloaded file until you make it executable with `chmod +x`. In a terminal:

```bash
mkdir -p ~/Applications
mv ~/Downloads/Edit3270.AppImage ~/Applications/
chmod +x ~/Applications/Edit3270.AppImage
~/Applications/Edit3270.AppImage
```

You only need the last line the next time. Without a terminal: right-click the file, open **Properties** and allow it to run as a program.

It has to stay in a folder you can write to, so it can update itself. Linux support is new: it has been tested on Ubuntu 24.04 and 26.04 with the Xfce window manager, and on 24.04 with the GNOME one, on virtual X11 screens only. If you try it on something else, please [report how it goes](https://github.com/kreaton/Edit3270/issues).

### Build it yourself

You don't have to trust the finished downloads. All the source code is here, so you can read it and build the program on your own computer. You need [Git](https://git-scm.com/downloads) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The commands are the same on Windows, Mac and Linux:

```bash
git clone https://github.com/kreaton/Edit3270.git
cd Edit3270
dotnet publish Edit3270 -c Release -o app
```

Then start it. On Windows:

```powershell
.\app\Edit3270.exe
```

On a Mac or Linux:

```bash
./app/Edit3270
```

The build downloads the libraries listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) from nuget.org. A copy you built doesn't update itself: run `git pull` and the `dotnet publish` line again to get a newer version.

### Updates

**You only need to install it once: the installed app updates itself.** It checks for a newer version each time it starts, downloads it in the background and installs it when you close the app.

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
- **Function keys you can change**: PF1 to PF24, in ISPF and XEDIT style. `KEYS 12 :TS` makes F12 split the line at the cursor
- **Find and change** with words, columns, labels, picture strings, hexadecimal and regular expressions
- **Exclude lines** to see and work on only the ones that matter
- **MASK** to start every new line with the same text
- **TABS** to set where the Tab key stops, and `TABS ON X'09'` to line up tab characters while keeping them in the file
- **SORT, BOUNDS, COLS, CUT and PASTE, CREATE, REPLACE and COPY**, with 200 steps of undo
- **Colors** for COBOL, JCL, BAL, REXX, C, Java, C#, SQL, Python, JSON, XML and others, or an all green or amber screen
- **Screen sizes** of the 3278 models 2 to 5, and any size from 24 x 80 to 100 x 250: type `MODEL 50 160` on the command line for 50 lines of 160 characters
- **Switches on the title bar** for the colors and the screen size. They are remembered, and the window fits itself to the screen size
- **Keeps your files as they were**: encoding (UTF-8, UTF-16, Latin-1), byte order mark and line endings

Not included: the HEX display, edit macros (REXX), a real split screen (F2 goes to the file list instead), and data set or host access.

## Starting it from a command line

    Edit3270.exe [options] [file ... | folder]

On Linux, use `~/Applications/Edit3270.AppImage` instead of `Edit3270.exe`, and on a Mac `"/Applications/Edit 3270.app/Contents/MacOS/Edit3270"`.

| Option | |
|---|---|
| `--xedit` | open files in XEDIT style |
| `--view` | read only |
| `--color`, `--green`, `--amber` | color or monochrome terminal |
| `--model 2` | 24x80; also `3` (32x80), `4` (43x80) and `5` (27x132), or any size, such as `50x160` |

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

The app is built with Avalonia on .NET 10. Installs and updates use Velopack. [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) describes the design, the components and every class.

| Folder | What's there |
|---|---|
| `Edit3270/Core/` | The editor itself, with no window code: screen buffer, files, commands, help text |
| `Edit3270/Core/EditorSession*.cs` | One open file: layout and Enter processing, primary, line and XEDIT commands |
| `Edit3270/TerminalView.cs` | Draws the 3270 screen and turns keys into terminal actions |
| `Edit3270/HeaderBar.cs`, `AboutWindow.cs` | The title bar and the About box |
| `Edit3270/Updater.cs` | Background download and install on exit |
| `Edit3270.Tests` | xUnit tests that drive the editor through its screen, like a terminal user |
| `samples/` | The sample files, installed with the app |
| `docs/ARCHITECTURE.md` | Design, components and classes |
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

Every push to `main` builds, tests and publishes the next version for Windows, Mac and Linux as one GitHub release (`.github/workflows/release.yml`, which runs `Edit3270/BuildMac.sh` on Macs and then `Edit3270/BuildRelease.ps1`, with [Velopack](https://velopack.io)). To push without releasing, add `[skip ci]` to the commit message. To build the Windows and Linux packages locally without publishing, run `Edit3270\BuildRelease.ps1 -LocalOnly`. It needs the vpk tool at the same version as the Velopack package:

```powershell
dotnet tool install -g vpk --version 1.3.39-g8d2844f
```

The Mac packages can only be built on a Mac: `bash Edit3270/BuildMac.sh arm64` or `x64`.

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
