---
title: Name Migrations Descriptively and Never Edit Applied Ones
impact: HIGH
tags: [efcore, migrations, schema, safety, production]
---

## Name Migrations Descriptively and Never Edit Applied Ones

Use descriptive migration names that explain the schema change. Never edit or delete a migration that has been applied to any environment (dev, staging, or production). To fix an error in an applied migration, create a new corrective migration.

**Incorrect (auto-generated names, editing applied migrations):**

```bash
# Bad name — meaningless
dotnet ef migrations add Migration1
dotnet ef migrations add FixBug

# Editing a migration after it's been applied to staging
# → breaks the migration history checksum
# → production deployment fails with "migration has been changed"
```

**Correct (descriptive names, forward-only corrections):**

```bash
# Descriptive name explains what changed
dotnet ef migrations add AddOrderStatusIndex
dotnet ef migrations add RenameCustomerEmailColumn
dotnet ef migrations add AddAuditTimestampsToOrders

# To fix a mistake in an already-applied migration → new migration
dotnet ef migrations add FixOrderStatusIndexIncludeColumns
```

```csharp
// Good: data migration inside a schema migration
public partial class SeedDefaultOrderStatuses : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "status",
            table: "orders",
            nullable: false,
            defaultValue: "pending");

        // Data migration using SQL — not application code
        migrationBuilder.Sql("""
            UPDATE orders SET status = 'completed'
            WHERE completed_at IS NOT NULL
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "status", table: "orders");
    }
}
```

**Why it matters:**

EF Core stores a hash of each migration's content in the `__EFMigrationsHistory` table. If you edit an applied migration, the hash no longer matches, and `dotnet ef database update` fails with a "migration has been changed" error. This blocks production deployments and requires manual database intervention to resolve.

**Guidelines:**
- Name migrations in past tense describing what changed: `AddedOrderStatusIndex`, `RenamedEmailToEmailAddress`
- Always implement `Down()` for migrations that can be rolled back safely
- For destructive operations (drop column, drop table), add a comment in `Down()` noting data loss risk
- Run `dotnet ef migrations script` to preview SQL before applying to production
- Never run `dotnet ef database update` directly in production — use migration scripts in CI/CD pipelines
- Add `EF_MIGRATE_ON_STARTUP=false` in production and apply migrations as a separate pipeline step
