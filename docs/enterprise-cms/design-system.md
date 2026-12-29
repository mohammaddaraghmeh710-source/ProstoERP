# Design system architecture

Keep vendor theme primitives behind semantic aliases. Define component aliases for buttons, fields, tables, dialogs, cards and navigation. Scope overrides to the module and use existing fonts and icon assets. Use logical properties and dir-aware directional icons. Keep identifiers in an isolated LTR context. Test every interactive variant in light and dark themes.

| Layer | Examples | Ownership |
|---|---|---|
| Primitive | Brand palette, type families, spacing steps | Theme |
| Semantic | Surface, text, muted text, border, focus, action, danger | Shared system |
| Component | Primary button foreground, input error border, table density | Component |

Use 4 px spacing increments as a starting point. Choose an Arabic family with readable joining and an English family with comparable x-height. Avoid fixed line heights for Arabic forms. Document responsive grid, elevation, radius and focus before adding custom variants.

## Component contract template

Record purpose, anatomy, token aliases, supported variants, default/loading/empty/error/disabled states, keyboard contract, screen-reader output, RTL/LTR differences, examples and verification evidence. For charts add data provenance and a textual equivalent. For dialogs add initial focus, Escape behavior and focus return. For tables add sort announcement and selection scope.
