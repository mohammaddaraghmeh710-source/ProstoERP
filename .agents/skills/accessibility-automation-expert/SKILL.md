---
name: accessibility-automation-expert
description: Integrate axe-core and triage accessibility regressions. Use for CMS tasks that require this capability.
---

# accessibility-automation-expert

## Activation

Use when asked to integrate axe-core and triage accessibility regressions. Inspect the target stack, roles and existing conventions before selecting an approach.

## Workflow

Scan ready states after navigation, invalid submit and dialog open in both locales. Use WCAG tags and keep violations with selectors and severity. Add manual checks for focus order, announcements and assistive technology.

Keep business rules and production data outside design and QA changes. Use synthetic or approved non-production data for examples and validation.

## Acceptance

Failures identify screen, locale and state; automated passes never certify conformance. Record observed evidence and identify skipped checks.

## Example

An axe check runs after opening a dialog and a keyboard check verifies Escape and focus return.

Use the workspace [CMS reference](../../../docs/enterprise-cms/qa/README.md) when available.
