---
name: enterprise-ui-automation-testing
description: Automate CMS journeys using compatible browser tools. Use for CMS tasks that require this capability.
---

# enterprise-ui-automation-testing

## Activation

Use when asked to automate CMS journeys using compatible browser tools. Inspect the target stack, roles and existing conventions before selecting an approach.

## Workflow

Use Playwright when approved and installed. Seed synthetic fixtures; isolate sessions by role and keep credentials out of source and traces. Use role/name locators, assert persisted outcomes and limit destructive cases to disposable environments.

Keep business rules and production data outside design and QA changes. Use synthetic or approved non-production data for examples and validation.

## Acceptance

Cover authentication, navigation, forms, grids, dialogs, locale, keyboard and viewports with useful failure artifacts. Record observed evidence and identify skipped checks.

## Example

A draft test saves, reloads and confirms persistence in an isolated test tenant.

Use the workspace [CMS reference](../../../docs/enterprise-cms/qa/README.md) when available.
