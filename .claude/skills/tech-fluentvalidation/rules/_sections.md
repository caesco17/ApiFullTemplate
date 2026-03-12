# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Validator Design (validator)

**Impact:** HIGH
**Description:** Well-structured validators — one per type, focused rules — are readable, maintainable, and catch errors early with meaningful messages.

## 2. Rule Design (rule)

**Impact:** HIGH
**Description:** Expressive rules using FluentValidation's built-in predicates are self-documenting, composable, and consistent.

## 3. Integration (integration)

**Impact:** HIGH
**Description:** Correct integration with ASP.NET Core and MediatR ensures validation runs consistently at the right boundary with the right error format.
