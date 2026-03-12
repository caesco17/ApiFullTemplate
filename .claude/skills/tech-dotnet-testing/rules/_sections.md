# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Integration Tests (integration)

**Impact:** HIGH
**Description:** Integration tests using real infrastructure (TestContainers, WebApplicationFactory) verify end-to-end behavior that unit tests cannot catch.

## 2. Mocking (mock)

**Impact:** HIGH
**Description:** Mocking at architectural boundaries (not internals) keeps tests meaningful, maintainable, and resistant to refactoring.

## 3. Unit Tests (unit)

**Impact:** HIGH
**Description:** Fast, isolated unit tests with clear naming provide rapid development feedback and document system behavior.

## 4. Assertions (assert)

**Impact:** MEDIUM
**Description:** Readable FluentAssertions produce self-diagnosing failure messages that reduce time-to-diagnosis for failing tests.
