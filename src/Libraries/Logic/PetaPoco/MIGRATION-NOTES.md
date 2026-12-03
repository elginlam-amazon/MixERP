# PetaPoco — migration notes (.NET Framework 4.5.1 → net10.0)

## Host contract (MixERP.Net.FrontEnd `Program.cs`)

Call once at startup, next to `I18nConfiguration.Configure(...)` and before any data access:

```csharp
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true); // keep Npgsql 2.x DateTime semantics
PetaPoco.PetaPocoConfiguration.Configure(app.Configuration, app.Environment.ContentRootPath);
```

`Configure` also registers the ADO.NET provider `DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance)`
(machine.config registration does not exist on modern .NET). Registration is idempotent and is also triggered by
`Factory`'s static constructor and by `Database` construction, so `new Database(cs, "Npgsql")` works on its own.

## Configuration keys

| Legacy (Web.config) | Modern (IConfiguration) |
|---|---|
| `<appSettings><add key="DbServerConfigFileLocation" value="/Resource/Configs/DbServer.config"/>` | `DbServerConfigFileLocation` (top-level) or `AppSettings:DbServerConfigFileLocation` |
| `<connectionStrings><add name="X" connectionString="..." providerName="..."/>` (only used by `Database(string connectionStringName)`) | `ConnectionStrings:X` = connection string, optional `ConnectionStrings:X_ProviderName`; or `ConnectionStrings:X:ConnectionString` + `ConnectionStrings:X:ProviderName`. Default provider stays `System.Data.SqlClient`; `""` picks the first entry. |

The external `DbServer.config` file is unchanged (`<configuration><appSettings><add key=... value=.../>`) and is still
the source of `Server`, `Port`, `Database`, `UserId`, `Password` and `MetaDatabase`. Its path is resolved against the
content root (`~`, leading `/` and `\` stripped; separators normalized for Linux) instead of `HostingEnvironment.MapPath`.

## Behavioural notes

- `Factory.MetaDatabase` is now a lazily evaluated static property (getter/setter) instead of an eagerly initialized
  static field, so type initialization no longer depends on configuration being available.
- Npgsql 2.2.3 → 11.0.0:
  - `NpgsqlException.Code` → `SqlState` (null-safe). Codes starting with `P` (PL/pgSQL `RAISE`) are still translated via
    `DbErrors.Get(code)` and wrapped in `MixERPException`; everything else is rethrown.
  - When no localized resource exists, the user-facing message is `PostgresException.MessageText` (Npgsql 11's
    `Message` is prefixed with the SQLSTATE).
  - Connection string builder: `UserName` → `Username`; `SyncNotification` and `SSL` removed (no equivalents);
    `SslMode = Prefer` still requests SSL when the server supports it.
  - `timestamp`/`timestamptz` DateTime.Kind semantics changed in Npgsql 6+; set the legacy timestamp switch above.
- The vendored PetaPoco engine (Reflection.Emit, dynamic, etc.) is unchanged apart from the configuration and
  provider-factory lines.

## Parity inventory

- Routes/endpoints: N/A — library.
- Background jobs: none. Startup duty: `PetaPocoConfiguration.Configure(...)` (above).
- Auth rules: none. Localization: `DbErrors.Get` (MixERP.Net.i18n) for `P*` SQLSTATE codes.
