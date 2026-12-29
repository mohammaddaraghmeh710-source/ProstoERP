# CMS QA workflow

Run `node docs/enterprise-cms/qa/validate-skills.mjs` from the workspace root. Run the installed skill-creator quick_validate.py for each skill when Python and its YAML dependency are available.

The optional browser harness uses Playwright and axe. Install compatible versions in an isolated QA workspace and run from there with the config and spec copied together. Set CMS_QA_URL to an approved loopback QA site. Set CMS_QA_AR_PATH and CMS_QA_EN_PATH to representative localized routes. Optionally set CMS_QA_STORAGE_STATE to a private Playwright state file outside version control. Default checks are read-only. Keep screenshots and reports private.

For Lighthouse, use a QA URL and record version, viewport, network, fixture size and build. Compare repeated runs against an agreed baseline. Use field data for INP and distinguish it from lab proxies. Record LCP and CLS, payload and table interaction separately.

Manual gates: tab order, focus return, screen-reader reading and errors in Arabic/English, zoom, orientation, keyboard tables and dialogs, and visible contrast in all states. Automated findings do not establish WCAG conformance.
