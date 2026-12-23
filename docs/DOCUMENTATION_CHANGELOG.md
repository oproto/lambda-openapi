# Documentation Changelog

All notable documentation changes for this project. Use this file to sync documentation updates to external documentation sets.

## [Unreleased]

### Added

#### lambda-merge.md
- CDK construct properties `FunctionName`, `LambdaCodePath`, `StateMachineName` and `DebounceTableName`, a table of the construct's members (`MergeFunction`, `StateMachine`, `DebounceTable`, `OutputBucket`, `FailureAlarm`) and its stack outputs
- CloudFormation template outputs
- The bundled Lambda and the minimum `Amazon.CDK.Lib` version (2.279.0)

### Fixed

Found by `tools/docs-validate`, which compiles the examples against the library and the source generator.

#### README.md and getting-started.md
- Quick start used `[OpenApiOperation("GetUser", "...")]`, a constructor that does not exist (CS1729). Now `[OpenApiOperation(OperationId = "GetUser", Summary = "...")]`
- Quick start had no `[HttpApi]` route, so the generator produced no path for it. Added `[HttpApi(LambdaHttpMethod.Get, "/users/{userId}")]` and the usings it needs

#### README.md, PACKAGE_README.md and getting-started.md
- The quick start bound `userId` with `[FromRoute] string userId` on `/users/{userId}`. Lambda Annotations rejects `[FromRoute]` without `Name` on a parameter whose name matches the route segment (AWSLambda0107, found when the website compiled the example in a Lambda Annotations project). The examples now omit the attribute, and the parameter attribute list explains it
- `PACKAGE_README.md` (the NuGet page) still had the `OpenApiOperation` constructor and missing `[HttpApi]` route fixed above for README.md

#### attributes.md
- `OpenApiOutputAttribute`: the section told users to apply the attribute, including several per assembly. The source generator emits it itself and it allows one instance, so a user-applied one fails with CS0579. The section now says not to apply it and points to the `OpenApiOutputPath` MSBuild property
- "Void response" example called `HttpResults.NoContent()`, which does not exist (CS0117). Now `HttpResults.NewResult(System.Net.HttpStatusCode.NoContent)`
- Table of contents anchors `#openapiservattribute` and `#openapischemattribute` did not match their headings

### Changed

#### configuration.md
- Simplified AOT compilation section - `EmitCompilerGeneratedFiles` is no longer required
- Updated to reflect that OpenAPI extraction now works automatically with AOT builds using MetadataLoadContext
- Moved `EmitCompilerGeneratedFiles` documentation to optional debugging section

### Added

#### attributes.md
- Added `OperationId` property documentation to `OpenApiOperationAttribute`
- Added "Deprecation" subsection explaining both `[OpenApiOperation(Deprecated=true)]` and `[Obsolete]` approaches
- Added documentation for `OpenApiExampleAttribute` - request/response examples with JSON content
- Added documentation for `OpenApiResponseHeaderAttribute` - response header documentation
- Added documentation for `OpenApiServerAttribute` - server URL definitions
- Added documentation for `OpenApiTagDefinitionAttribute` - tag definitions with descriptions
- Added documentation for `OpenApiExternalDocsAttribute` - external documentation links
- Added documentation for `OpenApiOperationIdAttribute` - custom operation IDs
- Added "Deprecation Support" section explaining `[Obsolete]` attribute detection
- Reorganized Table of Contents into Assembly-Level, Method-Level, and Property/Parameter sections
- Added comprehensive usage examples for all new attributes

#### getting-started.md
- Added "Deprecation with [Obsolete]" section
- Added "Response Headers" section with `[OpenApiResponseHeader]` examples
- Added "Request and Response Examples" section with `[OpenApiExample]` examples
- Added "Operation IDs" section with `[OpenApiOperationId]` examples
- Updated assembly-level attributes list to include `[OpenApiServer]`, `[OpenApiTagDefinition]`, `[OpenApiExternalDocs]`
- Updated method-level attributes list to include `[OpenApiOperationId]`, `[OpenApiResponseHeader]`, `[OpenApiExample]`, `[OpenApiExternalDocs]`

### Changed

#### attributes.md
- Updated Table of Contents with all new attributes organized by target type

## Format

Each entry should include:
- **File**: Which documentation file was changed
- **Section**: Which section was added/modified/removed
- **Description**: Brief description of the change
