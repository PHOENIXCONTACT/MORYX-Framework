# Error Responses in MORYX HTTP Endpoints

All MORYX endpoints return errors as [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457)
`ProblemDetails`. This page documents the convention and how to apply it when
writing a new controller or updating an existing one. The decision is tracked in
[ADR-005](/docs/articles/adr/0005-rfc9457-problem-details.md); the reference implementation
is [`ResourceModificationController`](/src/Moryx.AbstractionLayer.Resources.Endpoints/ResourceModificationController.cs).

## Response contract

Every 4xx or 5xx response is a `ProblemDetails` JSON object:

```json
{
  "type": "https://www.rfc-editor.org/rfc/rfc9110.html#name-404-not-found",
  "title": "Resource not found",
  "status": 404,
  "detail": "No resource with id 42 exists.",
  "instance": "/api/moryx/resources/42",
  "traceId": "0af7651916cd43dd8448eb211c80319c"
}
```

- `type` — RFC 9110 reference URI for the HTTP status.
- `title` / `detail` — human readable, localized via resx.
- `instance` — request path, set by `AddMoryxProblemDetails`.
- `traceId` — W3C trace id (or `HttpContext.TraceIdentifier` fallback). Use
  it to correlate a client-visible error with server logs.

## Startup registration

Register once in `Startup.ConfigureServices`:

```csharp StartProject.Asp/Startup.cs
services.AddMoryxProblemDetails();
```
We also recommend using ASP.NET Core's built-in exception handling
middleware (UseExceptionHandler) to automatically convert unhandled 
exceptions into RFC 9457 compliant ProblemDetails responses.
This replaces the former `MoryxExceptionFilter`.

## Writing a controller

### 1. Use the fluent shortcuts from `Moryx.AspNetCore`

`ObjectResultExtension` provides one method per standard error status:

```csharp
return Problem().NotFound(title, detail);
return Problem().BadRequest(title, detail);
return Problem().Conflict(title, detail);
return Problem().UnprocessableContent(title, detail);
```

### 2. Define controller-specific errors as private helpers

Keep the semantics of each error next to the controller that produces it.
Put the helpers in a `partial` file named `<Controller>.Problems.cs`:

```csharp src/Moryx.AbstractionLayer.Resources.Endpoints/ResourceModificationController.Problems.cs
public partial class ResourceModificationController
{
    private ObjectResult ResourceNotFound(long id)
        => Problem().NotFound(
            Strings.ResourceModificationController_ResourceNotFound_Title,
            string.Format(CultureInfo.CurrentCulture,
                Strings.ResourceModificationController_ResourceNotFound_ById_Message, id));
}
```

### 3. Localize titles and details

Add `*_Title` and `*_Message` entries to the controller's
`Properties/Strings.resx`. Format with `CultureInfo.CurrentCulture` so
request localization is applied.

### 4. Document the responses in OpenAPI

Annotate every action with the error responses it can produce so the Open API specification
reflects the actual contract:

```csharp
[ProducesResponseType(typeof(ResourceModel), StatusCodes.Status200OK)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status500InternalServerError)]
```

### 5. Log unexpected failures with context

Expected validation errors return `BadRequest`/`UnprocessableContent` without
logging. Unhandled exceptions should be logged with `ILogger` including the
relevant identifiers before being surfaced as a problem response:

```csharp
catch (Exception ex)
{
    _logger.LogError(ex,
        "Unhandled exception while invoking method {Method} on resource {ResourceId}",
        method, id);
    return MethodFailed(method);
}
```

## Related code

- Primitives: [`ProblemDetailsExtensions`](/src/Moryx.AspNetCore/ProblemDetailsExtensions.cs), [`ObjectResultExtension`](/src/Moryx.AspNetCore/ObjectResultExtension.cs)
- Reference controller: [`ResourceModificationController`](/src/Moryx.AbstractionLayer.Resources.Endpoints/ResourceModificationController.cs), [`ResourceModificationController.Problems.cs`](/src/Moryx.AbstractionLayer.Resources.Endpoints/ResourceModificationController.Problems.cs)