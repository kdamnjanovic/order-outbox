param([switch]$DirectFail)
$ErrorActionPreference = "Stop"
Push-Location (Join-Path $PSScriptRoot "..")
$previous = @{}
$settings = @{
    ConnectionStrings__Shop = "Server=(localdb)\MSSQLLocalDB;Database=OrderOutbox_HttpDemo;Trusted_Connection=True;TrustServerCertificate=True"
    Jwt__Key = [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
    Admin__Password = "DemoAdmin42!"
    DOTNET_ENVIRONMENT = "Development"
}
try {
    foreach ($name in $settings.Keys) {
        $previous[$name] = [Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name, $settings[$name])
    }
    dotnet tool restore
    if ($LASTEXITCODE) { throw "Tool restore failed." }
    if ($DirectFail -and (Test-Path RestWebApi/bin/Debug/net10.0/RestWebApi.dll)) {
        dotnet ef database update --no-build --project Infrastructure --startup-project RestWebApi
    } else {
        dotnet ef database update --project Infrastructure --startup-project RestWebApi
    }
    if ($LASTEXITCODE) { throw "Demo database setup failed." }
    if ($DirectFail) {
        dotnet run --no-build --project RestWebApi -- --urls=http://localhost:5181 --Mail:Mode=Direct --Mail:Scenario=AlwaysFail
    } else {
        dotnet run --no-build --project RestWebApi -- --Mail:Mode=Outbox --Mail:Scenario=Success
    }
} finally {
    foreach ($name in $previous.Keys) {
        [Environment]::SetEnvironmentVariable($name, $previous[$name])
    }
    Pop-Location
}
