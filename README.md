# Page Turner

A small PDF reader for Android phones, tablets, TV boxes and projectors. It shows two pages side by side, or turns them like the pages of a paper book.

[По-русски](README.ru.md)

![Two pages side by side](docs/reading.jpg)

- **No internet, no ads, no accounts.** The app does not ask for network access, and it collects nothing.
- **Small.** The APK is about 65 KB and uses no third-party libraries.
- **Works without a touchscreen.** You can use a TV remote, a gamepad or a keyboard.
- **Android 8.0 or newer.** English, Russian and Italian.

## Download

Take `PageTurner-1.2.apk` from the [latest release](https://github.com/den812/PageTurner/releases/latest), open it on the device and allow the installation.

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

## Controls

| | Touch | Remote control, gamepad, keyboard |
| --- | --- | --- |
| Turn the page | tap or swipe at the left or right side | left / right, Page Up / Page Down, L1 / R1, space |
| Settings | the wheel in the corner, or tap the middle of the page | OK, Enter, Menu, A, Start |
| Zoom | pinch | Settings → Size; then the arrows move the page |
| Back to the shelf | Settings → Shelf | Back, B |

## Opening books

On Android 12 and older, the shelf finds the PDF files in the device's memory and on a USB stick. Newer versions of Android do not allow that, so press “Open a file…” once: the book then stays on the shelf. You can also open a PDF with Page Turner from a file manager.

Password-protected PDFs cannot be opened.

## Building

You need the Android SDK (build-tools 30 or newer and one platform, android-34 or newer), a JDK and Bash. Gradle is not needed.

```bash
export ANDROID_HOME=/path/to/android-sdk JAVA_HOME=/path/to/jdk
bash build.sh
```

The result is `PageTurner.apk`. The first build creates your own signing key, `signing.keystore`. Keep it: Android installs a new version over the old one only if both are signed with the same key.

The script is used on Windows with Git Bash. It should also run on Linux and macOS, but this has not been tested.

| File | What it does |
| --- | --- |
| `src/it/pageturner/Main.java` | the shelf, the settings, keys and files |
| `src/it/pageturner/BookView.java` | draws and turns the pages |
| `src/it/pageturner/Pages.java` | renders PDF pages in the background with Android's own `PdfRenderer` |
| `src/it/pageturner/Flow.java` | wraps rows of buttons |

## Plans

- A version for Windows (x64) with the same views, page turning and settings. There is no date for it yet.

## Developer and licence

Developer: **Denis Miroshnikov** ([den812](https://github.com/den812))

© 2026 Denis Miroshnikov. Released under the [MIT License](LICENSE): you may use, change and share the program, as long as you keep the copyright line and the licence text.
