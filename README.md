# Shiritori — .NET MAUI (Windows + Android)

This is the cross-platform MAUI version of the Shiritori game. It uses one shared C# game model and Gemini service, with a MAUI interface that runs on Windows desktop and Android.

## Screens

- **Title** — Play, Learn the rules, Score history, and secure Gemini API-key setup.
- **Rules** — The game rules from the supplied presentation.
- **Shiritori** — Word chain, Gemini's last response, input, Send, and New game.
- **Score history** — Game number, score (words submitted), and result.

The score history is currently kept in memory for the duration of the app session; it is not persisted between launches.

## Requirements

- Visual Studio 2022 17.8 or later (a recent version is recommended).
- .NET 10 SDK.
- **.NET Multi-platform App UI development** workload.
- For Android: Android SDK and an emulator or USB-connected Android device.
- For Windows: Windows 10/11 and the Windows App SDK components installed by the MAUI workload.

## Open and run on Windows

1. Extract the ZIP.
2. Open `ShiritoriGame.sln` in Visual Studio.
3. Select the `GeminiShiritori` project and choose the `Windows Machine` run target.
4. Press F5.

## Run on Android

1. In Visual Studio, select an Android emulator or connect an Android device with USB debugging enabled.
2. Accept any device/emulator setup prompts.
3. Select the `GeminiShiritori` startup project and press F5.

## Configure Gemini

On the app's title screen, paste your Gemini API key into the password field and tap/click **Save API key**. The app stores it using MAUI `SecureStorage` on that device. The key is not included in the source code or ZIP. Each device needs its own key.

The service currently uses the model name `gemini-3.6-flash`, carried forward from the earlier project. If that model is not available to your Google AI Studio API key, change the model string in `ViewModels/MainViewModel.cs` to a model enabled for your account.

**Security note:** A mobile or desktop client that calls Gemini directly must contain the user's API key locally. SecureStorage protects it at rest on the device, but this is not a substitute for a server-side proxy in a publicly distributed app. For public release, put Gemini calls behind a backend service and do not ship a shared API key in the app.

## Tests

`GeminiShiritori.Tests` is a standalone .NET 10 console test runner for the shared game model and Gemini protocol. It links the model and Gemini source files directly, so it does not depend on MAUI. Run it from a terminal with:

```bash
dotnet run --project GeminiShiritori.Tests
```

## Project layout

```text
GeminiShiritori/
  Commands/       RelayCommand
  Gemini/         Gemini REST service and response protocol
  Models/         Shiritori rules, turns, history, and move results
  ViewModels/     MainViewModel and score model
  Views/          Title, rules, game, and score-history ContentViews
  Platforms/
    Android/      Android entry point and internet permission
    Windows/      Windows App SDK entry point
  Resources/
    Images/       Background image from the prior design
  App.xaml        Shared colors and control styles
  MainPage.xaml   Hosts and switches between the four views
  MauiProgram.cs  MAUI dependency-injection setup
```


## If ContentPage / InitializeComponent / BindingContext errors appear

These errors usually mean the MAUI workload or XAML build is not active. In Visual Studio Installer, choose Modify for Visual Studio Community 2026 and install the **.NET Multi-platform App UI development** workload. Then restart Visual Studio, right-click the solution and choose **Restore NuGet Packages**, then **Build > Rebuild Solution**. Confirm the MAUI project is the startup project and that its `.csproj` contains `<UseMaui>true</UseMaui>` and targets `net10.0-android` / `net10.0-windows10.0.19041.0`.
