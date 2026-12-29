# Enterprise CMS implementation

Skill discovery root: `C:/Projects/ERPProsto/ERP_Prosto/.agents/skills`. Each row links to its exact skill directory entry point. Use the skill when the task matches its capability.

| Skill | Activation |
|---|---|
| [enterprise-ui-ux-architect](../../.agents/skills/enterprise-ui-ux-architect/SKILL.md) | Design CMS screens and information architecture |
| [design-system-master](../../.agents/skills/design-system-master/SKILL.md) | Create or evolve CMS tokens and reusable components |
| [admin-dashboard-expert](../../.agents/skills/admin-dashboard-expert/SKILL.md) | Design role-based dashboards and operational widgets |
| [arabic-english-rtl-ltr](../../.agents/skills/arabic-english-rtl-ltr/SKILL.md) | Implement and review Arabic and English localization |
| [responsive-layout-master](../../.agents/skills/responsive-layout-master/SKILL.md) | Design and verify layouts across widths and zoom |
| [cms-usability-expert](../../.agents/skills/cms-usability-expert/SKILL.md) | Improve content management task flows |
| [accessibility-wcag-expert](../../.agents/skills/accessibility-wcag-expert/SKILL.md) | Implement and manually review WCAG 2.2 AA accessibility |
| [advanced-form-designer](../../.agents/skills/advanced-form-designer/SKILL.md) | Design complex CMS forms and validation |
| [enterprise-data-tables](../../.agents/skills/enterprise-data-tables/SKILL.md) | Design accessible data grids and bulk operations |
| [micro-interactions-expert](../../.agents/skills/micro-interactions-expert/SKILL.md) | Design feedback and interaction transitions |
| [frontend-performance-expert](../../.agents/skills/frontend-performance-expert/SKILL.md) | Diagnose and improve CMS frontend speed |
| [ui-quality-auditor](../../.agents/skills/ui-quality-auditor/SKILL.md) | Audit existing CMS interfaces and prioritize findings |
| [cms-navigation-architect](../../.agents/skills/cms-navigation-architect/SKILL.md) | Design scalable role-aware CMS navigation |
| [visual-regression-testing](../../.agents/skills/visual-regression-testing/SKILL.md) | Create deterministic CMS screenshot tests |
| [employee-productivity-optimizer](../../.agents/skills/employee-productivity-optimizer/SKILL.md) | Improve frequent employee task completion |
| [intelligent-cms-workflow-designer](../../.agents/skills/intelligent-cms-workflow-designer/SKILL.md) | Design CMS review, approval and publishing workflows |
| [smart-search-and-navigation](../../.agents/skills/smart-search-and-navigation/SKILL.md) | Improve authorized bilingual content discovery |
| [enterprise-content-editor-expert](../../.agents/skills/enterprise-content-editor-expert/SKILL.md) | Design structured bilingual editing and preview |
| [human-centered-admin-experience](../../.agents/skills/human-centered-admin-experience/SKILL.md) | Simplify administration for mixed technical experience |
| [enterprise-ui-automation-testing](../../.agents/skills/enterprise-ui-automation-testing/SKILL.md) | Automate CMS journeys using compatible browser tools |
| [design-system-documentation](../../.agents/skills/design-system-documentation/SKILL.md) | Document component contracts and examples |
| [accessibility-automation-expert](../../.agents/skills/accessibility-automation-expert/SKILL.md) | Integrate axe-core and triage accessibility regressions |
| [cms-performance-observability](../../.agents/skills/cms-performance-observability/SKILL.md) | Set up repeatable CMS performance budgets and reporting |

## Environment and tool choices

The Git repository is ERP_Prosto. Portal.vbproj targets .NET Framework 4.8 and uses VB.NET ASP.NET Web Forms, server controls and master pages. Site.Master uses the existing Bootstrap RTL theme, Boxicons and DataTables assets. Employee sessions use SessionManager and role-aware menus. CustomerPortal uses a separate identity path. SystemGuides and Information_Pages provide examples of listings, editors and permission-aware readers. Preserve these patterns and server authorization. No frontend framework migration is needed.

Node 22 and .NET SDK 8 are available. Use Visual Studio MSBuild for Web Forms. Playwright and axe are optional browser QA dependencies kept outside the portal. Storybook can document isolated components if the project adopts a supported renderer. Keep Boxicons in this portal. Use Figma references only through an authorized integration. Lighthouse runs belong in an isolated QA environment, with lab and field metrics reported separately.

- [Screen patterns and acceptance checklist](patterns.md)
- [Design tokens and component guidance](design-system.md)
- [QA tooling and results](qa/README.md)

Official references: [Codex skills](https://learn.chatgpt.com/docs/build-skills), [Playwright accessibility](https://playwright.dev/docs/accessibility-testing), [Storybook accessibility](https://storybook.js.org/docs/writing-tests/accessibility-testing/).


## Validation results

- Node validation passed for all 23 entries in the repository discovery directory. Node syntax checks passed for all three QA modules.
- Visual Studio MSBuild built the existing solution successfully. No application source or production data was changed by this work.
- The installed official Python validator could not run through the available Python command. The dependency-free Node validator checked the required metadata, directory names and sections.
- No browser, axe, Lighthouse, screen-reader, RTL/LTR or viewport checks were executed. Playwright and axe were unavailable in the workspace. Automatic discovery by a fresh Codex session was not observed.
- Next: provision an isolated bilingual QA site and install the compatible QA dependencies there, validate representative role journeys, and review the initial visual baselines before enforcing them.
