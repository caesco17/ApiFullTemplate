# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Dependency Injection (di)

**Impact:** HIGH
**Description:** Correct DI usage keeps services loosely coupled, testable, and correctly scoped. Wrong lifetimes cause captive dependency bugs and memory leaks.

## 2. Configuration (config)

**Impact:** HIGH
**Description:** Strongly-typed configuration prevents runtime errors from missing or mistyped keys and makes configuration explicit and discoverable.

## 3. Logging (logging)

**Impact:** HIGH
**Description:** Structured logging with named placeholders enables log querying and correlation. String interpolation destroys log structure.

## 4. Hosting (hosting)

**Impact:** MEDIUM
**Description:** Clean startup configuration and proper Generic Host usage enable testability, health checks, and graceful shutdown.
