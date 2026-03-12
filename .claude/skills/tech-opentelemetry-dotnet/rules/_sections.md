# Sections

This file defines all sections, their ordering, impact levels, and descriptions.
The section ID (in parentheses) is the filename prefix used to group rules.

---

## 1. Data Safety (safety)

**Impact:** CRITICAL
**Description:** PII and secrets in telemetry data violate compliance requirements (GDPR, CCPA) and create security incidents. Telemetry backends have broader access than production databases.

## 2. Tracing (tracing)

**Impact:** HIGH
**Description:** Distributed tracing with ActivitySource provides end-to-end visibility across service boundaries. Missing spans create blind spots in incident investigation.

## 3. Metrics (metrics)

**Impact:** HIGH
**Description:** Named domain metrics enable SLO-based alerting, capacity planning, and business-level dashboards.

## 4. Logging (logging)

**Impact:** HIGH
**Description:** Correlating log entries with trace IDs enables rapid incident investigation by linking logs to specific distributed traces.
