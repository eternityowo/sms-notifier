# SMS Notifier

ASP.NET Core service for sending payment SMS (`Reminder`, `DunningNotice`, `Termination`) to loan customers via the [MessageBird SMS API](https://developers.messagebird.com/api/sms-messaging/).

## Running locally

Requires .NET 10 SDK and SQL Server. By default it connects to `(localdb)\MSSQLLocalDB`; override `ConnectionStrings:Default` if you use another SQL Server instance (e.g. Docker). Migrations and demo seed data run automatically on startup (`Database:MigrateOnStartup`).

```bash
dotnet run --project src/SmsNotifier.Api
```

The API listens on `http://localhost:5009` (OpenAPI spec at `/openapi/v1.json` in Development).
By default `Sms:Provider` is set to `Fake`, which logs messages to the console instead of calling MessageBird.

```bash
curl -X POST http://localhost:5009/api/notifications/sms \
  -H "Content-Type: application/json" \
  -d '{"creditNumber":"CR-100001","template":"Reminder"}'
```

Ready-to-run requests are in [src/SmsNotifier.Api/SmsNotifier.Api.http](src/SmsNotifier.Api/SmsNotifier.Api.http).

### Using MessageBird

A MessageBird test access key works without a paid plan and returns normal API responses without sending real SMS:

```bash
dotnet user-secrets --project src/SmsNotifier.Api set "Sms:MessageBird:AccessKey" "<key>"
dotnet run --project src/SmsNotifier.Api -- --Sms:Provider=MessageBird
```

To test delivery status webhooks, also configure `Sms:MessageBird:SigningKey` and point either the dashboard status URL or `Sms:MessageBird:ReportUrl` to `https://<public-host>/api/webhooks/messagebird/status`.

## Endpoints

| Method | Path | Notes |
|---|---|---|
| `POST` | `/api/notifications/sms` | Body: `{ "creditNumber": "...", "template": "Reminder" \| "DunningNotice" \| "Termination" }` |
| `GET` | `/api/customers` | Seeded demo customers |
| `GET` | `/api/customers/{creditNumber}/messages` | Send history for a customer, newest first |
| `GET` | `/api/templates` | Current message templates |
| `PUT` | `/api/templates/{type}` | Update template body (rejects unknown placeholders) |
| `GET` | `/api/webhooks/messagebird/status` | Signed MessageBird delivery report callback |

`POST /api/notifications/sms` status codes:
- `201`: accepted by the provider, attempt saved with provider id/status
- `202`: timeout, dropped connection after sending, or `5xx` from the provider (the SMS may have gone out, saved as `Unknown` until a delivery report arrives)
- `502`: provider rejected the message (`4xx`) or could not be reached, attempt saved as `Failed`
- `404`: unknown credit number
- `409`: same template already sent to this customer within `Notifications:DuplicateWindow` (24h default)
- `400` / `422`: validation error / invalid stored template

Supported template placeholders (case-insensitive): `{CreditNumber}`, `{Name}`, `{Amount}`, `{DueDate}`.

## Notes

- Kept everything in one project split by folders (`Domain`, `Data`, `Notifications`, `Sms`, `Api`). Separate class libraries felt like extra noise for a service this size.
- Each send attempt is saved to `SmsMessages` as `Pending` before calling MessageBird and updated once we get a response. That way a crash mid-request leaves a record in the DB, and older attempts aren't overwritten.
- MessageBird's `POST /messages` isn't idempotent, so we only retry when the request clearly didn't reach them (DNS/connect/TLS/proxy errors or `429`, 2 retries with backoff). Timeouts, dropped connections after sending, and `5xx` aren't retried: they're stored as `Unknown` (`202`) and block resending just like `Sent`. `Failed` and `Undelivered` can be resent right away; sent ones are blocked for `Notifications:DuplicateWindow`.
- Delivery webhooks verify `MessageBird-Signature-JWT` (HS256 + `url_hash`). Duplicate or older callbacks are ignored using the timestamp and final status, and a callback can also settle an `Unknown` or `Failed` row if the SMS actually went through. Unknown references still return `200` so MessageBird stops retrying them. Skipped for now: `jti` replay checks, optimistic concurrency for simultaneous callbacks, and forwarded headers setup (which you'd need behind a reverse proxy for `url_hash` to match).
- Phone numbers are normalized to E.164 in `PhoneNumber` and enforced with SQL `CHECK` constraints. Amounts use a normal space before `€` (`1.234,56 €`) instead of the `de-DE` non-breaking space so the SMS stays in GSM-7 instead of switching to UCS-2.
- Responses include `X-Trace-Id` (also in ProblemDetails), and each `SmsMessages` row stores the W3C `traceparent` so a future background job can link its spans to the original request.

## Next steps

- Reconciliation job for messages stuck in `Pending`, `Unknown`, or `Sent` with no delivery report
- Outbox/queue with rate limiting for bulk sending
- Email or letter channels behind the same notification interface
- Auth, health checks, and a Docker Compose file for SQL Server
