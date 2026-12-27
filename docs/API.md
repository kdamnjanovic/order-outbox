# Order Outbox API

## Standard local setup

The setup script restores the local EF tool, stores a random signing key in .NET user secrets if absent, and applies the migrations included in `Infrastructure/Migrations`. For a different SQL Server set ConnectionStrings:Shop in RestWebApi user secrets first. Do not put credentials in appsettings.json. This HTTP profile is for localhost only.

Base: http://localhost:5180 · OpenAPI: /openapi/v1.json (Development).

## Visual Studio demo

From the repository root, run [http-demo.ps1](../scripts/http-demo.ps1) in PowerShell. It applies migrations to the separate `OrderOutbox_HttpDemo` LocalDB database and starts Outbox with successful delivery on port 5180. Stop any other API on that port first. The demo uses test credentials and a new signing key on each start.

```powershell
.\scripts\http-demo.ps1
```

Open [OrderOutbox.http](../RestWebApi/OrderOutbox.http) and use **Send Request** above each request. Each named response supplies values to later requests.

| Requests | What to check |
| --- | --- |
| 01–04 | Register once, sign in, search for Pencil and create an order. After a restart, start at 02. |
| 05–06 | List your orders and read the order returned by 04. |
| 07–08 | List active products and read a product by ID. |
| 09–11 | Sign in as the demo admin, inspect the confirmation from 04 and list recent messages. |
| 12–14 | Create a test product, then update and deactivate the ID returned by 12. |
| 15 | The alternative order route creates another order. Skip it if you only want one. |
| 17 | Read the development OpenAPI document. |

### Reproduce a Direct failure

Keep the first demo running. In a second terminal run the following command.

```powershell
.\scripts\http-demo.ps1 -DirectFail
```

The second API uses port 5181 and the same demo database. Send **16a** to sign in with this server's key, then **16b** once. Expect HTTP 503 because the simulated email failed after the order was saved. Use **05** on the first server to verify the order. Direct creates no Outbox row. Stop each process with Ctrl+C.

## Endpoints

Protected requests use `Authorization: Bearer <token>`. Tokens expire after 30 minutes. Missing or invalid credentials return 401. Insufficient permissions return 403.

| Method & path | Caller | Body or result |
| --- | --- | --- |
| POST /api/auth/v1/register | Public | email and password (8–128 characters; uppercase, lowercase, number and symbol). 201 with the new Customer ID. |
| POST /api/auth/v1/login | Public | 200 with token for valid email and password. Use Authorization: Bearer followed by the token. |
| GET /api/products/v1?name=Pen | Public | 200 with active products. The name filter is optional. |
| GET /api/products/v1/{id} | Public | 200 with one product or 404 if missing or inactive. |
| POST /api/products/v1 | Admin | 201 with id and Location. Send name, optional description and price. |
| PUT or DELETE /api/products/v1/{id} | Admin | 204 after updating or deactivating a product. Earlier orders retain their prices. |
| POST /api/orders/v1 or /porudzbine | Signed in | 201 with the order and Location. Send only the items shown below. |
| GET /api/orders/v1 or /api/orders/v1/{id} | Signed in | 200 with a list or one order. Admin sees all. A missing order or another customer’s order returns 404. |
| GET /api/outbox/v1?orderId=1 | Admin | 200 with up to 100 latest messages. Optional order filter. |

## Create an order

Send 1–100 distinct active products with integer quantities from 1 to 1,000. Duplicate products, invalid quantities and unknown or inactive products return 400. The API reads the account from the JWT and prices from the database.

```json
{"items":[{"productId":1,"quantity":2},{"productId":2,"quantity":1}]}
```

With the original seed prices this cart totals 975 RSD. In Outbox mode, 201 confirms the order and its pending message were saved together. An admin can use the returned ID as the `orderId` filter and check `attempts`, `sentAtUtc`, `retryAtUtc` and `lastError`.

## Configuration

Optional local admin: set Admin:Password in development user secrets for RestWebApi before starting the API. On first startup it creates admin@example.test if absent. Changing this secret does not reset the account. Do not reuse a real password.

Mail:Mode is Direct or Outbox (default). Mail:Scenario is Success (default), Slow, AlwaysFail, FailOnce or CrashAfterSend. First-attempt simulation resets on restart. Direct failures return 503 after saving: read your orders, do not blindly resubmit. The smoke script expects success, not a Direct failure. Outbox uses one worker, polls every two seconds when idle and retries indefinitely at ten-second intervals. Stop the API after an AlwaysFail test. There is no concurrent worker lease, request idempotency key or real SMTP server.

With FailOnce the first attempt fails for each message. CrashAfterSend simulates a lost acknowledgement after delivery, so the same message may appear twice. Slow delays sending by five seconds.

## Check the failure count

In Outbox mode the worker logs `Outbox currently failed` on startup and every five seconds, even while sending mail. It counts all unsent rows with at least one attempt and a recorded error, including rows waiting for a retry. Repeated failures of one message count once. Successful delivery clears its error. The 100-row limit applies only to the admin API. If a count fails, the worker logs the error and tries again on the next tick.

To check the log automatically, start with a configured test database with no pending messages. Run this from the repository root in PowerShell.

```powershell
dotnet run --project RestWebApi -- --Mail:Mode=Outbox --Mail:Scenario=FailOnce | Tee-Object -FilePath .\fail-once.log
```

In another terminal run `.\scripts\smoke.ps1 -FailOnceLog .\fail-once.log`. Keep the API running throughout the check. Within 30 seconds the script expects a failed attempt, a count of 1, delivery of the same message for the new order and a count of 0.
