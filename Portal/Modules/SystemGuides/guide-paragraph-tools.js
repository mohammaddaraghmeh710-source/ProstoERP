'use strict';

window.guideParagraphTools = (() => {
    const paragraphStyles = ['line-height', 'margin-top', 'margin-bottom', 'margin-inline-start',
        'margin-inline-end', 'text-indent'];
    const characterStyles = ['bold', 'italic', 'underline', 'strikethrough', 'subscript', 'superscript',
        'fontFamily', 'fontSize', 'fontColor', 'fontBackgroundColor', 'highlight'];
    const lineSpacingValues = ['1', '1.15', '1.5', '2', '2.5', '3'];
    const pointsPerUnit = { pt: 1, px: 0.75, in: 72, cm: 72 / 2.54, mm: 72 / 25.4, pc: 12 };

    function selectedParagraphs(editor) {
        const schema = editor.model.schema;
        const ghs = editor.plugins.get('GeneralHtmlSupport');
        return [...editor.model.document.selection.getSelectedBlocks()].flatMap(block => {
            const tag = editor.editing.mapper.toViewElement(block)?.name;
            if (!tag || !/^(p|div|li|h[1-6])$/.test(tag)) return [];
            const key = ghs.getGhsAttributeNameForElement(tag);
            return schema.checkAttribute(block, key) ? [{ block, key }] : [];
        });
    }

    function updateParagraphs(editor, paragraphs, styles = {}, direction) {
        editor.model.change(writer => {
            for (const { block, key } of paragraphs) {
                const current = block.getAttribute(key) || {};
                const nextStyles = { ...current.styles };
                const attributes = { ...current.attributes };
                const flow = direction || attributes.dir || nextStyles.direction || editor.locale.contentLanguageDirection;
                for (const [name, value] of Object.entries(styles)) {
                    if (name === 'margin-inline-start') delete nextStyles[flow === 'rtl' ? 'margin-right' : 'margin-left'];
                    if (name === 'margin-inline-end') delete nextStyles[flow === 'rtl' ? 'margin-left' : 'margin-right'];
                    if (value) nextStyles[name] = value;
                    else delete nextStyles[name];
                }
                if (direction !== undefined) {
                    delete nextStyles.direction;
                    if (direction) attributes.dir = direction;
                    else delete attributes.dir;
                }
                if (Object.keys(nextStyles).length || Object.keys(attributes).length || current.classes?.length) {
                    writer.setAttribute(key, { ...current, styles: nextStyles, attributes }, block);
                } else {
                    writer.removeAttribute(key, block);
                }
            }
        });
    }

    function paragraphFormatting(paragraph) {
        return paragraph?.block.getAttribute(paragraph.key) || {};
    }

    function points(value) {
        if (value === '0') return 0;
        const match = value && /^(-?[\d.]+)(pt|px|in|cm|mm|pc)$/.exec(value);
        return match ? Math.round(4 * Number(match[1]) * pointsPerUnit[match[2]]) / 4 : null;
    }

    function lineSpacingLabel(value) {
        return value.includes('.') ? value : value + '.0';
    }

    function lineSpacingDropdown(editor, locale) {
        const { Collection, ViewModel, createDropdown, addListToDropdown } = window.CKEDITOR;
        const dropdown = createDropdown(locale);
        dropdown.buttonView.set({ label: 'Line and Paragraph Spacing', ariaLabel: 'Line and Paragraph Spacing',
            class: 'guide-editor-tool guide-tool-spacing', tooltip: true });
        dropdown.bind('isEnabled').to(editor, 'isReadOnly', readOnly => !readOnly);
        const items = new Collection();
        const values = lineSpacingValues.map(value => new ViewModel({
            label: lineSpacingLabel(value), value, isToggleable: true, isOn: false, withText: true
        }));
        for (const model of values) items.add({ type: 'button', model });
        items.add({ type: 'separator' });
        items.add({ type: 'button', model: new ViewModel({ label: 'Line Spacing Options…', withText: true, action: 'options' }) });
        const before = new ViewModel({ label: 'Add Space Before Paragraph', withText: true, margin: 'margin-top' });
        const after = new ViewModel({ label: 'Add Space After Paragraph', withText: true, margin: 'margin-bottom' });
        items.add({ type: 'button', model: before });
        items.add({ type: 'button', model: after });
        addListToDropdown(dropdown, items, { ariaLabel: 'Line and Paragraph Spacing' });
        dropdown.on('change:isOpen', (_, __, open) => {
            if (!open) return;
            const { styles = {} } = paragraphFormatting(selectedParagraphs(editor)[0]);
            const spacing = styles['line-height']?.endsWith('%')
                ? String(parseFloat(styles['line-height']) / 100) : styles['line-height'];
            for (const item of values) item.isOn = spacing === item.value || Number(spacing) === Number(item.value);
            before.label = (parseFloat(styles[before.margin]) > 0 ? 'Remove' : 'Add') + ' Space Before Paragraph';
            after.label = (parseFloat(styles[after.margin]) > 0 ? 'Remove' : 'Add') + ' Space After Paragraph';
        });
        dropdown.on('execute', event => {
            const command = event.source;
            if (command.action === 'options') {
                paragraphLayout(editor);
                return;
            }
            const paragraphs = selectedParagraphs(editor);
            if (command.margin) {
                const { styles = {} } = paragraphFormatting(paragraphs[0]);
                updateParagraphs(editor, paragraphs, { [command.margin]: parseFloat(styles[command.margin]) > 0 ? '0pt' : '8pt' });
            } else if (command.value) {
                updateParagraphs(editor, paragraphs, { 'line-height': command.value });
            }
            editor.editing.view.focus();
        });
        return dropdown;
    }

    function paragraphLayout(editor) {
        const paragraphs = selectedParagraphs(editor);
        if (!paragraphs.length) return;
        const current = paragraphFormatting(paragraphs[0]);
        const dialog = document.createElement('dialog');
        dialog.className = 'guide-table-properties guide-paragraph-properties';
        dialog.dir = 'ltr';
        dialog.lang = 'en';
        dialog.setAttribute('aria-label', 'Paragraph Layout');
        dialog.innerHTML = `
            <form method="dialog">
                <h5>Paragraph Layout</h5>
                <label class="form-label d-block">Line spacing
                    <select class="form-select" name="line-height">
                        <option value="">Default</option>
                        ${lineSpacingValues.map(value => '<option value="' + value + '">' + lineSpacingLabel(value) + '</option>').join('')}
                        <option value="custom">Custom…</option>
                    </select>
                </label>
                <label class="form-label" data-custom-spacing hidden>Custom line spacing
                    <input class="form-control" type="number" name="custom-spacing" min="0.5" max="10" step="0.01" value="1.15" disabled>
                </label>
                <div class="guide-paragraph-spaces">
                    <label class="form-label">Space before (pt)
                        <input class="form-control" type="number" name="margin-top" min="0" max="144" step="0.25">
                    </label>
                    <label class="form-label">Space after (pt)
                        <input class="form-control" type="number" name="margin-bottom" min="0" max="144" step="0.25">
                    </label>
                </div>
                <fieldset class="mb-3">
                    <legend class="h6">Indent Ruler</legend>
                    <div class="guide-paragraph-ruler" aria-hidden="true"><span>0</span><span>24</span><span>48</span>
                        <span>72</span><span>96</span><span>120</span><span>144 pt</span></div>
                    <label class="guide-ruler-field">Start indent
                        <input type="range" name="margin-inline-start" min="0" max="144" step="1" value="0">
                        <output>0 pt</output>
                    </label>
                    <label class="guide-ruler-field">End indent
                        <input type="range" name="margin-inline-end" min="0" max="144" step="1" value="0">
                        <output>0 pt</output>
                    </label>
                    <label class="guide-ruler-field">First-line offset
                        <input type="range" name="text-indent" min="-72" max="72" step="1" value="0">
                        <output>0 pt</output>
                    </label>
                </fieldset>
                <label class="form-label d-block">Paragraph direction
                    <select class="form-select" name="direction">
                        <option value="">Use editor direction</option>
                        <option value="ltr">Left to Right</option>
                        <option value="rtl">Right to Left</option>
                    </select>
                </label>
                <div class="d-flex justify-content-end gap-2">
                    <button type="button" class="btn btn-label-secondary" data-cancel>Cancel</button>
                    <button type="submit" class="btn btn-primary">Apply</button>
                </div>
            </form>`;
        const form = dialog.querySelector('form');
        const line = form.elements.namedItem('line-height');
        const custom = form.elements.namedItem('custom-spacing');
        const customLabel = dialog.querySelector('[data-custom-spacing]');
        const savedSpacing = current?.styles?.['line-height'];
        if (savedSpacing && ![...line.options].some(option => option.value === savedSpacing)) {
            line.add(new Option(savedSpacing, savedSpacing), line.options[line.options.length - 1]);
        }
        line.value = savedSpacing || '';
        const direction = form.elements.namedItem('direction');
        const previousDirection = current?.attributes?.dir || current?.styles?.direction;
        direction.value = previousDirection === 'ltr' || previousDirection === 'rtl' ? previousDirection : '';
        const ruler = dialog.querySelector('fieldset');
        ruler.dir = direction.value || editor.locale.contentLanguageDirection;
        for (const field of form.querySelectorAll('input[type=number], input[type=range]')) {
            const saved = points(current.styles?.[field.name]);
            if (saved !== null) field.value = saved;
            if (field.type === 'range') field.closest('.guide-ruler-field').querySelector('output').textContent = field.value + ' pt';
        }
        const changed = new Set();
        form.addEventListener('input', event => {
            const field = event.target;
            changed.add(field.name);
            if (field === line) {
                customLabel.hidden = line.value !== 'custom';
                custom.disabled = customLabel.hidden;
            }
            if (field.type === 'range') field.closest('.guide-ruler-field').querySelector('output').textContent = field.value + ' pt';
            if (field === direction) ruler.dir = direction.value || editor.locale.contentLanguageDirection;
        });
        form.addEventListener('submit', event => {
            event.preventDefault();
            const styles = {};
            for (const name of paragraphStyles.filter(name => changed.has(name))) {
                const value = form.elements.namedItem(name).value;
                styles[name] = value && name !== 'line-height' ? value + 'pt' : value;
            }
            if (styles['line-height'] === 'custom') styles['line-height'] = custom.value;
            updateParagraphs(editor, paragraphs, styles, changed.has('direction') ? direction.value : undefined);
            dialog.close();
        });
        dialog.querySelector('[data-cancel]').addEventListener('click', () => dialog.close());
        dialog.addEventListener('close', () => {
            dialog.remove();
            editor.editing.view.focus();
        }, { once: true });
        // The editor is already inside the offcanvas form. Put this second form outside it.
        document.body.append(dialog);
        dialog.showModal();
    }

    function formatPainter(editor, button) {
        const model = editor.model;
        const selection = model.document.selection;
        let copied;
        const cancel = () => {
            copied = undefined;
            button.isOn = false;
            editor.editing.view.change(writer => writer.removeClass('guide-paint-format', editor.editing.view.document.getRoot()));
        };
        const copy = () => {
            const range = selection.getFirstRange();
            let firstText;
            if (!selection.isCollapsed && range) {
                for (const item of range.getItems()) {
                    if (item.is('$textProxy')) { firstText = item; break; }
                }
            }
            copied = new Map(characterStyles.map(name => [name, (firstText || selection).getAttribute(name)]));
            button.isOn = true;
            editor.editing.view.change(writer => writer.addClass('guide-paint-format', editor.editing.view.document.getRoot()));
            editor.editing.view.focus();
        };
        const apply = (paintClickedWord = false) => {
            if (!copied || editor.isReadOnly) return;
            model.change(writer => {
                if (paintClickedWord && selection.isCollapsed) {
                    const position = selection.getFirstPosition();
                    const text = [position?.textNode, position?.nodeAfter, position?.nodeBefore]
                        .find(node => node?.is('$text'));
                    if (text) {
                        const offset = position.offset - text.startOffset;
                        const word = [...text.data.matchAll(/[\p{L}\p{M}\p{N}_]+/gu)]
                            .find(match => match.index <= offset && match.index + match[0].length >= offset);
                        if (word) {
                            writer.setSelection(writer.createRange(
                                writer.createPositionAt(text.parent, text.startOffset + word.index),
                                writer.createPositionAt(text.parent, text.startOffset + word.index + word[0].length)
                            ));
                        }
                    }
                }
                for (const [name, value] of copied) {
                    if (selection.isCollapsed) {
                        if (!model.schema.checkAttributeInSelection(selection, name)) continue;
                        if (value === undefined) writer.removeSelectionAttribute(name);
                        else writer.setSelectionAttribute(name, value);
                    } else {
                        for (const range of model.schema.getValidRanges(selection.getRanges(), name)) {
                            if (value === undefined) writer.removeAttribute(name, range);
                            else writer.setAttribute(name, value, range);
                        }
                    }
                }
            });
            cancel();
        };
        button.on('execute', () => copied ? cancel() : copy());
        editor.keystrokes.set('CTRL+ALT+C', (_, stop) => { copy(); stop(); });
        editor.keystrokes.set('CTRL+ALT+V', (_, stop) => {
            if (copied) { apply(); stop(); }
        });
        editor.keystrokes.set('ESC', (_, stop) => { if (copied) { cancel(); stop(); } });
        editor.on('ready', () => {
            editor.editing.view.getDomRoot().addEventListener('pointerup', () => {
                if (copied) requestAnimationFrame(() => apply(true));
            });
        });
    }

    return function GuideParagraphTools(editor) {
        const factory = editor.ui.componentFactory;
        factory.add('guideLineSpacing', locale => lineSpacingDropdown(editor, locale));
        for (const [name, label, flow] of [
            ['guideLeftToRight', 'Left to Right', 'ltr'],
            ['guideRightToLeft', 'Right to Left', 'rtl']
        ]) {
            factory.add(name, locale => {
                const button = new window.CKEDITOR.ButtonView(locale);
                button.set({ label, ariaLabel: label, class: 'guide-editor-tool guide-tool-' + flow, tooltip: true });
                button.bind('isEnabled').to(editor, 'isReadOnly', readOnly => !readOnly);
                button.on('execute', () => {
                    updateParagraphs(editor, selectedParagraphs(editor), {}, flow);
                    editor.editing.view.focus();
                });
                return button;
            });
        }
        factory.add('guideFormatPainter', locale => {
            const button = new window.CKEDITOR.ButtonView(locale);
            button.set({
                label: 'Copy Format',
                ariaLabel: 'Copy Format',
                withText: true,
                class: 'guide-editor-tool guide-tool-painter',
                isToggleable: true,
                tooltip: 'Copy formatting (Ctrl+Alt+C). Select text to apply or press Ctrl+Alt+V.'
            });
            button.bind('isEnabled').to(editor, 'isReadOnly', readOnly => !readOnly);
            formatPainter(editor, button);
            return button;
        });
    };
})();
