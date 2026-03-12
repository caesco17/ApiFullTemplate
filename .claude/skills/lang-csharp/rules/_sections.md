# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Null Safety (null)

**Impact:** CRITICAL
**Description:** Nullable reference types eliminate entire classes of NullReferenceException bugs. Enable them everywhere and handle null explicitly at boundaries.

## 2. Async Patterns (async)

**Impact:** CRITICAL
**Description:** Correct async/await usage prevents deadlocks, thread starvation, and resource leaks. Every async operation should respect cancellation.

## 3. Language Features (lang)

**Impact:** HIGH
**Description:** Modern C# features (records, pattern matching, primary constructors) produce more expressive, readable, and maintainable code.

## 4. Collections (collections)

**Impact:** MEDIUM
**Description:** Correct collection usage avoids multiple enumeration, unnecessary allocations, and subtle performance bugs.
