import { readdir, readFile } from 'node:fs/promises';
import assert from 'node:assert/strict';

const root = new URL('../../../.agents/skills/', import.meta.url);
const expected = [
  "enterprise-ui-ux-architect",
  "design-system-master",
  "admin-dashboard-expert",
  "arabic-english-rtl-ltr",
  "responsive-layout-master",
  "cms-usability-expert",
  "accessibility-wcag-expert",
  "advanced-form-designer",
  "enterprise-data-tables",
  "micro-interactions-expert",
  "frontend-performance-expert",
  "ui-quality-auditor",
  "cms-navigation-architect",
  "visual-regression-testing",
  "employee-productivity-optimizer",
  "intelligent-cms-workflow-designer",
  "smart-search-and-navigation",
  "enterprise-content-editor-expert",
  "human-centered-admin-experience",
  "enterprise-ui-automation-testing",
  "design-system-documentation",
  "accessibility-automation-expert",
  "cms-performance-observability"
];
const entries = await readdir(root, { withFileTypes: true });
for (const name of expected) {
  assert(entries.some(entry => entry.isDirectory() && entry.name === name), `Missing skill ${name}`);
  const content = await readFile(new URL(`${name}/SKILL.md`, root), 'utf8');
  const metadata = content.match(/^---\r?\nname: ([a-z0-9-]+)\r?\ndescription: ([^\r\n]+)\r?\n---\r?\n/);
  assert(metadata && metadata[1] === name && name.length < 64, `Invalid metadata: ${name}`);
  assert(!/[#:\[\]{}]/.test(metadata[2]), `Unexpected YAML punctuation: ${name}`);
  for (const section of ['Activation', 'Workflow', 'Acceptance', 'Example']) {
    assert(content.includes(`## ${section}\n`) || content.includes(`## ${section}\r\n`), `Missing ${section}: ${name}`);
  }
}
console.log(`Validated ${expected.length} discoverable skill entry points.`);

