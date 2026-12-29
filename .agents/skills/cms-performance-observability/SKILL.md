---
name: cms-performance-observability
description: Set up repeatable CMS performance budgets and reporting. Use for CMS tasks that require this capability.
---

# cms-performance-observability

## Activation

Use when asked to set up repeatable CMS performance budgets and reporting. Inspect the target stack, roles and existing conventions before selecting an approach.

## Workflow

Use Lighthouse where supported and track field LCP, INP and CLS separately from lab metrics. Record route, role, locale, viewport, data size and build; use repeated runs and set thresholds from baseline.

Keep business rules and production data outside design and QA changes. Use synthetic or approved non-production data for examples and validation.

## Acceptance

Trend reports show regressions, affected workflows and prioritized actions without fabricated metrics. Record observed evidence and identify skipped checks.

## Example

Flag sustained increases in large-table interaction latency while tracking cold and warm runs separately.

Use the workspace [CMS reference](../../../docs/enterprise-cms/qa/README.md) when available.
