'use strict';

window.guideOfficePaste = (() => {
    const pasteElements = 'p, div, span, font, b, strong, i, em, u, blockquote, pre, h1, h2, h3, h4, h5, h6, ul, ol, li, table, thead, tbody, tfoot, tr, td, th, col, img';
    const sides = ['top', 'right', 'bottom', 'left'];
    const wordMarkup = /Microsoft\s+Word|xmlns:w=["']urn:schemas-microsoft-com|class=["']?Mso|\bmso-[\w-]+\s*:/i;
    const supportedStyles = [
        'font-family', 'font-size', 'font-weight', 'font-style', 'color', 'background-color',
        'line-height', 'text-align', 'text-decoration', 'direction', 'vertical-align',
        'margin-top', 'margin-bottom', 'margin-left', 'margin-right', 'margin-inline-start', 'margin-inline-end',
        'text-indent', 'width', 'height',
        'border-collapse', 'border-spacing', 'table-layout',
        ...sides.flatMap(side => ['padding-' + side, 'border-' + side + '-width',
            'border-' + side + '-style', 'border-' + side + '-color'])
    ];

    function inlineWordStyles(root) {
        const css = [...root.querySelectorAll('style')].map(element => element.textContent).join('\n');
        if (!css || !window.CSSStyleSheet || css.length > 150000) return;
        // Parse in a detached sheet. No stylesheets or resources from the clipboard are attached to the page.
        const sheet = new CSSStyleSheet();
        sheet.replaceSync(css.replace(/@import\s+[^;]+;/gi, ''));
        const declarations = new Map();
        for (const rule of [...sheet.cssRules].slice(0, 600)) {
            if (!rule.selectorText || !rule.style) continue;
            const styles = supportedStyles
                .map(name => [name, rule.style.getPropertyValue(name)])
                .filter(([, value]) => value && !/\b(?:url|var|expression|image-set)\s*\(/i.test(value));
            if (!styles.length) continue;
            let matchingElements;
            try {
                matchingElements = root.querySelectorAll(rule.selectorText);
            } catch {
                continue;
            }
            for (const element of matchingElements) {
                if (!element.matches(pasteElements)) continue;
                const properties = declarations.get(element) || new Map();
                for (const [name, value] of styles) properties.set(name, value);
                declarations.set(element, properties);
            }
        }
        for (const [element, properties] of declarations) {
            const styles = [...properties].map(([name, value]) => name + ':' + value).join(';');
            // Keep the original inline declarations last, including Word's list metadata.
            element.setAttribute('style', styles + ';' + (element.getAttribute('style') || ''));
        }
    }

    function restoreBorder(element, fallback) {
        const inline = element.getAttribute('style') || '';
        const officeBorder = (name) => inline.match(new RegExp('(?:^|;)\\s*' + name + '\\s*:\\s*([^;]+)', 'i'))?.[1]
            ?.trim().replace(/\bwindowtext\b/gi, 'currentcolor');
        const borders = [];
        for (const side of sides) {
            const property = 'border-' + side;
            if (element.style.getPropertyValue(property + '-style')) continue;
            const style = document.createElement('span').style;
            style.border = officeBorder('mso-border-' + side + '-alt') || officeBorder('mso-border-alt') || '';
            const border = style.border || fallback;
            if (border) borders.push(property + ':' + border);
        }
        if (borders.length) element.setAttribute('style', inline + ';' + borders.join(';'));
    }

    function automaticCellTextColor(cell, canvas) {
        const background = cell.style.backgroundColor || cell.getAttribute('bgcolor');
        if (!background) return '';
        canvas.fillStyle = '#ffffff';
        canvas.fillStyle = background;
        const hex = /^#([0-9a-f]{6})$/i.exec(canvas.fillStyle)?.[1];
        if (!hex) return '';
        const [red, green, blue] = hex.match(/../g).map(channel => {
            const value = parseInt(channel, 16) / 255;
            return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
        });
        return red * 0.2126 + green * 0.7152 + blue * 0.0722 < 0.179 ? '#ffffff' : '';
    }

    function preserveWordTextColors(root, restoreAutomaticCellColors) {
        const inheritedColors = new WeakMap();
        const cellColors = new WeakMap();
        const css = document.createElement('span').style;
        const canvas = restoreAutomaticCellColors ? document.createElement('canvas').getContext('2d') : null;
        function textColor(element) {
            if (!element) return '';
            if (inheritedColors.has(element)) return inheritedColors.get(element);
            const wordColor = element.getAttribute('style')?.match(/(?:^|;)\s*mso-style-textfill-fill-color\s*:\s*([^;]+)/i)?.[1];
            const legacyColor = element.localName === 'font' ? element.getAttribute('color') : '';
            css.color = '';
            css.color = element.style?.color || legacyColor || '';
            if (wordColor) css.color = wordColor.trim();
            const explicit = css.color;
            const color = explicit && !/^(?:inherit|initial|unset|revert(?:-layer)?|currentcolor|var\()/i.test(explicit)
                ? explicit : textColor(element.parentElement);
            inheritedColors.set(element, color);
            return color;
        }

        // Preserve the effective Word color as editable text formatting, including colors inherited from table cells.
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
        const runs = [];
        for (let node = walker.nextNode(); node; node = walker.nextNode()) {
            const parent = node.parentElement;
            if (!parent || parent.closest('script, style, [style*="mso-list:ignore" i]') || !/\S/.test(node.data)) continue;
            let color = textColor(parent);
            if (!color && canvas) {
                // Word can omit Automatic text color from clipboard HTML, even when it displays white on a dark cell.
                const cell = parent.closest('td, th');
                if (cell) {
                    if (!cellColors.has(cell)) cellColors.set(cell, automaticCellTextColor(cell, canvas));
                    color = cellColors.get(cell);
                }
            }
            if (color && !(parent.localName === 'span' && parent.style.color === color)) runs.push([node, color]);
        }
        for (const [node, color] of runs) {
            const span = document.createElement('span');
            span.style.color = color;
            node.replaceWith(span);
            span.append(node);
        }
    }

    function prepareWordHtml(html) {
        const template = document.createElement('template');
        template.innerHTML = html;
        const root = template.content;
        inlineWordStyles(root);
        for (const element of root.querySelectorAll('table[bgcolor], tr[bgcolor], th[bgcolor], td[bgcolor]')) {
            if (element.style.backgroundColor) continue;
            const style = document.createElement('span').style;
            style.backgroundColor = element.getAttribute('bgcolor');
            if (style.backgroundColor) {
                element.setAttribute('style', (element.getAttribute('style') || '') + ';background-color:' + style.backgroundColor);
            }
        }
        for (const element of root.querySelectorAll('[style*="mso-bidi-font-family" i]')) {
            if (element.style.fontFamily) continue;
            const family = element.getAttribute('style').match(/(?:^|;)\s*mso-bidi-font-family\s*:\s*([^;]+)/i)?.[1]?.trim();
            if (family) {
                const style = document.createElement('span').style;
                style.fontFamily = family;
                if (style.fontFamily) element.setAttribute('style', element.getAttribute('style') + ';font-family:' + style.fontFamily);
            }
        }
        for (const table of root.querySelectorAll('table')) {
            const border = Number(table.getAttribute('border'));
            const grid = /(?:^|\s)MsoTableGrid(?:\s|$)/i.test(table.className);
            const fallback = border > 0 && border <= 100 ? border + 'px solid #333333' : grid ? '1px solid #333333' : '';
            restoreBorder(table, fallback);
            for (const row of table.rows) {
                for (const cell of row.cells) restoreBorder(cell, fallback);
            }
            const width = table.getAttribute('width')?.trim();
            const officeWidth = Number(table.getAttribute('style')?.match(/(?:^|;)\s*mso-width-percent\s*:\s*(\d{1,5})\s*(?:;|$)/i)?.[1]);
            // Keep relative Word widths relative when the clipboard also contains a calculated page width.
            if (!table.style.width.endsWith('%')) {
                const percentage = /^\d+(?:\.\d+)?%$/.test(width) ? width :
                    officeWidth > 0 && officeWidth <= 10000 ? officeWidth / 10 + '%' : '';
                if (percentage) table.setAttribute('style', (table.getAttribute('style') || '') + ';width:' + percentage);
                else if ((!table.style.width || table.style.width === '0px') && /^[1-9]\d*$/.test(width || '')) {
                    table.style.width = width + 'px';
                }
            }
        }
        preserveWordTextColors(root, true);
        return template.innerHTML;
    }

    function GuideOfficePaste(editor) {
        editor.editing.view.document.on('clipboardInput', (_, data) => {
            if (data.method !== 'paste' || typeof data.content !== 'string' || !data.content) return;
            const original = data.dataTransfer.getData('text/html');
            if (!wordMarkup.test(original)) return;
            data.content = prepareWordHtml(data.content);
        });
        // CKEditor resolves Word's RTF image data in its high priority Office normalizer.
        // At this point only remove images whose bytes the clipboard did not provide.
        editor.plugins.get('ClipboardPipeline').on('inputTransformation', (_, data) => {
            if (data.method !== 'paste' || !wordMarkup.test(data.dataTransfer.getData('text/html'))) return;
            const writer = new window.CKEDITOR.ViewUpcastWriter(data.content.document);
            const missingImages = [];
            for (const image of writer.createRangeIn(data.content).getItems()) {
                if (!image.is('element', 'img')) continue;
                const source = image.getAttribute('src') || '';
                if (!source || /^(?:file|cid|blob):/i.test(source) ||
                    (/^data:/i.test(source) && !/^data:image\/(?:png|jpeg|gif|webp);base64,/i.test(source))) {
                    missingImages.push(image);
                }
            }
            for (const image of missingImages) writer.remove(image);
            editor.config.get('guideOfficePaste.reportMissingImages')?.(missingImages.length > 0);
        });
    }

    return GuideOfficePaste;
})();
