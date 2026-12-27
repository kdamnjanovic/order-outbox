# Local API guide

The setup script restores the local EF tool, stores a random signing key in .NET user secrets if absent, and applies the migrations included in `Infrastructure/Migrations`. For a different SQL Server set ConnectionStrings:Shop in RestWebApi user secrets first. Do not put credentials in appsettings.json. This HTTP profile is for localhost only.

Base: http://localhost:5180 · OpenAPI: /openapi/v1.json (Development).

| Method & path | Caller | Body or result |
| --- | --- | --- |
| POST /api/auth/v1/register | Public | email and password (8–128 characters; uppercase, lowercase, number and symbol). Creates a Customer. |
| POST /api/auth/v1/login | Public | Same fields; returns token. Use Authorization: Bearer followed by the token. |
| GET /api/products/v1?name=Pen | Public | Active products; name is optional. Append /{id} instead of the query to read one. |
| POST /api/products/v1 | Admin | name, description (optional), price |
| PUT or DELETE /api/products/v1/{id} | Admin | Replace details or deactivate without breaking old orders. |
| POST /api/orders/v1 or /porudzbine | Signed in | Example below. Never submit prices, user IDs or totals. |
| GET /api/orders/v1 or /api/orders/v1/{id} | Signed in | Own orders only; Admin sees all. |
| GET /api/outbox/v1?orderId=1 | Admin | Last 100 messages; optional order filter. |

```json
{"items":[{"productId":1,"quantity":2},{"productId":2,"quantity":1}]}
```

Optional local admin: set Admin:Password in development user secrets for RestWebApi before starting the API. On first startup it creates admin@example.test if absent. Changing this secret does not reset the account. Do not reuse a real password.

Mail:Mode is Direct or Outbox (default). Mail:Scenario is Success (default), Slow, AlwaysFail, FailOnce or CrashAfterSend. First-attempt simulation resets on restart. Direct failures return 503 after saving: read your orders, do not blindly resubmit. The smoke script expects success, not a Direct failure. Outbox uses one worker, polls every two seconds when idle and retries indefinitely at ten-second intervals. Stop the API after an AlwaysFail test. There is no concurrent worker lease, request idempotency key or real SMTP server.

## Check the failure count

In Outbox mode the worker logs `Outbox currently failed` on startup and every five seconds, even while sending mail. It counts all unsent rows with at least one attempt and a recorded error, including rows waiting for a retry. Repeated failures of one message count once. Successful delivery clears its error. The 100-row limit applies only to the admin API. If a count fails, the worker logs the error and tries again on the next tick.

To check the log automatically, start with a configured test database with no pending messages. Run this from the repository root in PowerShell.

```powershell
dotnet run --project RestWebApi -- --Mail:Mode=Outbox --Mail:Scenario=FailOnce | Tee-Object -FilePath .\fail-once.log
```

In another terminal run `.\scripts\smoke.ps1 -FailOnceLog .\fail-once.log`. Keep the API running throughout the check. Within 30 seconds the script expects a failed attempt, a count of 1, delivery of the same message for the new order and a count of 0.
