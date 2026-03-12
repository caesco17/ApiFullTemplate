---
title: One Validator Per Command or Request Type
impact: HIGH
tags: [validator, design, single-responsibility, fluentvalidation]
---

## One Validator Per Command or Request Type

Create one `AbstractValidator<TRequest>` per command or request type. Never reuse a validator for multiple types, and never write a generic validator that switches on type internally.

**Incorrect (shared validator with branching):**

```csharp
// One validator for two different commands — hidden coupling
public class OrderCommandValidator : AbstractValidator<object>
{
    public OrderCommandValidator()
    {
        When(x => x is CreateOrderCommand, () =>
        {
            RuleFor(x => ((CreateOrderCommand)x).CustomerId).NotEmpty();
            RuleFor(x => ((CreateOrderCommand)x).Items).NotEmpty();
        });

        When(x => x is UpdateOrderCommand, () =>
        {
            RuleFor(x => ((UpdateOrderCommand)x).OrderId).NotEmpty();
            // Forgot to validate Description — silent gap
        });
    }
}
```

**Correct (dedicated validator per type):**

```csharp
public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Customer ID is required");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Order must contain at least one item")
            .ForEach(item => item.SetValidator(new OrderItemDtoValidator()));

        RuleFor(x => x.ShippingAddressId)
            .NotEmpty().WithMessage("Shipping address is required");
    }
}

public class UpdateOrderCommandValidator : AbstractValidator<UpdateOrderCommand>
{
    public UpdateOrderCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty().WithMessage("Order ID is required");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required")
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters");
    }
}

// Child validator for nested types
public class OrderItemDtoValidator : AbstractValidator<OrderItemDto>
{
    public OrderItemDtoValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Quantity must be positive");
        RuleFor(x => x.UnitPrice).GreaterThan(0).WithMessage("Unit price must be positive");
    }
}
```

**Why it matters:**

Shared validators create hidden coupling — changing validation rules for `CreateOrderCommand` accidentally affects `UpdateOrderCommand` validation. Separate validators are independently testable, clearly scoped, and discovered automatically by `AddValidatorsFromAssembly`.

**Guidelines:**
- Name validators as `{RequestType}Validator` for automatic discovery
- For nested objects, create child validators and use `.SetValidator(new ChildValidator())`
- Register all validators with `builder.Services.AddValidatorsFromAssembly(...)`
- For shared validation rules across multiple commands (e.g., address validation), extract an `AbstractValidator<AddressDto>` and reuse as a child validator
