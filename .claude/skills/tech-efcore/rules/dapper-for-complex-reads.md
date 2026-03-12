---
title: Use Dapper for Complex Read Queries
impact: MEDIUM
tags: [dapper, sql, performance, read-model, cqrs, efcore]
---

## Use Dapper for Complex Read Queries

Use Dapper (via `IDbConnection`) for complex reporting queries, aggregations, multi-table joins returning flat projections, or any query where EF Core generates inefficient SQL. EF Core and Dapper can coexist in the same project — EF Core for writes and domain reads, Dapper for read models and reports.

**Incorrect (fighting EF Core for a complex report):**

```csharp
// EF Core struggles with aggregations, window functions, and complex projections
public async Task<List<CustomerReportDto>> GetCustomerReportAsync(DateRange range, CancellationToken ct)
{
    // EF Core generates multiple queries and does aggregation in memory
    var customers = await _dbContext.Customers
        .Include(c => c.Orders.Where(o => o.CreatedAt >= range.Start && o.CreatedAt <= range.End))
            .ThenInclude(o => o.Items)
        .AsNoTracking()
        .ToListAsync(ct);

    return customers.Select(c => new CustomerReportDto(
        c.Id, c.Name,
        c.Orders.Sum(o => o.Items.Sum(i => i.Price * i.Quantity)),
        c.Orders.Count
    )).OrderByDescending(r => r.TotalRevenue).ToList();
    // Pulls entire graph into memory, aggregates in C# — catastrophic for large datasets
}
```

**Correct (Dapper for the read model):**

```csharp
public class CustomerReportRepository(IDbConnectionFactory connectionFactory)
{
    public async Task<List<CustomerReportDto>> GetCustomerReportAsync(
        DateRange range, CancellationToken ct)
    {
        await using var connection = connectionFactory.Create();

        const string sql = """
            SELECT
                c.id           AS CustomerId,
                c.name         AS CustomerName,
                COUNT(o.id)    AS OrderCount,
                SUM(oi.price * oi.quantity) AS TotalRevenue
            FROM customers c
            LEFT JOIN orders o ON o.customer_id = c.id
                AND o.created_at BETWEEN @Start AND @End
            LEFT JOIN order_items oi ON oi.order_id = o.id
            GROUP BY c.id, c.name
            ORDER BY TotalRevenue DESC
            """;

        var results = await connection.QueryAsync<CustomerReportDto>(
            sql, new { range.Start, range.End });

        return results.AsList();
    }
}

// Registration
builder.Services.AddScoped<IDbConnectionFactory, SqlServerConnectionFactory>();
```

**Why it matters:**

EF Core is designed for domain-oriented reads and writes. Complex reporting queries — multi-table aggregations, window functions, CTEs, pivots — require full SQL control. Trying to express them through EF Core's LINQ provider results in inefficient SQL, in-memory aggregation, or unsupported translation exceptions. Dapper gives direct SQL control with minimal overhead.

**Guidelines:**
- Use Dapper for: reporting queries, aggregations, bulk reads, dashboard data, search queries
- Use EF Core for: loading aggregates for modification, simple CRUD, domain reads requiring full entity graphs
- Share the same connection string — Dapper uses `IDbConnection`, EF Core uses `DbContext`
- Parameterize all Dapper queries — never string-concatenate user input into SQL
- Use `QueryAsync<T>` with a typed result class for compile-time safety on column names
