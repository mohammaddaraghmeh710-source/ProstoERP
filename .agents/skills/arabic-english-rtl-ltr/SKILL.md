---
name: arabic-english-rtl-ltr
description: Implement and review Arabic and English localization. Use for CMS tasks that require this capability.
---

# arabic-english-rtl-ltr

## Activation

Use when asked to implement and review Arabic and English localization. Inspect the target stack, roles and existing conventions before selecting an approach.

## Workflow

Set document lang and dir from locale. Use logical CSS; isolate mixed values with bdi or dir=auto. Localize validation, notifications and table controls; format dates and counts through locale APIs. Mirror directional arrows selectively.

Keep business rules and production data outside design and QA changes. Use synthetic or approved non-production data for examples and validation.

## Acceptance

Exercise both locales including Arabic labels, Western identifiers, email, phone numbers and mixed punctuation. Record observed evidence and identify skipped checks.

## Example

Keep order ID AB-123 LTR inside an Arabic confirmation message.
