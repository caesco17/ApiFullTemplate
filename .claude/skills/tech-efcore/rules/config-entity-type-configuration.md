---
title: Use IEntityTypeConfiguration, Not Data Annotations
impact: HIGH
tags: [efcore, entity-configuration, fluent-api, domain, persistence-ignorance]
---

## Use IEntityTypeConfiguration, Not Data Annotations

Configure entity mappings in separate `IEntityTypeConfiguration<T>` classes. Register them via `modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly)`. Never decorate domain entities with EF Core data annotations (`[Column]`, `[Table]`, `[Required]`, `[MaxLength]`).

**Incorrect (data annotations on domain entity):**

```csharp
// Domain entity coupled to EF Core and data annotations
[Table("orders")]
public class Order
{
    [Key]
    public Guid Id { get; private set; }

    [Required]
    [MaxLength(200)]
    public string Description { get; private set; } = string.Empty;

    [ForeignKey("CustomerId")]
    public Customer Customer { get; private set; } = null!;
}
```

**Correct (IEntityTypeConfiguration in Infrastructure layer):**

```csharp
// Domain entity — persistence ignorant
public class Order
{
    public Guid Id { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    private readonly List<OrderItem> _items = [];
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
}

// Infrastructure/Persistence — EF Core configuration isolated here
public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.Description)
            .HasMaxLength(200)
            .IsRequired();

        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey("OrderId")
            .OnDelete(DeleteBehavior.Cascade);

        // Access private backing field for encapsulated collection
        builder.Navigation(o => o.Items).HasField("_items");
    }
}

// DbContext
protected override void OnModelCreating(ModelBuilder modelBuilder)
    => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
```

**Why it matters:**

Data annotations on domain entities create a hard dependency between the domain model and Entity Framework. The domain layer should be persistence-ignorant — it should not need to reference `Microsoft.EntityFrameworkCore`. Separate configuration classes keep the domain pure and allow changing the persistence strategy without touching domain code.

**Guidelines:**
- One `IEntityTypeConfiguration<T>` class per entity, co-located in the persistence/infrastructure project
- Use `HasField("_fieldName")` to map private backing fields for encapsulated collections
- Configure owned entity types for value objects: `builder.OwnsOne(o => o.Address)`
- Configure value conversions for strongly-typed IDs: `builder.Property(o => o.Id).HasConversion<Guid>()`
- Never use `[DatabaseGenerated]` on domain entities — configure value generation in the configuration class
