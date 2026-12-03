# MixERP.Net.DbFactory — migration notes (.NET Framework 4.5.1 → net10.0)

## Packages
- Npgsql 2.2.3 (+ Mono.Security) → Npgsql 11.0.0. Serilog 1.5.7 (+ Serilog.FullNetFx) → Serilog 4.4.1.
- packages.config and app.config (Serilog binding redirect only) removed.

## Npgsql API changes applied
- `NpgsqlConnectionStringBuilder.UserName` → `Username`.
- `SyncNotification` removed (no longer exists). `RAISE NOTICE` messages are still delivered through
  `NpgsqlConnection.Notice` while the command runs, so `DbOperation.ListenNonQuery` keeps working.
  The background thread and the 15-second hold are unchanged.
- `SSL = true` removed (superseded); `SslMode = SslMode.Prefer` keeps "SSL when available".
- `CommandTimeout = 20` is set explicitly to keep the Npgsql 2 default (Npgsql 11 defaults to 30).
- `NpgsqlException.Code` → `SqlState` (null-safe; null for non-server errors).
- Fallback error text for unmapped `P*` errors uses `PostgresException.MessageText` (no SqlState
  prefix, unlike Npgsql 11's `Message`), falling back to `Message`.
- `GetDataAdapter` no longer disposes the connection before returning (Npgsql 11 cannot reopen a
  disposed connection); `GetDataReader` uses `CommandBehavior.CloseConnection`.

## Breaking change for consumers
- `DbNotificationArgs.Notice` changed type from `NpgsqlError` to `Npgsql.PostgresNotice`.
  `FrontEnd/MixERP.Net.FrontEnd/Modules/Finance.Data/EODOperation.cs` (~line 121) must change
  `e.Notice.Message` → `e.Notice.MessageText` when the FrontEnd is migrated. `Severity` and
  `Detail` still exist on `PostgresNotice`.

## Solution-level follow-up
- Npgsql 6+ enforces DateTime kind for timestamp/timestamptz. Decide solution-wide (host startup
  `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true)` or audit DateTime kinds).
