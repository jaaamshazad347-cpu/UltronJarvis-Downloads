# Ultron Jarvis Lite for Windows 10

A small, offline desktop utility for PCs with limited memory. It uses Windows speech recognition and supports a fixed set of spoken or typed commands. It has no Ollama, AI model, cloud account, or multi-gigabyte model download.

## Setup

1. Download and extract `UltronJarvis-Lite-Windows10.zip` from the [latest release](https://github.com/jaaamshazad347-cpu/UltronJarvis-Downloads/releases/latest).
2. Run `UltronJarvis.exe` and allow microphone access.
3. Voice listening starts on launch. Use **STARTUP: ON** to launch after signing into Windows.
4. Close the window with **X** to leave it running in the tray. It keeps listening; clicking or typing targets the last desktop window when possible.

Commands include `open notepad`, `open calculator`, `click 400 300`, `type hello`, `press enter`, `take screenshot`, and `stop all`. Say `help` for the command list. Repeated-click macros require confirmation. **STOP ALL** stops a macro.

This is not a screen-understanding AI: it cannot inspect the screen to infer what to click or follow arbitrary natural-language requests. Voice accuracy depends on installed Windows speech-language support; Roman Urdu recognition may be limited. The app is unsigned, so Windows SmartScreen may warn before opening it.
