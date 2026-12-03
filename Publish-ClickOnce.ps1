[CmdletBinding()]
param(
    [switch]$ValidateOnly,
    [switch]$PrepareOnly
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$project = Join-Path $PSScriptRoot 'Xp.DvtReportPreparation.App\Xp.DvtReportPreparation.App.csproj'
$settingsPath = Join-Path $PSScriptRoot 'PublishSettings.props'
$manifestName = 'Xp.DvtReportPreparation.App.application'
$appName = 'Xp.DvtReportPreparation.App'

# Validate local publishing configuration.
foreach ($path in @($project, $settingsPath, (Join-Path $PSScriptRoot 'PublishSettings.local.props'))) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Required publishing file not found: $path"
    }
}

[xml]$settings = Get-Content -LiteralPath $settingsPath
$deploymentNode = $settings.SelectSingleNode("//*[local-name()='ClickOnceDeploymentPath']")

if ($null -eq $deploymentNode -or [string]::IsNullOrWhiteSpace($deploymentNode.InnerText)) {
    throw 'ClickOnceDeploymentPath is missing from PublishSettings.props.'
}

$publishPath = $deploymentNode.InnerText.Trim().TrimEnd('\')

if (-not (Test-Path -LiteralPath $publishPath -PathType Container)) {
    throw "Deployment location is unavailable: $publishPath"
}

# Locate MSBuild.
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = $null

if (Test-Path -LiteralPath $vswhere) {
    $candidates = @(
        & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe'
    )

    $msbuild = $candidates |
        Where-Object { $_ -match '\\amd64\\MSBuild\.exe$' } |
        Select-Object -First 1

    if (-not $msbuild) {
        $msbuild = $candidates | Select-Object -First 1
    }
}

if (-not $msbuild) {
    $command = Get-Command msbuild.exe -ErrorAction SilentlyContinue
    if ($command) {
        $msbuild = $command.Source
    }
}

if (-not $msbuild -or -not (Test-Path -LiteralPath $msbuild)) {
    throw 'MSBuild could not be located. Install Visual Studio Build Tools or make MSBuild available in PATH.'
}

# Read and increment the currently deployed ClickOnce version.
$deploymentManifest = Join-Path $publishPath $manifestName

if (-not (Test-Path -LiteralPath $deploymentManifest -PathType Leaf)) {
    throw "Existing deployment manifest not found: $deploymentManifest"
}

[xml]$currentManifest = Get-Content -LiteralPath $deploymentManifest
$currentIdentity = $currentManifest.SelectSingleNode("//*[local-name()='assemblyIdentity']")

if ($null -eq $currentIdentity) {
    throw 'Could not read the current ClickOnce deployment version.'
}

$currentVersion = [version]::new(0, 0, 0, 0)

if (-not [version]::TryParse($currentIdentity.GetAttribute('version'), [ref]$currentVersion)) {
    throw "Invalid current deployment version: $($currentIdentity.GetAttribute('version'))"
}

if ($currentVersion.Revision -eq [int]::MaxValue) {
    throw 'ClickOnce revision has reached its maximum value.'
}

$nextVersion = '{0}.{1}.{2}.{3}' -f `
    $currentVersion.Major, $currentVersion.Minor, $currentVersion.Build, ($currentVersion.Revision + 1)

$versionFolderName = "${appName}_$($nextVersion.Replace('.', '_'))"
$remoteVersionFolder = Join-Path $publishPath "Application Files\$versionFolderName"

if (Test-Path -LiteralPath $remoteVersionFolder) {
    throw "Version folder already exists. Refusing to overwrite: $remoteVersionFolder"
}

Write-Host "Current deployment version: $currentVersion"
Write-Host "Next deployment version:    $nextVersion"
Write-Host "Deployment location:        $publishPath"
Write-Host "MSBuild:                    $msbuild"

if ($ValidateOnly) {
    Write-Host "`nValidation completed. No files were modified."
    return
}

# Publish locally.
$localPublishPath = Join-Path $env:TEMP "Xp.DvtReportPreparation-$nextVersion-$PID"

if (Test-Path -LiteralPath $localPublishPath) {
    throw "Temporary publish directory already exists: $localPublishPath"
}

$arguments = @(
    $project
    '/t:Publish'
    '/p:Configuration=Release'
    '/p:Platform=AnyCPU'
    "/p:PublishDir=$localPublishPath"
    "/p:ApplicationRevision=$($currentVersion.Revision + 1)"
    '/p:BootstrapperEnabled=true'
    '/v:minimal'
)

Write-Host "`nPublishing locally..."
& $msbuild @arguments

if ($LASTEXITCODE -ne 0) {
    throw "MSBuild publishing failed with exit code $LASTEXITCODE."
}

# Validate local publish output and version.
$localManifestPath = Join-Path $localPublishPath $manifestName
$setupPath = Join-Path $localPublishPath 'setup.exe'
$localVersionFolder = Join-Path $localPublishPath "Application Files\$versionFolderName"

foreach ($path in @($localManifestPath, $setupPath, $localVersionFolder)) {
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Expected publish output is missing: $path"
    }
}

[xml]$localManifest = Get-Content -LiteralPath $localManifestPath
$localIdentity = $localManifest.SelectSingleNode("//*[local-name()='assemblyIdentity']")

if ($null -eq $localIdentity -or $localIdentity.GetAttribute('version') -ne $nextVersion) {
    throw "Local publish version does not match expected version $nextVersion."
}

$localFiles = @(Get-ChildItem -LiteralPath $localPublishPath -Recurse -File)

if ($localFiles.Count -eq 0) {
    throw 'Local publish output contains no files.'
}

Write-Host "Local publish verified: $nextVersion ($($localFiles.Count) files)"

if ($PrepareOnly) {
    Write-Host "`nPreparation completed. No deployment files were modified."
    Write-Host "Local publish: $localPublishPath"
    return
}

# Back up the deployment manifest and any existing files that will be replaced.
$backupRoot = Join-Path $env:TEMP "Xp.DvtReportPreparation-Backup-$nextVersion-$PID"

if (Test-Path -LiteralPath $backupRoot) {
    throw "Backup directory already exists: $backupRoot"
}

New-Item -ItemType Directory -Path $backupRoot | Out-Null

$manifestBackup = Join-Path $backupRoot $manifestName
Copy-Item -LiteralPath $deploymentManifest -Destination $manifestBackup

$copiedFiles = [System.Collections.Generic.List[object]]::new()
$manifestPublicationStarted = $false

try {
    # Copy all payload files except the deployment manifest.
    Write-Host "`nCopying application files..."

    foreach ($file in $localFiles) {
        $relativePath = $file.FullName.Substring($localPublishPath.Length).TrimStart('\')

        if ($relativePath -ieq $manifestName) {
            continue
        }

        $destination = Join-Path $publishPath $relativePath
        $directory = Split-Path -Path $destination -Parent
        $existed = Test-Path -LiteralPath $destination -PathType Leaf
        $fileBackup = $null

        if ($existed) {
            $fileBackup = Join-Path $backupRoot "Payload\$relativePath"
            $backupDirectory = Split-Path -Path $fileBackup -Parent

            [System.IO.Directory]::CreateDirectory($backupDirectory) | Out-Null
            [System.IO.File]::Copy($destination, $fileBackup, $true)
        }

        $copiedFiles.Add([pscustomobject]@{
            Destination = $destination
            Existed = $existed
            Backup = $fileBackup
        })

        [System.IO.Directory]::CreateDirectory($directory) | Out-Null
        [System.IO.File]::Copy($file.FullName, $destination, $true)

        $sourceHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        $destinationHash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash

        if ($sourceHash -ne $destinationHash) {
            throw "SHA-256 verification failed: $relativePath"
        }

        Write-Host "VERIFIED | $relativePath"
    }

    # Publish the deployment manifest last.
    Write-Host "`nPublishing deployment manifest..."

    $manifestPublicationStarted = $true
    Copy-Item -LiteralPath $localManifestPath -Destination $deploymentManifest -Force

    $sourceHash = (Get-FileHash -LiteralPath $localManifestPath -Algorithm SHA256).Hash
    $destinationHash = (Get-FileHash -LiteralPath $deploymentManifest -Algorithm SHA256).Hash

    if ($sourceHash -ne $destinationHash) {
        throw 'Deployment manifest SHA-256 verification failed.'
    }

    [xml]$finalManifest = Get-Content -LiteralPath $deploymentManifest
    $finalIdentity = $finalManifest.SelectSingleNode("//*[local-name()='assemblyIdentity']")

    if ($null -eq $finalIdentity -or $finalIdentity.GetAttribute('version') -ne $nextVersion) {
        throw 'Final deployment version verification failed.'
    }
}
catch {
    $failure = $_
    $rollbackErrors = [System.Collections.Generic.List[string]]::new()

    Write-Warning 'Publishing failed. Attempting to restore the previous deployment.'

    for ($i = $copiedFiles.Count - 1; $i -ge 0; $i--) {
        $entry = $copiedFiles[$i]

        try {
            if ($entry.Existed) {
                Copy-Item -LiteralPath $entry.Backup -Destination $entry.Destination -Force
            }
            elseif (Test-Path -LiteralPath $entry.Destination) {
                Remove-Item -LiteralPath $entry.Destination -Force
            }
        }
        catch {
            $rollbackErrors.Add("$($entry.Destination): $($_.Exception.Message)")
        }
    }

    if ($manifestPublicationStarted) {
        try {
            Copy-Item -LiteralPath $manifestBackup -Destination $deploymentManifest -Force
            Write-Host 'RESTORED | Deployment manifest'
        }
        catch {
            $rollbackErrors.Add("Manifest: $($_.Exception.Message)")
        }
    }

    if (Test-Path -LiteralPath $remoteVersionFolder) {
        try {
            Remove-Item -LiteralPath $remoteVersionFolder -Recurse -Force
            Write-Host 'CLEANED | Incomplete version folder'
        }
        catch {
            $rollbackErrors.Add("Version folder: $($_.Exception.Message)")
        }
    }

    if ($rollbackErrors.Count -gt 0) {
        throw "Publishing failed: $($failure.Exception.Message)`nRollback also encountered errors:`n$($rollbackErrors -join "`n")`nBackup: $backupRoot"
    }

    throw "Publishing failed. Previous deployment restored. $($failure.Exception.Message)`nBackup: $backupRoot"
}

Write-Host "`nClickOnce deployment completed successfully."
Write-Host "Previous version: $currentVersion"
Write-Host "Published version: $nextVersion"
Write-Host "Local publish: $localPublishPath"
Write-Host "Deployment backup: $backupRoot"
