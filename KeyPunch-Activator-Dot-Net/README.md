# KeyPunch Activator

A Windows-native WPF application for Windows activation management with encrypted API communication.

## Features

- Native WPF interface with modern Windows design
- AES-256-GCM encrypted API communication with PBKDF2 key derivation
- Secure activation commands executed from `%SystemRoot%\System32`
- Detailed activation logs and history
- Persistent configuration storage
- Real-time status dashboard
- Credit-based activation system

## Requirements

- Windows 11 (recommended) or Windows 10
- .NET 8 SDK
- Administrator privileges for activation

## Building

1. Install the .NET 8 SDK (includes WPF tooling) on a Windows machine
2. Open `KeyPunchActivator.sln` in Visual Studio or run:

   ```powershell
   dotnet build KeyPunchActivator.sln -c Release
   ```

3. The compiled application will be located at:
   `src/KeyPunchActivator.App/bin/Release/net8.0-windows10.0.19041.0/win-x64/KeyPunchActivator.App.exe`

## Running

```powershell
cd src/KeyPunchActivator.App/bin/Release/net8.0-windows10.0.19041.0/win-x64
.\KeyPunchActivator.App.exe
```

**Important:** Run as Administrator for activation to succeed.

## Project Structure

```
KeyPunch-Activator-Dot-Net/
├── KeyPunchActivator.sln
└── src/
    └── KeyPunchActivator.App/
        ├── Services/          # Business logic services
        ├── Models/            # Data models
        ├── Dialogs/           # Custom dialog windows
        ├── Utilities/          # Helper utilities
        └── Assets/            # Application assets
```

## Configuration

- **API Keys:** Stored at `%APPDATA%\KeyPunchActivator\config.json`
- **Activation Logs:** Stored in the database and accessible via the Logs page
- **Backups:** `slmgr /dlv` output backups stored at `%APPDATA%\KeyPunchActivator\backups`

## API Integration

The application communicates with a backend API using encrypted payloads:

- **Endpoint:** `POST /api/keys/next/encrypted` - Request activation key
- **Endpoint:** `POST /api/keys/report/encrypted` - Report activation result
- **Encryption:** AES-256-GCM with PBKDF2 key derivation (100,000 iterations)
- **Authentication:** API key via `X-API-Key` header

### Credit Flow

1. Client requests a key via `POST /api/keys/next/encrypted`
2. Server returns one key plus a delivery token (if credits available)
3. Client must report the activation result before another key is issued
4. Credits decrease only on successful activations
5. Repeated failures trigger temporary suspensions

## Security

- All API communications are encrypted using AES-256-GCM
- API keys and sensitive data are never logged or displayed
- Error messages are sanitized to prevent information leakage
- Activation commands are executed from system directories only

## License

See LICENSE file in the repository root.

