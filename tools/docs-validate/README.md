# docs-validate

Checks the documentation of this repository against the library and source generator as they are today. The documentation is plain markdown with no build step, so wrong examples are otherwise only found by readers.

The tool is a standalone .NET console app (`tools/docs-validate`) with an xunit project (`tools/docs-validate.Tests`). Neither is part of `Oproto.Lambda.OpenApi.sln`, so library builds and tests do not pay for it. It is a port of the tool in oproto-fluent-dynamodb.

## What it checks

Scan set for every check: `docs/**/*.md`, `README.md`, `PACKAGE_README.md` (the NuGet package page) and `.kiro/steering/*.md`. `.kiro/specs` is not scanned. `--paths` replaces the default set.

| Command | Checks | Ratchet file |
|---|---|---|
| `snippets` | Every `csharp` fence is compiled with Roslyn, the repository's real `OpenApiSpecGenerator` and the Lambda Annotations source generator, against the library projects. A fence with `[LambdaFunction]` and `[RestApi]` or `[HttpApi]` must also make the generator emit a specification with paths. `json` fences are syntax-checked. Other languages are counted and ignored. | `allowlist/snippets.json` |
| `banned` | Removed or incorrect API patterns inside fences (`banned-patterns.json`). | `allowlist/banned.json` |
| `links` | Internal file links and `#anchors` with [lychee](https://lychee.cli.rs) in offline mode. | `allowlist/links.json` |
| `all` | The three checks above, one after the other, with a combined summary and exit code. | |
| `harness --check` | Builds every fixture and lists its sample types. | |

Snippets compile against `Oproto.Lambda.OpenApi`, `Oproto.Lambda.OpenApi.Merge`, `Oproto.Lambda.OpenApi.Merge.Cdk`, Lambda Annotations, `Amazon.Lambda.Core`, `Amazon.Lambda.APIGatewayEvents` and `Microsoft.Extensions.DependencyInjection`.

### snippets

`docs/DOCUMENTATION_CHANGELOG.md` is not compiled (same exemption as in `banned`): its entries quote wrong code on purpose.

A block fails on any error from the compiler or the generator, with one exception: `CS0161` (not all code paths return a value) is ignored, because pages elide method bodies with `{ // Implementation }`. Warnings are ignored.

Generator checks, reported with cause `generator`:

- `AWSLambda*`: an error from the Lambda Annotations source generator (1.6.1, the version the library's tests use), the one a Lambda project would report. Example: `AWSLambda0107` for `[FromRoute]` without `Name` on a parameter whose name matches the route segment. Each snippet gets what a Lambda project has but a page does not show: `[assembly: LambdaSerializer]` and, when it uses `[FromServices]`, a `[LambdaStartup]` class (both left out when the snippet declares its own). The generator only runs for a source file inside a project folder, so each snippet is also written to `<temp>/docs-validate-lambda/<hash>/` next to an empty `DocSnippet.csproj`, where the generator also writes its `serverless.template`.
- `OPENAPI001`: the generator dropped a function class because generation threw (the issue #40 symptom).
- `DOCS001`: an endpoint example produced no OpenAPI output.
- `DOCS002`: the generated specification has no paths.
- `DOCS003`: the generated output is not valid JSON.

Fragments are wrapped automatically. The block is parsed as a file (usings, types, namespaces, top-level statements). Statements, including `await`, move into an async method of a wrapper class. If that does not parse, the block is retried as class members. If that fails too, the block is a `syntax` failure. `#line` directives map every diagnostic back to `file.md:line`.

The wrapper class derives from a prelude (`Fixtures/<name>/Prelude.cs`). The default prelude has `_service` and `_productService` (`IProductService`). A snippet's own locals and members shadow them. Types a snippet declares itself (a class it shows inside a type block) do not derive from the prelude.

`--strict-usings` puts only the SDK's implicit usings in scope. Without it, the public namespaces of the library and of Lambda Annotations are imported too, because the goal is to find wrong APIs, not missing `using` lines.

Each failure gets a cause (`syntax`, `wrong-api`, `missing-type`, `missing-name`, `generator`, `other`) and a `missingContext` marker. The marker means every error is a name that another block of the same page declares. Types are not shared between blocks of one page.

Results of the last run, with all diagnostics: `tools/docs-validate/out/snippets-results.json`.

### banned

`banned-patterns.json` lists rules as `{id, regex, description, evidence, replacement}`. `evidence` names the changelog entry, spec or steering section that recorded the correction. Regexes are .NET regexes matched with `Multiline` against a whole fence. To add a rule, add the entry and a positive and a negative case to `BannedPatternTests`.

Exempt: fences flagged `skip`, any match that touches a line containing the cross mark (U+274C), and `docs/DOCUMENTATION_CHANGELOG.md`. Prose outside fences is never scanned.

`.kiro/steering/oproto-lambda-openapi.md` is the reference document. A hit in it is always a new failure and cannot be allowlisted.

### links

`links` runs lychee with `tools/docs-validate/lychee.toml`, `--offline` and `--include-fragments`. Links inside code fences are not checked. If lychee is not on `PATH`, the command prints `SKIPPED, install lychee` and exits 0. With `--require-lychee` (or `--ci`) it exits 2 instead. Lychee is found through `--lychee <file>`, then `DOCS_VALIDATE_LYCHEE`, then `PATH`. The CI workflow pins lychee 0.24.2.

`links --external` also checks URLs. It is informational: not ratcheted, and CI runs it with `continue-on-error`.

## Running locally

```bash
dotnet build-server shutdown        # once, and after every source generator change
dotnet run --project tools/docs-validate -c Release -- all
dotnet run --project tools/docs-validate -c Release -- snippets --paths docs/attributes.md
dotnet run --project tools/docs-validate -c Release -- links --require-lychee
dotnet test tools/docs-validate.Tests
```

The build server caches the source generator. After you change `Oproto.Lambda.OpenApi.SourceGenerator`, run `dotnet build-server shutdown`, or the tool compiles snippets against the old generator.

## Ratchet

Known failures are listed in `allowlist/<check>.json`. A run fails only on failures that are not listed. A fixed snippet becomes a stale entry: the run still passes and prints it, and `--fail-on-stale` turns it into a failure. `--update-allowlist` rewrites the list from the run; CI never uses it. Editing a failing snippet without fixing it changes its hash, so it shows up as a new failure and a stale entry.

When you fix a page, run the check with `--update-allowlist` and commit the shorter list.

## Options

| Option | Applies to | Meaning |
|---|---|---|
| `--paths <p> [<p> ...]` | all checks | Scan these files or directories instead of the default set. |
| `--root <dir>` | all | Repository root. Default: found by `Oproto.Lambda.OpenApi.sln`. |
| `--results <file>` | all | Results JSON. Default: `tools/docs-validate/out/<check>-results.json`. |
| `--allowlist <file>` | all | Allowlist. Default: `tools/docs-validate/allowlist/<check>.json`. |
| `--update-allowlist` | all | Rewrite the allowlist from this run. |
| `--fail-on-stale` | all | Also fail when allowlist entries no longer fail. |
| `--show-new <n>` | all | How many new failures to print (default 40). |
| `--list` | snippets | Only list the fenced blocks by language. |
| `--fixture-dir <dir>` | snippets, harness | Fixture directory. Default: `Fixtures` next to the tool. |
| `--strict-usings` | snippets | Only the SDK's implicit usings are in scope. |
| `--parallelism <n>` | snippets | Compile threads. Default: processor count. |
| `--rules <file>` | banned | Pattern file. Default: `tools/docs-validate/banned-patterns.json`. |
| `--external` | links | Also check external URLs, informational. |
| `--require-lychee` | links | A missing lychee is an error. |
| `--lychee <file>`, `--config <file>` | links | lychee binary and config. |
| `--ci` | all | Implies `--require-lychee`. |

## Fence flags

````markdown
```csharp skip
// Not compiled: pseudo-code, a deliberately wrong example, or a fragment that cannot stand alone
```

```csharp fixture=minimal
// Compiled against Fixtures/minimal instead of Fixtures/default
```
````

The alternative is an HTML comment on the nearest preceding non-blank line: `<!-- docs-test: skip -->` or `<!-- docs-test: fixture=minimal -->`. Any other flag is a tool error (exit 2). Use `skip` for a block that cannot be valid C# on purpose, never to hide a wrong API call.

## Fixtures

- `default`: sample request and response models (`Product`, `CreateProductRequest`, `UpdateProductRequest`, `ProductResponse`, `ErrorResponse`, `Order`, `OrderItem`) and `IProductService` with the method names the pages call. The prelude has `_service` and `_productService`.
- `minimal`: no prelude members, for snippets that must stand alone.

A fixture replaces the default fixture. To add one, create `Fixtures/<name>/` with a `Prelude.cs` that defines `PreludeBase`, then run `harness --check`.

Only add types that documentation uses as the reader's own code. Never add a member or attribute so that a nonexistent library API compiles: that hides the documentation error the tool exists to find.
