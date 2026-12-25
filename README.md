# Ultron Jarvis for Windows 10

This build listens using Windows' local speech recognition and sends each recognized voice request, plus an optional current-screen image, to a local Ollama vision model. It does not stream microphone audio or screen images to a cloud AI service. Initial model download requires internet; inference runs on the PC and may be slow on lower-end hardware.

## Setup

1. Install [Ollama for Windows](https://ollama.com/download/windows).
2. Open PowerShell or Command Prompt and run:

   ```powershell
   ollama pull qwen2.5vl:3b
   ```

   The model download is several gigabytes. Keep enough disk space available.
3. Download and extract `UltronJarvis-Windows10.zip` from the [latest release](https://github.com/jaaamshazad347-cpu/UltronJarvis-Downloads/releases/latest).
4. Run `UltronJarvis.exe`. Leave Ollama running in the background.
5. Keep the default endpoint (`http://localhost:11434`) and model (`qwen2.5vl:3b`), then click **CHECK LOCAL AI**.
6. Allow microphone access. Voice recognition starts when the app launches. Use **STOP LISTEN** to pause; use **STARTUP: ON** if it should launch after you sign in to Windows.

The app captures the primary screen only when it processes a voice or typed request, if **Attach screen per request** is checked. That image goes to the local Ollama service on the same PC. It is not continuously analyzing the screen between requests. Recognition language depends on Windows speech-language support; Roman Urdu transcription may be less reliable than supported Windows languages.

The assistant can suggest basic app-opening, clicking, and typing actions. Destructive, sending, purchasing, or security-changing actions are not automated; repeated-click macros ask for confirmation. Use **STOP ALL** to cancel a running AI request or stop speech output. Do not use desktop automation for passwords or other secrets.

The app is unsigned, so Windows SmartScreen may warn before opening it. Only run it if you trust the source. APK files are for Android and cannot run on Windows.
