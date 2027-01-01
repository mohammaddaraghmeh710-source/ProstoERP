# ProstoERP agent instructions

This directory is the .NET 11 workspace. Run solution commands here. The parent repository contains the legacy ERP, CMS skills and Phase 0 evidence.

## Start every task here

1. Read [AI_CONTEXT.md](doc/AI_CONTEXT.md) and [ARCHITECTURE_RULES.md](doc/ARCHITECTURE_RULES.md) before planning or editing. Check for narrower instructions in the directories you will touch. Follow the user's current scope.
2. Check the working directory, branch and `git status --short --branch`. Inspect relevant existing changes, including untracked work. Preserve unrelated edits and local configuration. Stage only the requested work when asked to commit.
3. Identify the feature owner, callers and expected behavior from the current source. For migrations, consult the [Phase 0 evidence](../docs/architecture/phase-0/README.md) and [behavior matrix](../docs/architecture/phase-0/behavior.md). Resolve differences against the actual legacy implementation and record uncertainties.
4. Keep new .NET 11 implementation in this solution directory. Leave Flutter and the reference repositories untouched. Do not create test projects. Keep the legacy solution intact until migration verification and explicit cleanup approval.
5. Verify the affected behavior within scope. Report what changed, what passed and what remains unverified. Update the context when a milestone or entry point changes and the rules when an architecture decision changes.

For review or planning requests, leave implementation files unchanged. A migration roadmap does not authorize executing later phases, applying SQL, deploying, cutting over traffic or deleting legacy files.

## Enterprise CMS Design and Quality

- Discover project skills in `../.agents/skills` and use the smallest relevant set. See the CMS skill index in `../docs/enterprise-cms/REPORT.md`.
- Preserve the existing architecture, design system, server authorization and business workflows. Use synthetic or approved non-production data.
- Validate Arabic RTL and English LTR, keyboard access, responsive reflow, and clear feedback. Prioritize high-frequency employee tasks.
- Use the screen quality gates in `../docs/enterprise-cms/patterns.md`. Run available build and relevant QA checks and report unexecuted checks explicitly.
- Every new or modified dropdown must offer in-list search even for short lists. Use shared Select2, refresh dependent options and verify add/edit and keyboard selection.
