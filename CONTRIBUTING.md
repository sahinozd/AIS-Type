# Contributing to AIS-Type

Thanks for your interest in contributing!

## Getting started

1. Install the .NET 10 SDK.
2. Clone the repository and run the game:

   ```powershell
   dotnet run --project .\src\AIS-Type
   ```

3. Run the deterministic self-tests before opening a pull request:

   ```powershell
   dotnet run -c Release --project .\src\AIS-Type -- --self-test
   ```

   And the rendering smoke test:

   ```powershell
   dotnet run -c Release --project .\src\AIS-Type -- --smoke-test
   ```

## Guidelines

* Keep gameplay changes covered by a self-test in `src/AIS-Type/Testing/SelfTest.cs` where possible.
* Preserve the artwork attribution (see the README); the ship and boss sprites are CC BY-SA 3.0.
* Keep the game fully offline: no network calls, no telemetry.
* One focused change per pull request.

## Reporting bugs and ideas

Open an issue describing what happened, what you expected, and the mission or screen where it occurred.

## Support the project

If you enjoy the game, you can support development on [Ko-fi](https://ko-fi.com/sahinozd).
