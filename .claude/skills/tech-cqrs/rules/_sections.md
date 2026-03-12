# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Command/Query Design (cqrs)

**Impact:** HIGH
**Description:** Clear separation between commands and queries prevents accidental state mutation in read paths and enables independent optimization.

## 2. Handler Design (handler)

**Impact:** HIGH
**Description:** Thin handlers that delegate to domain keep business logic in the right place and make it independently testable.

## 3. Pipeline Behaviors (pipeline)

**Impact:** HIGH
**Description:** Cross-cutting concerns in pipeline behaviors (validation, transactions, logging) keep handlers focused and eliminate duplication.
