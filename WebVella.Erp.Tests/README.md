# WebVella.Erp.Tests

Unit and integration tests for the [WebVella.Erp](../WebVella.Erp/) core package.

Most of the suite runs without any external service. A smaller set of tests runs against a real
PostgreSQL database and is **optional** — see [Database tests](#database-tests).

## Requirements

- .NET 10 SDK (`net10.0`)
- PostgreSQL 16 or newer, **only** for the database backed tests
- `uuid-ossp` extension available on the server — the library installs it automatically during
  provisioning, but the role used by the tests needs the privilege to create extensions

## Running the tests

```bash
dotnet build WebVella.Erp.Tests/WebVella.Erp.Tests.csproj
dotnet test  WebVella.Erp.Tests/WebVella.Erp.Tests.csproj
```

To run a subset, filter by namespace:

```bash
dotnet test WebVella.Erp.Tests/WebVella.Erp.Tests.csproj --filter "FullyQualifiedName~WebVella.Erp.Eql"
```

For coverage, the project references `coverlet.collector`:

```bash
dotnet test WebVella.Erp.Tests/WebVella.Erp.Tests.csproj --collect:"XPlat Code Coverage"
```

## Database tests

`Database/ErpDatabaseSmokeTests.cs` and `Database/ErpRecordManagerTests.cs` exercise the real
bootstrap path: `ErpService.InitializeSystemEntities()` creates the metadata tables, the system
entities (`user`, `role`, `user_file`) and their record tables, and the tests then read and write
through `EntityManager`, `EntityRelationManager`, `RecordManager` and `EqlCommand`.

### Setting it up

1. Create a database for the tests. It must be **disposable** — see [Safety](#safety).

   ```sql
   CREATE DATABASE erp_unittests;
   ```

2. Put the connection string in `config.local.json`, next to `config.json`:

   ```json
   {
     "Settings": {
       "ConnectionString": "Host=localhost;Port=5432;Username=<user>;Password=<password>;Database=erp_unittests"
     }
   }
   ```

   Any format `NpgsqlConnectionStringBuilder` accepts works, including the
   `Server=`/`User Id=`/`Database=` spelling used in `WebVella.Erp.Site/config.json`.

3. Run the tests as usual.

### Where the connection string comes from

`config.local.json` is **git ignored** — it is the only place a credential belongs, and it never
enters the repository. The committed `config.json` carries the key with an empty value so the
shape is discoverable.

The fixture layers configuration the same way the site does, and each layer overrides the one
before it:

| Order | Source | Notes |
| --- | --- | --- |
| 1 | `config.json` | committed, no credentials |
| 2 | `config.local.json` | git ignored, holds the real connection string |
| 3 | environment variables | so `Settings__ConnectionString` also works |
| 4 | `WEBVELLA_ERP_TEST_CONNECTION` | explicit override, handy in CI |

Both config files are copied to the test output directory by the project file and read from
`AppContext.BaseDirectory`, so the tests do not depend on the working directory `dotnet test`
happens to use.

### What the fixture does

`Database/ErpTestDatabase.cs` is an xUnit collection fixture, so it runs **once** per test run:

1. Builds the layered configuration and reads `Settings:ConnectionString`, refusing a missing
   `Database` and the maintenance databases.
2. Calls `ErpSettings.Initialize()` with that configuration. This is required — several settings
   are dereferenced while records are written, and without it provisioning fails part way through
   with an opaque error. Two settings are forced on top of the files, because the tests depend on
   them: `EnableBackgroundJobs=false`, so nothing polls the test database, and
   `DevelopmentMode=true`, so a failure reports a stack trace.
3. **Resets the `public` schema** of the target database:
   `DROP SCHEMA IF EXISTS public CASCADE; CREATE SCHEMA public;`
4. Opens a system security scope and runs `ErpService.InitializeSystemEntities()`.

### Safety

- The fixture never creates or drops a **database**. It expects you to have created one.
- It refuses to run against `postgres`, `template0` and `template1`.
- It only ever resets the `public` schema of the configured database. **Anything in that schema is
  destroyed on every run.** Point the configuration at a dedicated test database, never at a
  development or production one.
- Skip and failure messages never echo the password.
- `config.local.json` is git ignored. Do not move the connection string into `config.json`, which
  is tracked.

### When the database is not available

If no connection string is configured, the server is unreachable, or provisioning fails, the
fixture prints a warning explaining why and `IsAvailable` stays `false`. Tests deriving from
`ErpDatabaseTestBase` then return without asserting, so `dotnet test` still passes and the rest
of the suite runs anywhere. xUnit 2.x has no dynamic skip, so this early return is the mechanism
used instead.

Note that this means a database test **passes vacuously** when the database is unavailable. If you
expect the database tests to run, check the console output for the `DATABASE TESTS DISABLED`
warning.

## Writing tests

### Layout

Tests live in folders mirroring the namespaces of the code they cover:

| Folder | Covers |
| --- | --- |
| `Api/Models/` | response models, entities, relations, queries, mapping strategies |
| `Database/` | `DbTypeConverter`, plus the PostgreSQL backed tests |
| `Eql/` | EQL parsing and SQL generation |
| `Exceptions/` | validation exceptions |
| `Fts/` | full text search stemmer and analyzer |
| `Hooks/` | hook attributes and the hook manager |
| `Jobs/Models/` | job and schedule plan models |
| `Utilities/` | crypto, datetime, dataset, JSON, text, dynamic types |

A test that covers a type in the project root (such as `ErpSettings`) stays in the project root.

### Conventions

- Tab indentation, LF line endings, no BOM.
- File scoped namespaces, `Method_Scenario_Expected` test names.
- `[Fact]` for single cases, `[Theory]` with `[InlineData]` for tables of cases.
- `#region <--- Name --->` to group related tests, matching the source files.
- Assert against **observed** behaviour, not assumed behaviour. Run the test and read the actual
  output before writing the assertion.

### Shared state

The library keeps state in process global statics, so tests that touch them need care. Three
mechanisms are used:

- `Eql/EqlTestCollection.cs` pins the EQL tests, which seed the internal metadata cache by
  reflection and clear it on dispose.
- `Api/Models/Mapping/MappingTestCollection.cs` pins the mapping tests. `StrategyRegistry.Register`
  uses `TryAdd`, so the first registration wins; each registry test therefore uses its own type
  pair to stay independent of ordering.
- `Database/ErpDatabaseTestCollection.cs` pins the database tests to a single provisioned
  fixture.
- `Hooks/HookTestCollection.cs` pins the hook tests. `HookManager` keeps its registrations in a
  process wide static, so `HookTestBase` calls `HookManager.ClearHooks()` before and after each
  test. Injecting an already constructed hook instance still needs reflection, because the library
  only offers discovery by scanning assemblies.

`AssemblyInfo.cs` disables test parallelization for the whole assembly. `ErpSettings`,
`SecurityContext`, `DbContext`, the metadata cache and the strategy registry are all process wide,
and collections that mutate them must not overlap with collections that read them.

### Database test base class

`Database/ErpDatabaseTestBase.cs` establishes the three pieces of ambient state a database test
needs before its body runs: a `DbContext` (`DbContext.Current` is an `AsyncLocal`), a system
security scope, and warm entity metadata. Derive from it and take the fixture as a constructor
parameter:

```csharp
public class MyTests : ErpDatabaseTestBase
{
    public MyTests(ErpTestDatabase database) : base(database)
    {
    }

    [Fact]
    public void Something_Real()
    {
        if (!RequireDatabase()) return;

        // ...
    }
}
```

Write through entities and clean up in a `finally`, so tests stay independent of each other and of
the rows the installer leaves behind.