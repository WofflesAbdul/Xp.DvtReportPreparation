# XP DVT Report Preparation

Windows Forms application for preparing XP Power DVT report workbooks.

## Project Structure

```text
Xp.DvtReportPreparation/
├── Xp.DvtReportPreparation.App/
│   └── Xp.DvtReportPreparation.App.csproj
├── PublishSettings.example.props
├── .gitignore
└── Xp.DvtReportPreparation.slnx
```

## Development Prerequisites

- Visual Studio with Windows Forms development support.
- .NET Framework 4.8 Developer Pack / Targeting Pack.
- Microsoft Excel desktop application (required for Excel-related functionality).

## Getting Started

1. Clone the repository:

   ```powershell
   git clone https://github.com/WofflesAbdul/Xp.DvtReportPreparation.git
   ```

2. Open `Xp.DvtReportPreparation.slnx` in Visual Studio.

3. Restore any required dependencies when prompted.

4. Build the solution using the `Release` or `Debug` configuration.

5. Run the application from Visual Studio.

## ClickOnce Publishing

The application uses ClickOnce for deployment through an internal network share.

Publishing configuration is intentionally excluded from source control because it contains machine-specific or organisation-specific settings.

### 1. Configure the deployment location

In the solution root, create a copy of:

`PublishSettings.example.props`

Name the copy:

`PublishSettings.local.props`

Update `ClickOnceInstallUrl` with the intended ClickOnce deployment location.

The local configuration file is excluded from Git.

### 2. Configure the signing certificate

ClickOnce manifests must be signed during publishing.

For local development and testing, each developer may create and use their own temporary ClickOnce signing certificate. Configure the certificate filename and thumbprint in `PublishSettings.local.props`.

Do not commit signing certificates or private keys to source control.

**Important:** Do not publish to the shared production deployment location using an individual developer's temporary certificate. Production deployment requires a stable signing certificate shared securely among authorised publishers. Changing the signing identity can affect existing ClickOnce installations and their ability to receive updates.

### 3. Publish

Open Developer PowerShell from Visual Studio and run the following command from the solution root:

```powershell
msbuild .\Xp.DvtReportPreparation.App\Xp.DvtReportPreparation.App.csproj /t:Publish /p:Configuration=Release /p:PublishDir="C:\Temp\Xp.DvtReportPreparation\"
```

The ClickOnce deployment files will be generated in the specified output directory.

### 4. Deploy

Copy the generated publishing output, including:

- `setup.exe`
- `Xp.DvtReportPreparation.App.application`
- `Application Files/`

to the configured deployment location.

Ensure the existing deployment files are updated together so that the deployment manifest and application files remain consistent.

## Source Control Notes

The following files and directories are intentionally excluded from Git:

- `PublishSettings.local.props` — local ClickOnce deployment configuration.
- `*.pfx` and `*.p12` — signing certificates and private keys.
- `bin/` and `obj/` — generated build output.
- `.vs/` — Visual Studio user-specific files.
- `app.publish/` and `publish/` — generated publishing output.

Only commit source files, shared project configuration, and documentation.
