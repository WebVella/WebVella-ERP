# WebVella.Erp.Web.Tests

Unit tests for the [WebVella.Erp.Web](../WebVella.Erp.Web/) package.

The whole suite runs with **no external service** — no database, no web host, no configuration
files. It covers the parts of the web package that are plain logic: value validation, model to
view-model conversion, query string reading, URL and markup generation, and the two date code
datasources.

## Requirements

- .NET 10 SDK (`net10.0`)

That is all. The project references `WebVella.Erp.Web`, which carries a
`Microsoft.AspNetCore.App` framework reference, so `HttpContext`, `TempDataDictionary` and the rest
of the ASP.NET Core surface are available without adding a package.

## Running the tests

```bash
dotnet build WebVella.Erp.Web.Tests/WebVella.Erp.Web.Tests.csproj
dotnet test  WebVella.Erp.Web.Tests/WebVella.Erp.Web.Tests.csproj
```

To run a subset, filter by namespace or class:

```bash
dotnet test WebVella.Erp.Web.Tests/WebVella.Erp.Web.Tests.csproj --filter "FullyQualifiedName~PageUtilsTests"
```

For coverage, the project references `coverlet.collector`:

```bash
dotnet test WebVella.Erp.Web.Tests/WebVella.Erp.Web.Tests.csproj --collect:"XPlat Code Coverage"
```

## Layout

Tests live in folders mirroring the namespaces of the code they cover:

| Folder | Covers |
| --- | --- |
| `Datasource/` | `CurrentDate` and `CurrentDateTime` code datasources |
| `Utils/` | `DataUtils`, `ModelExtensions`, `ReflectionExtensions`, `PageUtils`, `TempDataExtensions` |

## What is deliberately not covered

`WebVella.Erp.Web` is mostly Razor components, tag helpers, middleware, controllers and services.
Those need a running host, a resolved `DbContext` or a rendered `ViewContext`, and testing them
means standing up infrastructure rather than testing logic. They are out of scope here:

| Area | Why it is skipped |
| --- | --- |
| `Components/`, `TagHelpers/`, `Pages/` | need a rendered `ViewContext` and the component library |
| `Middleware/` | need a request pipeline and an `ErpService` |
| `Controllers/` | need MVC routing and an authenticated principal |
| `Services/`, `Repositories/` | need a provisioned database |
| `PageUtils.GetNodePageDictionary`, `CalculatePageUrl`, `PropertyNamesList`, `GetPageSystemModelNodes` | read page metadata from the database |
| `WvTaghelperExtension.WvJsonRaw` | needs a real `IHtmlHelper` |

## Conventions

- Tab indentation, LF line endings, no BOM.
- File scoped namespaces, `Method_Scenario_Expected` test names.
- `[Fact]` for single cases, `[Theory]` with `[InlineData]` for tables of cases.
- `#region <--- Name --->` to group related tests, matching the source files.
- Assert against **observed** behaviour, not assumed behaviour. Where the observed behaviour is a
  defect, the test pins it and says so in a comment, so a fix has a test to update.

### Known defects pinned by these tests

These are bugs in the library, not in the tests. Each is asserted as it behaves today:

| Test | Defect |
| --- | --- |
| `ReflectionExtensionsTests.GetPropValue_IndexerProperty_ThrowsTargetParameterCountException` | `GetPropValue` finds indexer properties but calls `GetValue` with no index arguments. |
| `PageUtilsTests.GenerateScriptTag_*` and `GenerateLinkTag_*` | `Defer`, `Async`, `Charset`, `CrossOrigin`, `Integrity`, `HrefLang`, `Sizes` and `Media` are declared on the models but the tag generators never emit them. |
| `PageUtilsTests.GenerateScriptTag_InlineContentIsNotEscaped` and `GenerateMetaTag_ContentIsNotEscaped` | Inline content is written into the markup verbatim, so a closing tag inside it ends the element early. |

### No shared state

Nothing in this project touches a process wide static, so tests run in parallel and need no
collection fixture or ordering.