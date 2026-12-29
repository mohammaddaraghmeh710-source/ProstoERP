---
name: enterprise-data-tables
description: Design accessible data grids and bulk operations. Use for CMS tasks that require this capability.
---

# enterprise-data-tables

## Activation

Use when asked to design accessible data grids and bulk operations. Inspect the target stack, roles and existing conventions before selecting an approach.

## Workflow

Preserve sort/filter/page state and stable IDs. Use server pagination for large collections; add visibility, resizing, virtualization or export only when justified. Define explicit page versus all-results selection and authorize server actions.

Keep business rules and production data outside design and QA changes. Use synthetic or approved non-production data for examples and validation.

## Acceptance

Sorting announces direction; empty/error/loading are distinct; selection and exports obey scope. Record observed evidence and identify skipped checks.

## Example

Bulk archive shows 12 selected rows and reports individual failures.
