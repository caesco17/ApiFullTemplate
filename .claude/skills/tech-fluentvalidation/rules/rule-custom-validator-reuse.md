---
title: Extract Reusable Rules Into Extension Methods
impact: MEDIUM
tags: [custom-validators, reuse, extension-methods, fluentvalidation]
---

## Extract Reusable Rules Into Extension Methods

For validation logic used across multiple validators (e.g., "valid postal code", "active customer ID"), create reusable extension methods on `IRuleBuilder<T, TProperty>` or child validators (`AbstractValidator<TProperty>`).

**Incorrect (duplicated validation logic):**

```csharp
public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator(AppDbContext db)
    {
        // Duplicated existence check — copy-pasted to 5 other validators
        RuleFor(x => x.CustomerId)
            .MustAsync(async (id, ct) => await db.Customers.AnyAsync(c => c.Id == id && c.IsActive, ct))
            .WithMessage("Customer does not exist or is inactive");
    }
}

public class UpdateCustomerAddressCommandValidator : AbstractValidator<UpdateCustomerAddressCommand>
{
    public UpdateCustomerAddressCommandValidator(AppDbContext db)
    {
        // Same check — duplicated again
        RuleFor(x => x.CustomerId)
            .MustAsync(async (id, ct) => await db.Customers.AnyAsync(c => c.Id == id && c.IsActive, ct))
            .WithMessage("Customer does not exist or is inactive");
    }
}
```

**Correct (reusable extension method):**

```csharp
// Shared validation extensions — defined once, used everywhere
public static class CustomerValidationExtensions
{
    public static IRuleBuilderOptions<T, Guid> MustBeActiveCustomer<T>(
        this IRuleBuilder<T, Guid> rule,
        AppDbContext db) =>
        rule
            .MustAsync(async (id, ct) =>
                await db.Customers.AnyAsync(c => c.Id == id && c.IsActive, ct))
            .WithMessage("Customer does not exist or is inactive");
}

public static class AddressValidationExtensions
{
    public static IRuleBuilderOptions<T, string> MustBeValidPostalCode<T>(
        this IRuleBuilder<T, string> rule) =>
        rule
            .Matches(@"^\d{5}(-\d{4})?$")
            .WithMessage("Must be a valid US postal code (e.g., 12345 or 12345-6789)");
}

// Usage — clean and DRY
public class CreateOrderCommandValidator(AppDbContext db)
    : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).MustBeActiveCustomer(db);
        RuleFor(x => x.ShippingPostalCode).MustBeValidPostalCode();
    }
}

public class UpdateCustomerAddressCommandValidator(AppDbContext db)
    : AbstractValidator<UpdateCustomerAddressCommand>
{
    public UpdateCustomerAddressCommandValidator()
    {
        RuleFor(x => x.CustomerId).MustBeActiveCustomer(db); // reused
    }
}
```

**Why it matters:**

Duplicated validation logic leads to inconsistent error messages, missed updates when the rule changes, and invisible gaps (one validator updated, others forgotten). Extension methods centralize the rule in one place and make it trivially reusable.

**Guidelines:**
- Group extension methods by domain concept: `CustomerValidationExtensions`, `AddressValidationExtensions`
- Return `IRuleBuilderOptions<T, TProperty>` to allow callers to chain additional rules after the extension
- Keep async validators (`MustAsync`) in extension methods so callers can't accidentally omit the `WithMessage`
- For complex object validation, use child validators (`SetValidator`) instead of extension methods
- Test extension methods independently with a simple validator wrapper in unit tests
