# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Middleware (middleware)

**Impact:** HIGH
**Description:** Middleware order determines security and behavior. Wrong order causes auth bypass or unhandled exceptions leaking stack traces.

## 2. Error Handling (error)

**Impact:** HIGH
**Description:** ProblemDetails (RFC 7807) provides a standard, machine-readable error format that clients can reliably parse across all endpoints.

## 3. API Design (api)

**Impact:** HIGH
**Description:** Consistent endpoint design — explicit binding, typed results, correct status codes — makes APIs predictable and reduces client-side bugs.

## 4. Validation (validation)

**Impact:** HIGH
**Description:** Centralizing model validation via filters or ApiController keeps handlers focused and ensures consistent validation error format.
