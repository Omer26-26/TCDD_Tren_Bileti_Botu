# TCDD Train Ticket Bot

A .NET 8 console application that monitors empty economy-class seats for selected routes and dates on the TCDD e-ticket platform. The app opens the e-ticket website with Playwright, captures the required request data from the user's search, checks seat availability at regular intervals, and can send Telegram notifications when seats become available.

## Features

- Opens the TCDD e-ticket website with Playwright/Chromium
- Captures route, date, token, header, and cookie data from a trip search
- Checks available seats for a selected date
- Optional hour filter, such as monitoring only 18:xx departures
- Reports only economy-class availability
- Sends instant Telegram notifications when seats are found
- Waits for a new browser search when the session token expires
- Optional heartbeat URL ping support

## Technologies

- C# / .NET 8
- Microsoft Playwright
- Microsoft.Extensions.Configuration
- Telegram Bot API

## Project Structure

```text
TCDD_Tren_Bileti_Botu/
├── TCDD.sln
├── TCDD/
│   ├── Program.cs
│   ├── TCDDService.cs
│   ├── TelegramService.cs
│   ├── TCDDRequest.cs
│   ├── Services/SeatAvailabilityParser.cs
│   ├── stations.json
│   ├── appsettings.example.json
│   ├── TCDDBiletBot.csproj
│   └── Models/
│       ├── AppSettings.cs
│       └── SeferModels.cs
├── TCDD.Tests/
│   ├── TCDD.Tests.csproj
│   └── SeatAvailabilityParserTests.cs
└── .gitignore
```

## Installation

1. Clone the repository:

```bash
git clone https://github.com/Omer26-26/TCDD_Tren_Bileti_Botu.git
cd TCDD_Tren_Bileti_Botu
```

2. Restore dependencies:

```bash
dotnet restore
```

3. Install the Playwright Chromium browser:

```bash
dotnet build
pwsh TCDD/bin/Debug/net8.0/playwright.ps1 install chromium
```

If you use Windows PowerShell, you can use `powershell` instead of `pwsh`.

4. Copy the example settings file:

```bash
copy TCDD\appsettings.example.json TCDD\appsettings.json
```

For macOS/Linux:

```bash
cp TCDD/appsettings.example.json TCDD/appsettings.json
```

5. Fill in your own values in `TCDD/appsettings.json`.

## Configuration

`appsettings.json` is intentionally not committed. Keep sensitive values such as Telegram bot tokens, chat IDs, TCDD bearer tokens, and heartbeat URLs in that local file.

```json
{
  "Telegram": {
    "BotToken": "YOUR_TELEGRAM_BOT_TOKEN",
    "ChatId": "YOUR_TELEGRAM_CHAT_ID"
  },
  "TCDD": {
    "BinisIstasyonAdi": "ESKISEHIR",
    "InisIstasyonAdi": "SELCUKLU YHT (KONYA)",
    "Tarihler": ["2026-05-30"],
    "KontrolAraligi": 60,
    "BelirliSaat": false,
    "Saat": "",
    "BearerToken": "",
    "HeartbeatUrl": ""
  }
}
```

## Usage

```bash
dotnet run --project TCDD/TCDDBiletBot.csproj
```

When the application starts, it opens the TCDD e-ticket site in Chromium. Choose the departure station, arrival station, and date on the website, then run a trip search. The program captures the related API request and asks for the date and optional hour filter from the console.

Press `Ctrl+C` to stop the bot safely.

## Windows Release

Download the `win-x64` ZIP from the GitHub Releases page, extract it, copy `appsettings.example.json` to `appsettings.json`, and start `TCDDBiletBot.exe`. The package includes the .NET runtime; Playwright Chromium still needs to be installed once with the included Playwright script.

## Tests

```bash
dotnet test TCDD.sln
```

The unit tests cover economy-class filtering, exact hour matching, invalid filters, and empty API responses without contacting TCDD or Telegram.

## Security Notes

- Do not commit `appsettings.json`.
- Do not share your Telegram bot token or chat ID.
- The TCDD bearer token is session-based; when it expires, the app asks you to search again.
- If you accidentally expose a token, rotate it from Telegram BotFather or the related service immediately.

## License

This project is licensed under the [MIT License](LICENSE).
