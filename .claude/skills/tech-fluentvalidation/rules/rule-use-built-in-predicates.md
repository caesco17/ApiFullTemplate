---
title: Use Built-In Predicates Over Custom Logic
impact: HIGH
tags: [rules, predicates, fluent, readability, fluentvalidation]
---

## Use Built-In Predicates Over Custom Logic

Prefer FluentValidation's built-in predicates (`.NotEmpty()`, `.MaximumLength()`, `.EmailAddress()`, `.GreaterThan()`, `.InclusiveBetween()`, `.Must()`) over manual if/else validation logic. Chain rules on a single `RuleFor` for each property.

**Incorrect (manual if/else validation):**

```csharp
public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x).Custom((cmd, ctx) =>
        {
            if (string.IsNullOrEmpty(cmd.Email))
                ctx.AddFailure("Email", "Email is required");
            else if (!cmd.Email.Contains("@"))
                ctx.AddFailure("Email", "Invalid email format");
            else if (cmd.Email.Length > 256)
                ctx.AddFailure("Email", "Email too long");

            if (string.IsNullOrEmpty(cmd.Password))
                ctx.AddFailure("Password", "Password is required");
            else if (cmd.Password.Length < 8)
                ctx.AddFailure("Password", "Password too short");
        });
    }
}
```

**Correct (fluent chain with built-in predicates):**

```csharp
public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Email must be a valid email address")
            .MaximumLength(256).WithMessage("Email must not exceed 256 characters");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters")
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches(@"[0-9]").WithMessage("Password must contain at least one digit");

        RuleFor(x => x.Age)
            .GreaterThanOrEqualTo(18).WithMessage("Must be 18 or older");

        RuleFor(x => x.OrderQuantity)
            .InclusiveBetween(1, 100).WithMessage("Quantity must be between 1 and 100");

        RuleFor(x => x.DeliveryDate)
            .GreaterThan(DateTime.Today).WithMessage("Delivery date must be in the future");
    }
}
```

**Why it matters:**

Manual if/else validation is verbose, inconsistent across validators, and often misses edge cases (e.g., whitespace-only strings pass `!string.IsNullOrEmpty`). Built-in predicates handle edge cases correctly, produce standardized error messages, and clearly express intent. `.NotEmpty()` handles null, empty string, and whitespace.

**Guidelines:**
- Use `.NotEmpty()` for strings (handles null and whitespace), `.NotNull()` for reference types where empty string is valid
- Use `.Must(predicate)` for simple custom rules that don't need a database call
- Use `.MustAsync(asyncPredicate)` for database existence checks — use sparingly (each adds a DB round trip)
- Avoid duplicating the property name in the error message — FluentValidation includes it automatically
- Use `.WithName("Display Name")` to override the property name in error messages for better UX
