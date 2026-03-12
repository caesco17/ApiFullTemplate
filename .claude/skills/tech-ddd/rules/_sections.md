# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Aggregates (aggregate)

**Impact:** CRITICAL
**Description:** Aggregates are the consistency boundary. Violating the aggregate boundary leads to invariant violations and data corruption.

## 2. Value Objects (value-object)

**Impact:** HIGH
**Description:** Value objects make domain concepts explicit and eliminate primitive obsession. They communicate intent and enforce validity at construction.

## 3. Domain Events (domain-event)

**Impact:** HIGH
**Description:** Domain events decouple side effects from business logic and enable eventual consistency across bounded contexts.

## 4. Repositories (repository)

**Impact:** HIGH
**Description:** Repository interfaces defined in the domain layer keep business logic infrastructure-agnostic and independently testable.
