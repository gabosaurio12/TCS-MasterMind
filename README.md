# MasterMind: Race For The Code!

A code-breaking game for LAN multiplayer. A WPF client talks to a WCF server that keeps the secret code, validates every try and resolves each round.

## Features

- **Two match modes**: *Tries* (limited attempts) and *TimeTrial* (countdown per difficulty, unlimited attempts).
- **Rooms**: public rooms and private rooms joined by a 6-digit code, with invitations to friends by email.
- **Social**: friends, friend requests, lobby chat with profanity filtering, player reports.
- **Accounts**: registration with email verification, guest players, profiles, avatars and personal records.
- **Authoritative server**: the secret code never leaves the server; match outcomes and timers are decided there.

## Tech stack

| Part | Technology |
| --- | --- |
| Client | WPF, MVVM, .NET Framework 4.7.2 |
| Server | WCF self-hosted over `net.tcp`, .NET Framework 4.7.2 |
| Data | Microsoft SQL Server Express, Entity Framework 6.5.2 |
| Tests | NUnit (server), FlaUI + UI Automation (client) |

## Getting started

### Requirements

- Windows with Visual Studio (or MSBuild) that can build .NET Framework 4.7.2 projects.
- Microsoft SQL Server Express.
- An SMTP account to send verification and invitation emails.

> The legacy client and server projects are built with MSBuild or Visual Studio. `dotnet build` does not work for them.

### 1. Create the database

Run the scripts in `database/` in this order:

1. `MasterMind_Database.sql`: creates the `MasterMind` database.
2. `MasterMind_Tables.sql`: creates the tables.
3. `MasterMind_Data.sql`: seeds the catalogs (game modes, difficulties, colors, privacy, report reasons, request status).
4. `MasterMind_Triggers.sql`: creates `trigger_IncrementReportCount`.

The `MasterMind_Login` SQL login is not created by any script. Create it manually before running the server.

Existing databases also need the `database/MasterMind_Alter*.sql` scripts (verification code expiry, guests, blocking, match round state).

### 2. Configure the server

Copy `src-server/MasterMind_Server/.env.example` to `.env` in the same folder and fill in:

```ini
DB_SOURCE=<your SQL Server Express instance, e.g. .\SQLEXPRESS>
DB_NAME=MasterMind
DB_USER=MasterMind_Login
DB_PASSWORD=<password>

SMTP_SERVER=smtp.example.com
SMTP_PORT=587
SMTP_LOGIN=<login>
SMTP_KEY=<key>
SMTP_SENDER=mastermind@example.com
```

`SERVER_IP` is optional. When empty, the server advertises the first private IPv4 of an active Ethernet or Wi-Fi adapter.

### 3. Open the firewall on the server machine

The server listens on seven TCP ports: 8081 (Player), 8083 (Code), 8085 (Friends), 8087 (Room), 8089 (Lobby), 8093 (Avatar) and 8095 (Match). Run this in an elevated PowerShell:

```powershell
New-NetFirewallRule -DisplayName "MasterMind Server - WCF TCP" -Direction Inbound -Protocol TCP -LocalPort 8081,8083,8085,8087,8089,8093,8095 -Action Allow -Profile Domain,Private,Public
```

Without this rule, clients on other machines cannot connect.

### 4. Build and run the server

Open `src-server/MasterMind_Server/MasterMind_Server.slnx` in Visual Studio, build, and run. The console prints `Server is running on <ip>`. Use that IP for the client.

### 5. Configure and run the client

Copy `src/MasterMind_Client/.env.example` to `.env` next to the client project and set the server address:

```ini
SERVER_HOST=192.168.1.20
```

Leave it empty to use `127.0.0.1` when the server runs on the same machine. Build `src/MasterMind_Client/MasterMind_Client.slnx` and run `MasterMind_Client.exe` from Visual Studio, so the working directory contains the `.env` file.

## Running the tests

Server tests (run on Windows against the real test database):

```bash
nunit3-console.exe src-server/MasterMind_Server.Tests/bin/Debug/MasterMind_Server.Tests.dll --workers=1
```

Client UI tests launch the built client and need a reachable server and database:

```bash
dotnet test src/MasterMind_Client.Tests
```

The client UI fixtures share accounts and are not parallel-safe, so run them one at a time.

Set `MASTERMIND_CLIENT_EXE` to point the UI tests at a different build of the client. The fixed verification code `00000` works only in Debug builds with `ENABLE_TEST_VERIFICATION_CODE=true` and `TEST_VERIFICATION_USERNAME=TestUser` in the server `.env`.

## Documentation

- Architecture, use cases, deployment, database and test documentation: [`docs/ascii/`](docs/ascii/index.adoc).
- Database scripts: [`database/`](database/).

## Contributing

- `main` is stable. Work on `feature/*`, `fix/*`, `refactor/*`, `exp/*` or `hotfix/*` branches.
- Merge into `main` through a Pull Request. Do not push directly to `main`.
- Use commit prefixes such as `feat:`, `fix:`, `refactor:`, `config:` and `docs:`, with a descriptive message.

## Maintainers

Maintained by the TCS MasterMind team. Repository: <https://github.com/gabosaurio12/TCS-MasterMind>.
