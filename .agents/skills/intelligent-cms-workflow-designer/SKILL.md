---
name: intelligent-cms-workflow-designer
description: Design CMS review, approval and publishing workflows. Use for CMS tasks that require this capability.
---

# intelligent-cms-workflow-designer

## Activation

Use when asked to design CMS review, approval and publishing workflows. Inspect the target stack, roles and existing conventions before selecting an approach.

## Workflow

Map states, actors, transition conditions, history and responsibilities. Preserve server authorization and handle stale revisions. Make rejection comments and next actions explicit.

Keep business rules and production data outside design and QA changes. Use synthetic or approved non-production data for examples and validation.

## Acceptance

Every allowed transition is tested with its role and invalid transitions are rejected. Record observed evidence and identify skipped checks.

## Example

A rejected draft returns to its editor with the reviewer comment and revision history.
