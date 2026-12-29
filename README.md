# Page Turner

A small PDF reader for Android phones, tablets, TV boxes and projectors, and for Windows. It shows two pages side by side, or turns them like the pages of a paper book.

[По-русски](README.ru.md)

![Two pages side by side](docs/reading.jpg)

- **No internet, no ads, no accounts.** The app does not ask for network access, and it collects nothing.
- **Small.** The APK is about 65 KB, the Windows program about 130 KB. No third-party libraries.
- **Works without a touchscreen.** You can use a TV remote, a gamepad or a keyboard.
- **Android 8.0 or newer, 64-bit Windows 10 or 11.** English, Russian and Italian.

## Download

Take the file for your device from the [latest release](https://github.com/den812/PageTurner/releases/latest):

- **Android:** open `PageTurner-1.2.apk` on the device and allow the installation.
- **Windows:** start `PageTurner-1.3.exe`; there is nothing to install. The program is not signed, so Windows may warn you the first time: press “More info”, then “Run anyway”.

## Views

| View | What you see |
| --- | --- |
| auto | two pages side by side on a wide screen, one page on a tall one |
| two pages side by side | two whole, flat pages with no fold or shadow: the best view for reading. The page turns over, or slides if you prefer |
| one page | a single page |
| book with a fold | an open book on a table; you turn the page by its corner |
| one page over the whole book | one wide page spread over both halves of the book |

You can also choose the paper (white, cream, old, evening), show the cover on its own, zoom in and switch off the rustle of the pages. The app remembers the page and the view for each book.

![A page being turned](docs/book.jpg)

![Settings](docs/settings.jpg)

![The Windows version](docs/windows.jpg)

## Controls

| | Touch | Remote control, gamepad, keyboard |
| --- | --- | --- |
| Turn the page | tap or swipe at the left or right side | left / right, Page Up / Page Down, L1 / R1, space |
| Settings | the wheel in the corner, or tap the middle of the page | OK, Enter, Menu, A, Start |
| Zoom | pinch | Settings → Size; then the arrows move the page |
| Back to the shelf | Settings → Shelf | Back, B |

On Windows:

| | Mouse | Keyboard |
| --- | --- | --- |
| Turn the page | click or drag at the left or right side, or use the wheel | arrows, Page Up / Page Down, space, Home, End |
| Settings | the wheel in the corner, or click the middle of the page | Enter |
| Zoom | Ctrl + wheel; then drag the page | + and −, 0 for the whole page |
| Full screen | Settings → Full screen | F11 |
| Open a file | drop it into the window | Ctrl + O |
| Back to the shelf | Settings → Shelf | Esc, Backspace |

A gamepad and a two-finger pinch work only on Android.

## Opening books

On Android 12 and older, the shelf finds the PDF files in the device's memory and on a USB stick. Newer versions of Android do not allow that, so press “Open a file…” once: the book then stays on the shelf. You can also open a PDF with Page Turner from a file manager.

On Windows, the shelf keeps the books you have opened. Right-click a book to take it off the shelf; the file itself stays where it is.

Password-protected PDFs cannot be opened.

## Building

### Android

You need the Android SDK (build-tools 30 or newer and one platform, android-34 or newer), a JDK and Bash. Gradle is not needed.

```bash
export ANDROID_HOME=/path/to/android-sdk JAVA_HOME=/path/to/jdk
bash build.sh
```

The result is `PageTurner.apk`. The first build creates your own signing key, `signing.keystore`. Keep it: Android installs a new version over the old one only if both are signed with the same key.

The script is used on Windows with Git Bash. It should also run on Linux and macOS, but this has not been tested.

### Windows

Run `windows\build.cmd` on 64-bit Windows 10 or 11. It uses the C# compiler of the .NET Framework that is part of Windows, so there is nothing to install. The result is `out\PageTurner.exe`.

### Files

| File | What it does |
| --- | --- |
| `src/it/pageturner/Main.java` | the shelf, the settings, keys and files |
| `src/it/pageturner/BookView.java` | draws and turns the pages |
| `src/it/pageturner/Pages.java` | renders PDF pages in the background with Android's own `PdfRenderer` |
| `src/it/pageturner/Flow.java` | wraps rows of buttons |
| `windows/Reader.cs`, `windows/BookView.cs`, `windows/Pages.cs` | the same three parts for Windows: WPF and the PDF renderer of Windows (`Windows.Data.Pdf`) |
| `res/values*/strings.xml` | the words in three languages, for both versions |

## Developer and licence

Developer: **Denis Miroshnikov** ([den812](https://github.com/den812))

© 2026 Denis Miroshnikov. Released under the [MIT License](LICENSE): you may use, change and share the program, as long as you keep the copyright line and the licence text.
