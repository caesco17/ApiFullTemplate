# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Authentication (auth)

**Impact:** CRITICAL
**Description:** Broken authentication is OWASP Top 10. Misconfigured JWT or skipped validation allows token forgery and unauthorized access.

## 2. Authorization (authz)

**Impact:** CRITICAL
**Description:** Missing or incorrectly applied authorization policies expose resources to unauthorized users. Secure by default, opt out explicitly.

## 3. Token Handling (token)

**Impact:** HIGH
**Description:** Secure token configuration and validation parameters prevent token replay, forgery, and privilege escalation attacks.
