'use strict';

document.querySelectorAll('[data-guide-wizard]').forEach(wizard => {
    const panel = wizard.closest('.offcanvas');
    const data = wizard.querySelector('[data-guide-data]');
    const levels = wizard.querySelector('[data-guide-levels]');
    const next = wizard.querySelector('[data-guide-next]');
    const back = wizard.querySelector('[data-guide-back]');
    const save = wizard.querySelector('input[type="submit"]');
    const progress = wizard.querySelector('[data-guide-progress]');
    const error = wizard.querySelector('[data-guide-error]');
    const checks = [...levels.querySelectorAll('input[type="checkbox"]')];
    const guideMode = panel.querySelector('#guideCreateMode');
    const contentMode = wizard.querySelector('[data-guide-content-mode]');
    const initialContent = wizard.querySelector('[data-guide-initial-content]');
    const editorFields = [...wizard.querySelectorAll('[data-guide-rich-text]')];
    const editorObserver = new IntersectionObserver(entries => {
        for (const entry of entries) {
            if (!entry.isIntersecting) continue;
            editorObserver.unobserve(entry.target);
            window.guideEditor.initialize(entry.target);
        }
    }, { root: panel.querySelector('.offcanvas-body'), rootMargin: '120px 0px' });
    let creating = wizard.dataset.guideWizard === 'true';
    let selecting = false;
    let saving = false;
    let editorActivation = 0;

    async function initializeEditors() {
        const activation = ++editorActivation;
        editorObserver.disconnect();
        const [first, ...remaining] = editorFields.filter(field => !field.closest('[hidden], fieldset[disabled]'));
        if (!first) return;
        await window.guideEditor.initialize(first);
        if (activation !== editorActivation) return;
        for (const field of remaining) editorObserver.observe(field);
    }

    panel.addEventListener('show.bs.offcanvas', initializeEditors);
    panel.addEventListener('hide.bs.offcanvas', () => {
        editorActivation++;
        editorObserver.disconnect();
    });
    wizard.addEventListener('focusin', event => {
        if (editorFields.includes(event.target)) window.guideEditor.initialize(event.target);
    });

    function update() {
        if (contentMode) {
            const showMode = creating && guideMode.value === 'guide';
            contentMode.hidden = !showMode;
            contentMode.disabled = !showMode;
            const showContent = showMode && contentMode.querySelector('[value="content"]').checked;
            panel.classList.toggle('guide-content-editor', showContent);
            initialContent.hidden = !showContent;
            initialContent.disabled = !showContent;
        }
        data.hidden = selecting;
        levels.hidden = !selecting;
        next.hidden = !creating || selecting;
        back.hidden = !selecting;
        save.hidden = creating && !selecting;
        save.disabled = creating && (!selecting || !checks.some(check => check.checked));
        progress.hidden = !creating;
        progress.textContent = selecting ? 'الخطوة ٢ من ٢ · المستويات' : 'الخطوة ١ من ٢ · البيانات';
        error.hidden = true;
    }

    function advance() {
        const fields = [...data.querySelectorAll('input[type="text"], input[type="number"], select')];
        const invalid = fields.find(field => !field.value.trim() || !field.validity.valid);
        const details = data.querySelector('#detailsAr, [data-guide-initial-content]:not([disabled]) [data-guide-required-details]');
        if (invalid || (details && !window.guideEditor.hasContent(details))) {
            error.textContent = 'أكمل الحقول المطلوبة وأدخل ترتيبًا صحيحًا للمتابعة.';
            error.hidden = false;
            if (invalid) invalid.focus();
            else window.guideEditor.focus(details);
            return;
        }
        selecting = true;
        update();
        (checks[0] || levels.querySelector('a'))?.focus();
    }

    next.addEventListener('click', advance);
    back.addEventListener('click', () => {
        selecting = false;
        update();
        next.focus();
    });
    contentMode?.addEventListener('change', () => {
        update();
        initializeEditors();
    });
    levels.addEventListener('change', update);
    panel.addEventListener('guide-wizard-mode', event => {
        creating = event.detail;
        if (contentMode && creating) {
            contentMode.querySelector('[value="sections"]').checked = true;
            initialContent.querySelectorAll('textarea, input[type="file"]').forEach(field => {
                window.guideEditor.load(field, '');
            });
        }
        selecting = false;
        checks.forEach(check => { check.checked = false; });
        update();
    });
    wizard.addEventListener('keydown', event => {
        if (creating && !selecting && event.key === 'Enter' &&
            event.target.matches('input:not([type="file"])') && !event.target.closest('.guide-ckeditor')) {
            event.preventDefault();
            advance();
        }
    });
    save.form.addEventListener('submit', event => {
        if (!panel.classList.contains('show')) return;
        if (event.submitter === save) {
            if (editorFields.some(window.guideEditor.hasPendingImages)) {
                event.preventDefault();
                error.textContent = 'انتظر حتى يكتمل تجهيز الصور داخل المحتوى، ثم احفظ مجددًا.';
                error.hidden = false;
                return;
            }
            editorFields.forEach(window.guideEditor.sync);
        }
        if (!creating) return;
        if (event.submitter !== save || save.disabled || saving) {
            if (event.submitter === save || !event.submitter) event.preventDefault();
            return;
        }
        saving = true;
        save.setAttribute('aria-disabled', 'true');
        progress.textContent = 'جارٍ الحفظ…';
    }, true);
    window.addEventListener('pageshow', () => {
        saving = false;
        save.removeAttribute('aria-disabled');
        update();
    });
    update();
});
