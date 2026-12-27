param(
    [string]$Base = "http://localhost:5180",
    [string]$FailOnceLog
)
$ErrorActionPreference = "Stop"
function Expect-Status($code, $method, $url, $headers, $body) {
    try {
        Invoke-RestMethod -Uri $url -Method $method -Headers $headers -ContentType "application/json" -Body $body | Out-Null
    } catch {
        if ([int]$_.Exception.Response.StatusCode -eq $code) { return }
        throw
    }
    throw "Expected HTTP $code from $method $url."
}
$auth = "$Base/api/auth/v1"
$orders = "$Base/api/orders/v1"
function New-Customer {
    $credentials = @{email = "demo-$([guid]::NewGuid())@example.test"; password = "Aa1!$([guid]::NewGuid())"} | ConvertTo-Json
    Invoke-RestMethod "$auth/register" -Method Post -ContentType "application/json" -Body $credentials | Out-Null
    $login = Invoke-RestMethod "$auth/login" -Method Post -ContentType "application/json" -Body $credentials
    if (!$login.token) { throw "Missing token." }
    return @{ Authorization = "Bearer $($login.token)" }
}
$body = '{"items":[{"productId":1,"quantity":2},{"productId":2,"quantity":1}]}'
$duplicate = '{"items":[{"productId":1,"quantity":1},{"productId":1,"quantity":2}]}'
Expect-Status 401 Post $orders @{} $body
$customer = New-Customer
Expect-Status 403 Get "$Base/api/outbox/v1" $customer $null
Expect-Status 400 Post $orders $customer $duplicate
Expect-Status 403 Post "$Base/api/products/v1" $customer '{"name":"Test","price":1}'
if ($FailOnceLog) {
    $logStart = ([string](Get-Content -LiteralPath $FailOnceLog -Raw)).Length
}
$clock = [Diagnostics.Stopwatch]::StartNew()
$order = Invoke-RestMethod "$Base/porudzbine" -Method Post -Headers $customer -ContentType "application/json" -Body $body
$clock.Stop()
if ($order.total -ne 975 -or $order.items.Count -ne 2) { throw "Check the seed prices and quantities." }
$read = Invoke-RestMethod "$orders/$($order.id)" -Headers $customer
if ($read.id -ne $order.id) { throw "Order read failed." }
$other = New-Customer
Expect-Status 404 Get "$orders/$($order.id)" $other $null
$visible = Invoke-RestMethod $orders -Headers $other
if ($visible.Count -ne 0) { throw "A new customer can see existing orders." }
Write-Host "OK: order #$($order.id), $($order.total) RSD, POST $($clock.ElapsedMilliseconds) ms."

# Optional check for a single FailOnce order in an otherwise idle Outbox.
if ($FailOnceLog) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $pattern = 'Retry scheduled for ([0-9a-f-]+):.*?Outbox currently failed: 1\b.*?' +
        'DELIVERED \1: Order #' + $order.id + ' confirmed.*?Outbox currently failed: 0\b'
    do {
        $log = [string](Get-Content -LiteralPath $FailOnceLog -Raw)
        if ($log.Length -ge $logStart -and $log.Substring($logStart) -match "(?s)$pattern") {
            Write-Host "OK: failure counted, same message delivered on retry, count back to zero."
            return
        }
        Start-Sleep -Milliseconds 500
    } while ($timer.Elapsed.TotalSeconds -lt 30)
    throw "Expected a FailOnce retry for order #$($order.id) and failure counts of 1 then 0."
}
