# Design: External schemas

Status: draft, for discussion. Nothing here is implemented.

## Problem

A service that exposes a type from a shared model assembly (for example `Contact`) emits the full schema into its own `openapi.json`. Every service that uses the type repeats the definition, and the merge has to reconcile the copies:

- Identical copies collapse into one schema.
- Copies that differ (a different version of the shared assembly) are renamed with a source prefix, for example `orders_Contact` and `billing_Contact`. The prefix then appears in the generated client types.
- Nothing says that a schema is meant to be shared, or who owns it. If the owner changes, the other services keep emitting their own copy until they are rebuilt, and the merge does not notice.

The same problem exists wherever independently built projects share a model, and a common solution is a stub: a type that names a definition owned by another project. The merge then checks that exactly one owner exists, and fails when none does or when the definitions disagree.

## Goals

1. A service can reference a schema by name without defining it.
2. The merge resolves the reference against exactly one owner and fails when it cannot.
3. The owner of a shared model is generated from the shared assembly, so the shape is defined once.
4. No change for projects that do not use the feature.
5. No assumption about how APIs are grouped or deployed. The feature works on any set of input documents given to one merge, however the user organizes services, prefixes or outputs.

## Non-goals

- Referencing schemas by URL (`$ref: https://...`). The merge produces one document, so a name is enough.
- Version negotiation between the owner and the services. See open questions.
- Duplicate `operationId`s. They are a separate problem, solved per operation.

## Design

### 1. Mark a type as external

```csharp
// In the shared model assembly, on the type itself
[OpenApiExternal]                         // schema name: Contact
public class Contact { ... }

[OpenApiExternal("PaginatedResponseOfContact")]   // explicit name
public class ContactPage : PaginatedResponse<Contact> { ... }
```

`OpenApiExternalAttribute` targets class, struct and enum. The name defaults to the same name the generator uses for the schema (`GetSchemaName`, which includes type arguments since PR #65), so the owner and the users agree without configuration.

A shared assembly sometimes cannot be edited. For that case there is an assembly-level form in the service project:

```csharp
[assembly: OpenApiExternalType(typeof(Contact))]
```

### 2. Generator output for a user of an external type

When the generator meets an external type it emits the reference and no definition:

```json
"customer": { "$ref": "#/components/schemas/Contact" }
```

It records the names in a document-level extension so the merge can tell a deliberate reference from a bug:

```json
"x-external-schemas": [ "Contact" ]
```

The members of an external type are not visited, so types that only the external type uses do not leak into the service's components.

Consequence: the per-service `openapi.json` is no longer a complete document. Tools that read a single service document (local viewers, validators) report an unresolved reference. The merged document is complete. If this matters, a build option `OpenApiInlineExternals=true` can emit the full definition anyway and keep the extension, so the merge can still treat it as a reference. That option also gives a path to roll the feature out per service.

### 3. The owner

One source owns each external schema. Two ways to produce it:

- **Owner fragment (recommended).** The shared assembly (or a small project that references it) is built with the source generator and `[assembly: OpenApiSchemaSet]`. It emits a document with `components.schemas` for every `[OpenApiExternal]` type it can see, and no paths. It is one more input of the merge, like any service document: a file in the input folder or an object in the merge function's source location. `autoDiscover` already picks it up.
- **A service owns it.** A service that exposes the type without the external mark defines it normally. The merge accepts that as the owner.

### 4. Merge behavior

Reading: `OpenApiStringReader` reports an unresolved `$ref` as an error, so the merge first reads `x-external-schemas` from the JSON and adds an empty placeholder schema for each name before parsing. The placeholders are dropped in step 2.

1. Collect the external names declared by every source.
2. For each name, find the schemas that define it in other sources (not placeholders).
   - none: error `external-schema-unresolved`, naming the schema and the services that reference it. The output is not written.
   - one: the definition becomes the schema. It is exempt from conflict renaming, so the name is the same in every consumer.
   - several: if identical, collapse. If they differ, error `external-schema-ambiguous`, listing the sources. The `schemaConflict` strategy does not apply to external names, because renaming would defeat the purpose.
3. Check every `$ref` in the merged document resolves. A dangling reference is an error even for non-external names. This check helps today: it would have caught a missing schema without the new attributes.
4. Remove `x-external-schemas` from the output.

The merge report lists each external schema, its owner and its consumers.

### 5. Effect on the SDKs

Client generators see one `Contact` schema. One C# `Contact` class replaces `orders_Contact` and `billing_Contact`, and a common model can be passed between operations of different services.

## Phasing

1. **Merge: dangling `$ref` check.** No attributes needed. Useful on its own and the smallest step.
2. **Merge: external names and the owner rules** (reading `x-external-schemas`, placeholders, exemption from renaming), with hand-written documents in tests.
3. **Generator: `[OpenApiExternal]`, the extension and the stub `$ref`.**
4. **Generator: owner fragment (`OpenApiSchemaSet`).**
5. **Docs:** the attribute reference and the merge guide, with compiled snippets.

Each phase is a separate PR against `develop`.

## Alternatives

- **Do nothing.** Shared models already collapse when identical. Drift shows up only as prefixed names and merge warnings. This is the cheapest option and the current behavior.
- **A merge-config list of shared schema names** (`"externalSchemas": ["Contact"]`) with no generator change. It avoids the incomplete per-service document, but the list lives away from the code that defines the type and each service still emits a full copy.
- **A separate `common.json` consumed via `$ref: common.json#/...`.** This needs a bundler with external-reference support and gives up the single-document input model of the merge.

## Open questions

1. **Version drift.** A service built against an older shared assembly references `Contact` by name only, so a changed shape reaches the SDK without any service rebuild. Is that the wanted behavior? An optional `x-external-schemas` entry with a hash or version could warn when the owner moves.
2. **Where the owner fragment is built.** Where several merges run over different sets of documents, each merge needs the owner among its inputs. Is passing the same owner document to each merge enough, or does the merge config need a way to name owners explicitly?
3. **Generic types.** Does `Optional<decimal>` count as one external or does the generic definition need an external mark per construction?
4. **The inline option.** Is `OpenApiInlineExternals` worth the extra code path, or is a complete per-service document not needed?
5. **Existing services.** The services already generate full copies. With an owner present, should the merge prefer the owner and ignore differing copies with a warning, to allow gradual migration?
