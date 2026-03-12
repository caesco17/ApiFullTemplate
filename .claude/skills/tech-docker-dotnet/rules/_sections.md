# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Security (security)

**Impact:** CRITICAL
**Description:** Running containers as root violates the principle of least privilege and is flagged as CRITICAL by container security scanners (Trivy, Snyk).

## 2. Dockerfile Design (dockerfile)

**Impact:** HIGH
**Description:** Multi-stage builds produce smaller, more secure images by separating build tools from the runtime image.

## 3. Health (health)

**Impact:** HIGH
**Description:** HEALTHCHECK configuration enables Docker and Kubernetes to detect degraded containers and route traffic correctly.

## 4. Configuration (config)

**Impact:** HIGH
**Description:** Environment-based configuration allows the same image to run across dev, staging, and production without rebuilding.
