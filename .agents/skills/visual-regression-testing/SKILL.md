---
name: visual-regression-testing
description: Create deterministic CMS screenshot tests. Use for CMS tasks that require this capability.
---

# visual-regression-testing

## Activation

Use when asked to create deterministic CMS screenshot tests. Inspect the target stack, roles and existing conventions before selecting an approach.

## Workflow

Freeze time, synthetic data and animation; stabilize fonts. Compare same browser/OS baselines for RTL/LTR, light/dark, widths and critical states. Review intentional diffs before updating baselines.

Keep business rules and production data outside design and QA changes. Use synthetic or approved non-production data for examples and validation.

## Acceptance

Reports expose expected, actual and diff images; sensitive content is excluded. Record observed evidence and identify skipped checks.

## Example

Capture a validation dialog in Arabic dark mode with focus visible.

Use the workspace [CMS reference](../../../docs/enterprise-cms/qa/README.md) when available.
