'use strict';

window.guideEditor = (() => {
    const editors = new WeakMap();
    const modelBaselines = new WeakMap();
    const pending = new WeakSet();
    const lockedFields = new WeakSet();
    const assets = new Map();
    const editorStyles = document.querySelector('[data-guide-editor-styles]');
    const vendorPath = '/assets/vendor/ckeditor5/49.1.0/';
    const fontFamilies = [
        'ERP Almarai', 'Arial', 'Arial Black', 'Aptos', 'Calibri', 'Cambria', 'Cascadia Code',
        'Century Gothic', 'Comic Sans MS', 'Consolas', 'Constantia', 'Corbel', 'Courier New',
        'Franklin Gothic Medium', 'Garamond', 'Georgia', 'Helvetica', 'Impact', 'Lucida Sans Unicode',
        'Palatino Linotype', 'Segoe UI', 'Segoe UI Light', 'Segoe UI Semibold', 'Tahoma', 'Times New Roman',
        'Trebuchet MS', 'Verdana', 'Arabic Typesetting', 'Amiri', 'Cairo', 'Droid Arabic Naskh',
        'Dubai', 'Geeza Pro', 'Noto Kufi Arabic', 'Noto Naskh Arabic', 'Noto Sans Arabic', 'Sakkal Majalla',
        'Simplified Arabic', 'Traditional Arabic', 'Urdu Typesetting', 'Microsoft Uighur'
    ];
    const validFontName = /^[\p{L}\p{N}][\p{L}\p{N}\p{M} ._+&()'-]{0,99}$/u;

    function loadAsset(url, script) {
        if (assets.has(url)) return assets.get(url);
        const promise = new Promise((resolve, reject) => {
            const element = document.createElement(script ? 'script' : 'link');
            if (script) {
                element.src = url;
            } else {
                element.rel = 'stylesheet';
                element.href = url;
            }
            element.addEventListener('load', resolve, { once: true });
            element.addEventListener('error', () => {
                assets.delete(url);
                element.remove();
                reject(new Error('Unable to load ' + url));
            }, { once: true });
            editorStyles.before(element);
        });
        assets.set(url, promise);
        return promise;
    }

    function prepare() {
        return Promise.all([
            loadAsset(vendorPath + 'ckeditor5.css', false),
            loadAsset(vendorPath + 'ckeditor5.umd.js', true),
            loadAsset('/assets/vendor/dompurify/3.4.18/purify.min.js', true)
        ]);
    }

    function cleanHtml(html) {
        // Keep task-list checkboxes as inert markup and leave the final allowlist to the server.
        const template = document.createElement('template');
        template.content.append(window.DOMPurify.sanitize(html, {
            USE_PROFILES: { html: true },
            FORBID_TAGS: ['style', 'form', 'button', 'textarea', 'select', 'iframe', 'object', 'embed', 'template'],
            FORBID_ATTR: ['srcset', 'contenteditable'],
            ALLOW_DATA_ATTR: false,
            RETURN_DOM_FRAGMENT: true
        }));
        for (const input of template.content.querySelectorAll('input')) {
            if (input.type !== 'checkbox' || !input.matches('ul.todo-list label.todo-list__label > input')) {
                input.remove();
                continue;
            }
            const checkbox = document.createElement('input');
            checkbox.type = 'checkbox';
            checkbox.disabled = true;
            if (input.hasAttribute('checked')) checkbox.setAttribute('checked', '');
            input.replaceWith(checkbox);
        }
        return template;
    }

    function guideImageUpload(editor) {
        editor.plugins.get('FileRepository').createUploadAdapter = loader => {
            const reader = new FileReader();
            let aborted = false;
            return {
                async upload() {
                    const file = await loader.file;
                    if (!file || aborted) throw new Error('Image loading was cancelled.');
                    if (!['image/png', 'image/jpeg', 'image/gif', 'image/webp'].includes(file.type)) {
                        throw new Error('Use a PNG, JPEG, GIF or WebP image.');
                    }
                    return new Promise((resolve, reject) => {
                        reader.onload = () => resolve({ default: reader.result });
                        reader.onerror = () => reject(new Error('The image could not be read.'));
                        reader.onabort = () => reject(new Error('Image loading was cancelled.'));
                        reader.readAsDataURL(file);
                    });
                },
                abort() {
                    aborted = true;
                    if (reader.readyState === FileReader.LOADING) reader.abort();
                }
            };
        };
    }

    function loadEditorContent(editor, html) {
        editor.setData(cleanHtml(html).innerHTML);
        modelBaselines.set(editor, { html, normalized: editor.getData() });
    }

    function selectedTable(editor) {
        const selection = editor.model.document.selection;
        const selected = selection.getSelectedElement();
        return selected?.is('element', 'table') ? selected : selection.getFirstPosition()?.findAncestor('table');
    }

    function applyTableBorders(editor, table, wholeTable, style, width, color) {
        const { model } = editor;
        const originalSelection = model.createSelection(model.document.selection);
        const batch = model.createBatch();

        if (wholeTable) {
            const cells = [...table.getChildren()]
                .filter(row => row.is('element', 'tableRow'))
                .flatMap(row => [...row.getChildren()].filter(cell => cell.is('element', 'tableCell')));
            if (!cells.length) return;
            model.change(writer => writer.setSelection(cells.map(cell => writer.createRangeOn(cell))));
        }

        const border = [
            ['Style', style],
            ['Width', style === 'none' ? '0px' : width + 'px'],
            ['Color', color]
        ];
        try {
            for (const [property, value] of border) {
                if (wholeTable) editor.execute('tableBorder' + property, { value, batch });
                editor.execute('tableCellBorder' + property, { value, batch });
            }
        } finally {
            if (wholeTable) model.change(writer => writer.setSelection(originalSelection));
        }
    }

    function showTableBorders(editor) {
        const table = selectedTable(editor);
        if (!table || editor.isReadOnly) return;
        const tableUtils = editor.plugins.get('TableUtils');
        const cells = tableUtils.getSelectionAffectedTableCells(editor.model.document.selection);
        const dialog = document.createElement('dialog');
        dialog.className = 'guide-table-properties';
        dialog.dir = 'ltr';
        dialog.lang = 'en';
        dialog.setAttribute('aria-label', 'Table Borders');
        dialog.innerHTML = `
            <h5>Table Borders</h5>
            <div class="row g-3">
                <label class="col-12 form-label">Apply to
                    <select class="form-select" data-scope>
                        <option value="table">Whole table, including cells</option>
                        <option value="cells">Selected cells</option>
                    </select>
                </label>
                <label class="col-6 col-sm-4 form-label">Style
                    <select class="form-select" data-style>
                        <option value="solid">Solid</option>
                        <option value="dashed">Dashed</option>
                        <option value="dotted">Dotted</option>
                        <option value="double">Double</option>
                        <option value="groove">Groove</option>
                        <option value="ridge">Ridge</option>
                        <option value="inset">Inset</option>
                        <option value="outset">Outset</option>
                        <option value="none">No borders</option>
                    </select>
                </label>
                <label class="col-6 col-sm-4 form-label">Width (px)
                    <input type="number" class="form-control" data-width min="1" max="30" step="1" required>
                </label>
                <label class="col-12 col-sm-4 form-label">Color
                    <input type="color" class="form-control form-control-color" data-color>
                </label>
            </div>
            <div class="guide-border-preview mb-3" data-preview>Preview</div>
            <div class="d-flex justify-content-end gap-2">
                <button type="button" class="btn btn-label-secondary" data-cancel>Cancel</button>
                <button type="button" class="btn btn-primary" data-apply>Apply</button>
            </div>`;
        const scope = dialog.querySelector('[data-scope]');
        const style = dialog.querySelector('[data-style]');
        const width = dialog.querySelector('[data-width]');
        const color = dialog.querySelector('[data-color]');
        const preview = dialog.querySelector('[data-preview]');
        const selectedOption = scope.options[1];
        selectedOption.disabled = !cells.length;
        if (cells.length) selectedOption.textContent += ' (' + cells.length + ')';
        if (cells.length > 1) scope.value = 'cells';

        const updatePreview = () => {
            const none = style.value === 'none';
            width.disabled = none;
            color.disabled = none;
            preview.style.border = none ? '0' : (width.value || 1) + 'px ' + style.value + ' ' + color.value;
        };

        const loadBorders = () => {
            const targetCell = scope.value === 'cells' ? cells[0] : null;
            const view = editor.editing.mapper.toViewElement(targetCell || table);
            const wrapper = view && editor.editing.view.domConverter.mapViewToDom(view);
            const element = targetCell || wrapper?.matches('table') ? wrapper : wrapper?.querySelector('table');
            const current = element && getComputedStyle(element);
            const currentStyle = current?.borderTopStyle;
            style.value = [...style.options].some(option => option.value === currentStyle) ? currentStyle : 'solid';
            const currentWidth = parseFloat(current?.borderTopWidth);
            width.value = Number.isFinite(currentWidth) ? Math.max(1, Math.min(30, Math.round(currentWidth))) : 1;
            // The native picker takes hex; canvas normalizes the computed RGB color.
            const canvas = document.createElement('canvas').getContext('2d');
            canvas.fillStyle = current?.borderTopColor || '#333333';
            color.value = /^#[0-9a-f]{6}$/i.test(canvas.fillStyle) ? canvas.fillStyle : '#333333';
            updatePreview();
        };

        scope.addEventListener('change', loadBorders);
        dialog.addEventListener('input', updatePreview);
        loadBorders();
        dialog.addEventListener('close', () => dialog.remove(), { once: true });
        dialog.querySelector('[data-cancel]').addEventListener('click', () => dialog.close());
        dialog.querySelector('[data-apply]').addEventListener('click', () => {
            if (!width.reportValidity()) return;
            applyTableBorders(editor, table, scope.value === 'table', style.value, width.valueAsNumber, color.value);
            dialog.close();
            editor.editing.view.focus();
        });
        editor.config.get('ui.overlayContainer').append(dialog);
        dialog.showModal();
        scope.focus();
    }

    function showTableSummary(editor) {
        const table = selectedTable(editor);
        if (!table || editor.isReadOnly) return;
        const attributeName = editor.plugins.get('GeneralHtmlSupport').getGhsAttributeNameForElement('table');
        const dialog = document.createElement('dialog');
        dialog.className = 'guide-table-properties';
        dialog.dir = 'ltr';
        dialog.lang = 'en';
        dialog.setAttribute('aria-label', 'Table Summary');
        dialog.innerHTML = `
            <h5>Table Summary</h5>
            <label class="form-label d-block">Summary
                <textarea class="form-control" rows="3" maxlength="2000"></textarea>
            </label>
            <div class="d-flex justify-content-end gap-2">
                <button type="button" class="btn btn-label-secondary" data-cancel>Cancel</button>
                <button type="button" class="btn btn-primary" data-apply>Apply</button>
            </div>`;
        const summary = dialog.querySelector('textarea');
        summary.value = table.getAttribute(attributeName)?.attributes?.summary || '';
        dialog.addEventListener('close', () => dialog.remove(), { once: true });
        dialog.querySelector('[data-cancel]').addEventListener('click', () => dialog.close());
        dialog.querySelector('[data-apply]').addEventListener('click', () => {
            const html = table.getAttribute(attributeName) || {};
            const attributes = { ...html.attributes };
            const value = summary.value.trim();
            if (value) attributes.summary = value;
            else delete attributes.summary;
            editor.model.change(writer => writer.setAttribute(attributeName, { ...html, attributes }, table));
            dialog.close();
        });
        editor.config.get('ui.overlayContainer').append(dialog);
        dialog.showModal();
        summary.focus();
    }

    function guideTableButtons(editor) {
        editor.ui.componentFactory.add('guideTableBorders', locale => {
            const button = new window.CKEDITOR.ButtonView(locale);
            button.set({ label: 'Borders', ariaLabel: 'Table Borders', withText: true, tooltip: 'Table Borders' });
            button.bind('isEnabled').to(editor.commands.get('tableBorderStyle'));
            button.on('execute', () => showTableBorders(editor));
            return button;
        });

        editor.ui.componentFactory.add('guideTableSummary', locale => {
            const button = new window.CKEDITOR.ButtonView(locale);
            button.set({ label: 'Table Summary', withText: true, tooltip: true });
            button.bind('isEnabled').to(editor, 'isReadOnly', value => !value);
            button.on('execute', () => showTableSummary(editor));
            return button;
        });
    }

    function classicFontDropdowns(editor) {
        const factory = editor.ui.componentFactory;
        for (const [name, original, label, description] of [
            ['guideFontFamily', 'fontFamily', 'Font', 'Font Family'],
            ['guideFontSize', 'fontSize', 'Size', 'Font Size']
        ]) {
            factory.add(name, () => {
                const dropdown = factory.create(original);
                dropdown.buttonView.set({ label, ariaLabel: description, tooltip: description, withText: true, icon: undefined });
                if (original === 'fontFamily') {
                    const more = new window.CKEDITOR.ButtonView(editor.locale);
                    more.set({ label: 'More fonts…', withText: true, class: 'guide-more-fonts' });
                    more.on('execute', () => {
                        dropdown.isOpen = false;
                        showMoreFonts(editor);
                    });
                    dropdown.panelView.children.add(more);
                }
                return dropdown;
            });
        }
    }

    function showMoreFonts(editor) {
        const dialog = document.createElement('dialog');
        dialog.className = 'guide-table-properties';
        dialog.dir = 'ltr';
        dialog.lang = 'en';
        dialog.setAttribute('aria-label', 'More Fonts');
        dialog.innerHTML = `
            <h5>More Fonts</h5>
            <label class="form-label d-block">Font family
                <input class="form-control" list="guide-font-options" maxlength="100" required placeholder="Search or enter a font name">
            </label>
            <datalist id="guide-font-options"></datalist>
            <button type="button" class="btn btn-label-secondary mb-2" data-device>Load device fonts</button>
            <p class="small text-muted mb-3" role="status" data-status></p>
            <div class="d-flex justify-content-end gap-2">
                <button type="button" class="btn btn-label-secondary" data-cancel>Cancel</button>
                <button type="button" class="btn btn-primary" data-apply>Apply</button>
            </div>`;
        const input = dialog.querySelector('input');
        const list = dialog.querySelector('datalist');
        const device = dialog.querySelector('[data-device]');
        const status = dialog.querySelector('[data-status]');
        const fill = fonts => {
            const options = [...new Set(fonts.filter(name => validFontName.test(name)))].sort((a, b) => a.localeCompare(b));
            list.replaceChildren(...options.map(name => {
                const option = document.createElement('option');
                option.value = name;
                return option;
            }));
        };
        fill(fontFamilies);
        device.hidden = typeof window.queryLocalFonts !== 'function';
        device.addEventListener('click', async () => {
            device.disabled = true;
            try {
                const fonts = await window.queryLocalFonts();
                fill([...fontFamilies, ...fonts.map(font => font.family)]);
                status.textContent = 'Device fonts are available in the font family field.';
            } catch {
                status.textContent = 'Device fonts could not be loaded. You can enter a font name.';
            } finally {
                device.disabled = false;
            }
        });
        input.addEventListener('input', () => input.setCustomValidity(''));
        dialog.addEventListener('close', () => dialog.remove(), { once: true });
        dialog.querySelector('[data-cancel]').addEventListener('click', () => dialog.close());
        dialog.querySelector('[data-apply]').addEventListener('click', () => {
            const name = input.value.trim();
            input.setCustomValidity(validFontName.test(name) ? '' : 'Enter a valid font family name.');
            if (!input.reportValidity()) return;
            editor.execute('fontFamily', { value: '"' + name + '", "ERP Almarai", Arial, sans-serif' });
            dialog.close();
            editor.editing.view.focus();
        });
        editor.config.get('ui.overlayContainer').append(dialog);
        dialog.showModal();
        input.focus();
    }

    async function initialize(field, onContentChange) {
        if (editors.has(field) || pending.has(field) || field.closest('fieldset[disabled]')) return;
        pending.add(field);
        field.parentElement.querySelector('[data-guide-editor-status]')?.remove();
        const status = document.createElement('p');
        status.className = 'small text-muted mt-1 mb-0';
        status.dataset.guideEditorStatus = '';
        status.setAttribute('role', 'status');
        status.textContent = 'جارٍ تحميل محرر التنسيق…';
        field.after(status);
        const readOnly = field.readOnly;
        field.readOnly = true;
        const container = document.createElement('div');
        let editor;
        try {
            await prepare();
            if (!window.CKEDITOR || !window.DOMPurify?.isSupported || typeof window.guideOfficePaste !== 'function' ||
                typeof window.guideParagraphTools !== 'function') {
                throw new Error('A guide editor dependency did not initialize.');
            }
            if (field.closest('fieldset[disabled]')) {
                status.remove();
                return;
            }
            const {
                ClassicEditor, Essentials, Paragraph, Heading, Bold, Italic, Underline, Strikethrough,
                Subscript, Superscript, Code, CodeBlock, Font, Highlight, Alignment, Indent, IndentBlock,
                List, ListProperties, TodoList, BlockQuote, HorizontalLine, Link, AutoLink, Bookmark,
                Image, ImageInsertViaUrl, ImageUpload, ImageToolbar, ImageCaption, ImageStyle, ImageTextAlternative, LinkImage, AutoImage, ImageResize,
                Table, TableToolbar, TableCaption, TableProperties, TableCellProperties, TableColumnResize, TableLayout,
                PasteFromOffice, Autoformat, TextTransformation, GeneralHtmlSupport, FindAndReplace, RemoveFormat,
                ShowBlocks, SourceEditing, Fullscreen, Emoji, Style, TextPartLanguage, PageBreak, WordCount,
                SpecialCharacters, SpecialCharactersEssentials
            } = window.CKEDITOR;
            container.className = 'guide-ckeditor';
            const host = document.createElement('div');
            const count = document.createElement('div');
            count.className = 'guide-word-count small text-muted';
            const pasteStatus = document.createElement('p');
            pasteStatus.className = 'guide-paste-status small text-warning mb-0';
            pasteStatus.setAttribute('role', 'status');
            pasteStatus.dir = 'rtl';
            container.append(host, count, pasteStatus);
            status.before(container);
            const original = field.value;
            const compactToolbar = field.hasAttribute('data-compact-toolbar') && field.parentElement.clientWidth < 660;
            editor = await ClassicEditor.create({
                attachTo: host,
                licenseKey: 'GPL',
                ui: { overlayContainer: field.closest('.offcanvas') || document.body },
                menuBar: { isVisible: true },
                guideOfficePaste: { reportMissingImages: missing => {
                    pasteStatus.textContent = missing
                        ? 'لم يرسل Word بيانات بعض الصور. أضف الصور الناقصة من زر رفع الصورة قبل الحفظ.'
                        : '';
                } },
                root: { initialData: cleanHtml(original).innerHTML, label: field.labels?.[0]?.textContent.trim() || field.id },
                plugins: [
                    Essentials, Paragraph, Heading, Bold, Italic, Underline, Strikethrough,
                    Subscript, Superscript, Code, CodeBlock, Font, Highlight, Alignment, Indent, IndentBlock,
                    List, ListProperties, TodoList, BlockQuote, HorizontalLine, Link, AutoLink, Bookmark,
                    Image, ImageInsertViaUrl, ImageUpload, ImageToolbar, ImageCaption, ImageStyle, ImageTextAlternative, LinkImage, AutoImage, ImageResize,
                    Table, TableToolbar, TableCaption, TableProperties, TableCellProperties, TableColumnResize, TableLayout,
                    PasteFromOffice, Autoformat, TextTransformation, GeneralHtmlSupport, FindAndReplace, RemoveFormat,
                    ShowBlocks, SourceEditing, Fullscreen, Emoji, Style, TextPartLanguage, PageBreak, WordCount,
                    SpecialCharacters, SpecialCharactersEssentials, guideTableButtons, classicFontDropdowns,
                    window.guideOfficePaste, window.guideParagraphTools, guideImageUpload
                ],
                toolbar: {
                    shouldNotGroupWhenFull: !compactToolbar,
                    items: [
                        'sourceEditing', '|', 'undo', 'redo', 'guideFormatPainter', 'findAndReplace', 'selectAll',
                        '|', 'link', 'bookmark', 'uploadImage', 'insertImageViaUrl', 'insertTable', 'guideTableBorders', 'insertTableLayout',
                        'horizontalLine', 'pageBreak', 'specialCharacters', 'emoji', 'codeBlock',
                        '|', 'fullscreen', 'accessibilityHelp',
                        '-',
                        'bold', 'italic', 'underline', 'strikethrough', 'subscript', 'superscript', 'code', 'removeFormat',
                        '|', 'numberedList', 'bulletedList', 'todoList', 'outdent', 'indent', 'blockQuote',
                        '|', 'alignment:left', 'alignment:center', 'alignment:right', 'alignment:justify',
                        'guideLeftToRight', 'guideRightToLeft', 'guideLineSpacing',
                        '-',
                        'style', 'heading', 'guideFontFamily', 'guideFontSize',
                        '|', 'fontColor', 'fontBackgroundColor', 'highlight', '|', 'textPartLanguage', 'showBlocks'
                    ].filter(item => !compactToolbar || item !== '-')
                },
                heading: {
                    options: [
                        { model: 'paragraph', title: 'Paragraph', class: 'ck-heading_paragraph' },
                        ...[1, 2, 3, 4, 5, 6].map(level => ({
                            model: 'heading' + level, view: 'h' + level,
                            title: 'Heading ' + level, class: 'ck-heading_heading' + level
                        }))
                    ]
                },
                fontFamily: {
                    options: ['default', ...fontFamilies.map(name => name + ', "ERP Almarai", Arial, sans-serif')],
                    supportAllValues: true
                },
                fontSize: { options: [10, 12, 14, 'default', 16, 18, 20, 24, 28, 32, 40], supportAllValues: true },
                style: {
                    definitions: [
                        { name: 'Lead paragraph', element: 'p', classes: ['guide-lead'] },
                        { name: 'Note', element: 'p', classes: ['guide-callout'] }
                    ]
                },
                list: { properties: { styles: true, startIndex: true, reversed: true } },
                image: {
                    upload: { types: ['png', 'jpeg', 'gif', 'webp'] },
                    toolbar: ['imageStyle:inline', 'imageStyle:wrapText', 'imageStyle:breakText', 'imageStyle:side', '|',
                        'toggleImageCaption', 'imageTextAlternative', 'linkImage', 'resizeImage']
                },
                table: {
                    tableLayout: { preferredExternalTableType: 'content' },
                    contentToolbar: ['tableColumn', 'tableRow', 'mergeTableCells', 'tableProperties',
                        'tableCellProperties', 'toggleTableCaption', 'guideTableSummary']
                },
                emoji: { definitionsUrl: new URL(vendorPath + 'emoji-en.json', window.location.origin).href },
                language: {
                    ui: 'en',
                    content: field.dataset.guideRichText,
                    textPartLanguage: [
                        { title: 'Arabic', languageCode: 'ar', textDirection: 'rtl' },
                        { title: 'English', languageCode: 'en', textDirection: 'ltr' }
                    ]
                },
                link: { allowedProtocols: ['http', 'https', 'mailto'] },
                htmlSupport: {
                    allow: [
                        { name: 'table', attributes: ['cellspacing', 'cellpadding', 'summary', 'dir'],
                            styles: ['border-collapse', 'border-spacing', 'table-layout'] },
                        { name: /^(thead|tbody|tfoot|tr)$/, styles: ['background-color', 'height'] },
                        { name: /^(p|div|span|li|h[1-6])$/, attributes: ['dir', 'lang'],
                            styles: ['text-align', 'direction', 'margin-left', 'margin-right', 'margin-top', 'margin-bottom',
                                'margin-inline-start', 'margin-inline-end', 'line-height', 'text-indent'] },
                        { name: /^(table|td|th)$/, styles: ['font-family', 'font-size', 'font-weight', 'font-style', 'color', 'line-height'] },
                        { name: 'img', attributes: ['width', 'height'], styles: ['width', 'height'] }
                    ]
                }
            });
            editor.editing.view.change(writer => writer.addClass('guide-rich-content', editor.editing.view.document.getRoot()));
            if (field.value !== original) loadEditorContent(editor, field.value);
            else modelBaselines.set(editor, { html: original, normalized: editor.getData() });
            count.append(editor.plugins.get('WordCount').wordCountContainer);
            const wasFocused = document.activeElement === field;
            field.classList.add('d-none');
            editors.set(field, editor);
            if (!field.isConnected) {
                editors.delete(field);
                await editor.destroy();
                return;
            }
            if (typeof onContentChange === 'function') {
                editor.model.document.on('change:data', () => {
                    if (field.isConnected) onContentChange();
                });
            }
            if (lockedFields.has(field)) editor.enableReadOnlyMode('content-save');
            status.remove();
            if (wasFocused) editor.editing.view.focus();
        } catch (error) {
            container.remove();
            if (editor) await editor.destroy().catch(() => {});
            status.classList.replace('text-muted', 'text-danger');
            status.textContent = 'تعذّر تحميل محرر التنسيق. أعد فتح النموذج للمحاولة مرة أخرى.';
            console.error('Guide editor initialization failed.', error);
        } finally {
            field.readOnly = readOnly;
            pending.delete(field);
        }
    }

    return {
        prepare,
        initialize,
        release(field) {
            const editor = editors.get(field);
            if (editor) {
                editors.delete(field);
                editor.destroy().catch(() => {});
            }
        },
        setReadOnly(field, locked) {
            const editor = editors.get(field);
            if (locked) {
                lockedFields.add(field);
                editor?.enableReadOnlyMode('content-save');
            } else {
                lockedFields.delete(field);
                editor?.disableReadOnlyMode('content-save');
            }
        },
        load(field, html) {
            const editor = editors.get(field);
            field.value = html;
            if (editor) {
                loadEditorContent(editor, html);
                field.parentElement.querySelector('.guide-paste-status').textContent = '';
            }
        },
        hasChanges(container) {
            return Array.from(container.querySelectorAll('textarea')).some(field => {
                const editor = editors.get(field);
                return editor && editor.getData() !== modelBaselines.get(editor).normalized;
            });
        },
        hasContent(field) {
            const editor = editors.get(field);
            if (!window.DOMPurify?.isSupported) return Boolean(field.value.trim());
            const content = cleanHtml(editor ? editor.getData() : field.value).content;
            return Boolean(content.textContent.trim() || content.querySelector('img[src]'));
        },
        hasPendingImages(field) {
            const editor = editors.get(field);
            return editor?.plugins.get('FileRepository').loaders.length > 0;
        },
        focus(field) {
            const editor = editors.get(field);
            if (editor?.focus) editor.focus();
            else if (editor) editor.editing.view.focus();
            else field.focus();
        },
        sync(field) {
            const editor = editors.get(field);
            if (!editor || field.disabled || field.closest('fieldset[disabled]')) return;
            const html = editor.getData();
            const baseline = modelBaselines.get(editor);
            field.value = html === baseline.normalized ? baseline.html : cleanHtml(html).innerHTML;
        }
    };
})();

