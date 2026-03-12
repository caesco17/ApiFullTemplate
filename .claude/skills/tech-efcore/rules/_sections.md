# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Configuration (config)

**Impact:** HIGH
**Description:** Proper entity configuration via Fluent API in IEntityTypeConfiguration separates infrastructure concerns from the domain model.

## 2. Querying (query)

**Impact:** HIGH
**Description:** Incorrect query patterns cause N+1 problems, missed indexes, and performance issues that are invisible until production load.

## 3. Migrations (migrations)

**Impact:** HIGH
**Description:** Safe migration practices — descriptive names, no edits to applied migrations — prevent data loss and production deployment failures.

## 4. Dapper (dapper)

**Impact:** MEDIUM
**Description:** Knowing when to bypass EF Core with Dapper is critical for complex reads, reporting queries, and bulk operations.
