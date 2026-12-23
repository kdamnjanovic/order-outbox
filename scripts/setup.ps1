$ErrorActionPreference = "Stop"
Push-Location (Join-Path $PSScriptRoot "..")
$previous = $env:ASPNETCORE_ENVIRONMENT
$oldDotnet = $env:DOTNET_ENVIRONMENT
function Run-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed. See output above." }
}
try {
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    $env:DOTNET_ENVIRONMENT = "Development"
    Run-Dotnet tool restore
    Run-Dotnet restore OrderOutbox.slnx
    # Preserve existing local secrets without printing their values.
    $secrets = Run-Dotnet user-secrets list --project RestWebApi
    if (-not ($secrets -match '^Jwt:Key\s*=')) {
        $bytes = New-Object byte[] 48
        $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
        try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
        Run-Dotnet user-secrets set Jwt:Key ([Convert]::ToBase64String($bytes)) --project RestWebApi
    }
    if (!(Test-Path "Infrastructure/Migrations/ShopContextModelSnapshot.cs")) {
        Run-Dotnet ef migrations add InitialShop --project Infrastructure --startup-project RestWebApi
    }
    Run-Dotnet ef database update --project Infrastructure --startup-project RestWebApi
} finally {
    $env:ASPNETCORE_ENVIRONMENT = $previous
    $env:DOTNET_ENVIRONMENT = $oldDotnet
    Pop-Location
}
