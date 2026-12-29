
## Enterprise CMS Design and Quality

- Discover project skills in `.agents/skills` and use the smallest relevant set. See the CMS skill index in `docs/enterprise-cms/REPORT.md`.
- Preserve the existing architecture, design system, server authorization and business workflows. Use synthetic or approved non-production data.
- Validate Arabic RTL and English LTR, keyboard access, responsive reflow, and clear feedback. Prioritize high-frequency employee tasks.
- Use the screen quality gates in `docs/enterprise-cms/patterns.md`. Run available build and relevant QA checks and report unexecuted checks explicitly.
- Every new or modified dropdown must offer in-list search even for short lists. Use shared Select2, refresh dependent options and verify add/edit and keyboard selection.
