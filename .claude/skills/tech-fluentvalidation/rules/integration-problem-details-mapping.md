---
title: Map ValidationException to 422 ProblemDetails in Exception Handler
impact: HIGH
tags: [aspnetcore, problem-details, error-handling, validation, fluentvalidation]
---

## Map ValidationException to 422 ProblemDetails in Exception Handler

In the global exception handler middleware, map FluentValidation's `ValidationException` to a 422 Unprocessable Entity `ValidationProblemDetails` response with field-level error details. Never let `ValidationException` surface as a 500 Internal Server Error.

**Incorrect (ValidationException becomes 500):**

```csharp
// No exception handling configured for ValidationException
// ASP.NET Core returns 500 with "An error occurred while processing your request"
// Client has no idea which fields failed or why
var app = builder.Build();
app.UseExceptionHandler("/error"); // generic handler — loses validation details
app.MapControllers();
```

**Correct (ValidationException → 422 with field errors):**

```csharp
// Program.cs — map ValidationException to 422 ProblemDetails
app.UseExceptionHandler(exceptionApp => exceptionApp.Run(async context =>
{
    var exceptionFeature = context.Features.Get<IExceptionHandlerFeature>();
    var exception = exceptionFeature?.Error;

    var (statusCode, problemDetails) = exception switch
    {
        ValidationException ve => (
            StatusCodes.Status422UnprocessableEntity,
            (ProblemDetails)new ValidationProblemDetails(
                ve.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray()))
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Validation Failed",
                Type = "https://errors.yourapp.com/validation-failed"
            }),
        NotFoundException nfe => (
            StatusCodes.Status404NotFound,
            new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = nfe.Message
            }),
        _ => (
            StatusCodes.Status500InternalServerError,
            new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error"
            })
    };

    context.Response.StatusCode = statusCode;
    context.Response.ContentType = "application/problem+json";
    await context.Response.WriteAsJsonAsync(problemDetails);
}));
```

**Client receives (422 Unprocessable Entity):**

```json
{
  "type": "https://errors.yourapp.com/validation-failed",
  "title": "Validation Failed",
  "status": 422,
  "errors": {
    "CustomerId": ["Customer ID is required"],
    "Items": ["Order must contain at least one item"],
    "Items[0].Quantity": ["Quantity must be positive"]
  }
}
```

**Why it matters:**

Without this mapping, FluentValidation errors surface as 500 Internal Server Error responses, giving clients no actionable information. `ValidationProblemDetails` with field-level errors allows clients (web forms, mobile apps) to highlight specific fields with the exact error message from the server.

**Guidelines:**
- Use HTTP 422 (Unprocessable Entity) for semantic validation failures — the request was well-formed but invalid
- Use HTTP 400 (Bad Request) for structural failures (malformed JSON, missing required fields caught by model binding)
- Group errors by property name — `ve.Errors.GroupBy(e => e.PropertyName)` produces the standard format
- Strip `$.` prefix from property names if they appear (EF Core-style paths)
- Add `traceId` to the problem details extensions for support correlation: `extensions = { ["traceId"] = Activity.Current?.Id }`
