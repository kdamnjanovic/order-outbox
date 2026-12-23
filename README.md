# Order Outbox

**The order is saved. The email server times out. What should the customer see?**

I built this small ASP.NET Core REST API to try two answers to that question. Both start with the same cart: two notebooks and a pencil, **975 RSD**. The only difference is when the confirmation email is sent.

| Mode | What happens at checkout | If the mail service is down |
| --- | --- | --- |
| Direct | Save the order, then wait for email. | The API returns 503 even though the order exists. |
| Outbox | Save the order and a pending message in one transaction. Return 201. | A background worker retries the message, not the order. |

## Try it locally

Use the .NET 10 SDK, PowerShell and SQL Server LocalDB on Windows. From the repository root:

```powershell
.\scripts\setup.ps1
dotnet run --project RestWebApi -- --Mail:Scenario=FailOnce
```

In another terminal, run `.\scripts\smoke.ps1`. It creates two test customers, places one order and checks that the second customer cannot read it. Watch the API console for **Retry scheduled**, then **DELIVERED** about ten seconds later. The console is a fake inbox; no real email is sent.

For a quick comparison, restart the API with each command separately and rerun the script:

```powershell
dotnet run --project RestWebApi -- --Mail:Mode=Direct --Mail:Scenario=Slow
dotnet run --project RestWebApi -- --Mail:Mode=Outbox --Mail:Scenario=Slow
```

Both simulate the same five-second delay. Which request makes you wait?

## Read the code

- [OrdersController](RestWebApi/Controllers/OrdersController.cs) takes the customer ID from a JWT, not the cart.
- [CreateOrderCommand](Application/Orders/Commands/CreateOrderCommand.cs) validates the items, looks up prices and commits the order.
- [OutboxWorker](RestWebApi/Workers/OutboxWorker.cs) reads pending messages and records delivery attempts.

**One limit worth testing:** set `--Mail:Scenario=CrashAfterSend`. The fake sender accepts the message but loses the acknowledgement. The worker can send the same message twice. A durable outbox is not an exactly-once guarantee.

[API & setup notes](docs/API.md) · [ER diagram](docs/PMOV.png) · [Project report](docs/Project.docx)

Student project for Advanced .NET Technologies. First implementation; experiment results are still pending.
