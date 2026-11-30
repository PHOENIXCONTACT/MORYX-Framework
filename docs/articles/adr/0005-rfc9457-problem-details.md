# ADR-005: RFC 9457 Problem Details for HTTP APIs

**Date:** 2026-12-04 \
**Status:** Accepted \
**Context:** Endpoints / Error Responses

MORYX HTTP endpoints currently build error responses locally inside each
controller action, mostly via `MoryxExceptionResponse`. These responses carry
little more than a title, lack structured fields like category, detail or
affected instance, and are duplicated across controllers — which increases
maintenance effort and prevents a consistent error contract. They also do
not follow an established industry standard. [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457)
("Problem Details for HTTP APIs") addresses exactly this: it defines a
standard JSON error format (`type`, `title`, `status`, `detail`, `instance`,
plus extensions) and is natively supported by ASP.NET Core.

## Decision

All MORYX HTTP endpoints return error responses as RFC 9457 `ProblemDetails`.
A correlatable `traceId` extension is attached automatically to every
problem response.

The `ResourceModificationController` is the reference implementation of this
convention. The shared primitives live in `Moryx.AspNetCore`:

- `AddMoryxProblemDetails()` — registers ASP.NET Core `ProblemDetails` and
  injects the current W3C trace id (or `HttpContext.TraceIdentifier` as a
  fallback) into every problem response.
- `ObjectResultExtension` — fluent shortcuts
  (`Problem().NotFound(title, detail)`, `.BadRequest(...)`, `.Conflict(...)`,
  `.UnprocessableContent(...)`) that fill in status code, RFC 9110 type URI,
  title and detail.

Controller-specific error semantics (e.g. "resource with id X not found")
are expressed as private helper methods on the controller, built on top of
those primitives, and backed by localized strings in the controller's
`Properties/Strings.resx`.

## Motivation

- **Consistency** — provide a uniform error response body across all MORYX
  endpoints so clients can rely on a single contract.
- **Standards alignment** — follow an internationally recognized standard
  (RFC 9457).

## Exceptions

- `MoryxExceptionResponse` remains in `Moryx.AspNetCore` until all controllers
  have been migrated. New code must not use it.
- Success responses (2xx) are not affected by this ADR.

## Consequences

- All existing controllers need to be migrated to the new pattern. The
  `ResourceModificationController` serves as the reference implementation.
- Error strings must be added to the controller's resx file; raw English
  strings in code are no longer acceptable for new error responses.
- `MoryxExceptionResponse` will be removed in the future once the migration
  is complete.

## References

- [RFC 9457 — Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457)
- [RFC 9110 — HTTP Semantics](https://www.rfc-editor.org/rfc/rfc9110)
- [ASP.NET Core ProblemDetails](https://learn.microsoft.com/aspnet/core/web-api/handle-errors)
- How-to guide: [Error Responses](../development/error-responses.md)
- Reference implementation: [`ResourceModificationController`](../../../src/Moryx.AbstractionLayer.Resources.Endpoints/ResourceModificationController.cs)
- Primitives: [`ProblemDetailsExtensions`](../../../src/Moryx.AspNetCore/ProblemDetailsExtensions.cs), [`ObjectResultExtension`](../../../src/Moryx.AspNetCore/ObjectResultExtension.cs)