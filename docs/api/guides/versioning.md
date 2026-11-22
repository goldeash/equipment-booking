# Versioning

## Strategy

| Element | Rule |
|---|---|
| Major version | In the URL path: `/api/v1`. A new major version (`/api/v2`) is introduced only for breaking changes |
| Document version | Semantic version in `info.version` of the specification, currently `1.1.0` |
| Changelog | Every released change is listed in [changelog.md](../changelog.md) with the document version and the date |

## How the document version changes

| Change | Version step | Example |
|---|---|---|
| Breaking change of the contract | New major version of the API and the document: `/api/v2`, `2.0.0` | A property is renamed |
| Compatible addition | Minor: `1.1.0` | A new endpoint, a new optional query parameter, a new error code |
| Correction of the documentation only | Patch: `1.0.1` | A clearer description, a better example |

The version is set in the document transformer of the API (`ApiDocumentTransformer`), so the specification generated at build time always carries the version of the code.

## Compatible changes (no new major version)

- New endpoints, new optional query parameters, new optional request properties.
- New response properties: clients must ignore properties they do not know.
- New error codes and new values of enumerations such as statuses, notification types and routing reasons: clients must handle unknown values, for example by showing `detail`.

## Breaking changes (new major version)

- Removing or renaming an endpoint, a property or a query parameter.
- Changing the type or the meaning of a property, or making an optional request property required.
- Changing the meaning of an existing error code or the HTTP status of an existing error.
- Changing authentication in a way that existing clients cannot follow.

## Deprecation and support

- A deprecated endpoint or property is marked `deprecated: true` in the specification and announced in the changelog.
- It keeps working for at least one further minor version, and is removed only in the next major version.
- When a new major version is released, the previous one stays available for at least six months, and both are documented side by side.
