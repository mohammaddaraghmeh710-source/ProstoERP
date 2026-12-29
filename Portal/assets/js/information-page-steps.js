(function () {
    'use strict';

    function create(root, fields) {
        const next = root.querySelector('[data-info-next]');
        const back = root.querySelector('[data-info-back]');
        const save = root.querySelector('[data-info-save]');
        const progress = root.querySelector('[data-info-progress]');
        const error = root.querySelector('[data-info-error]');
        let step = 'data';
        // Keep the navigation in its own row outside the scrollable CKEditor area.
        const panel = next.closest('#contentEditor');
        if (panel) {
            const footer = next.parentElement;
            footer.classList.add('border-top', 'p-3', 'flex-shrink-0');
            panel.appendChild(footer);
        }

        function show(target, focus) {
            step = target;
            const permissions = step === 'permissions';
            root.querySelectorAll('[data-info-step]').forEach(section => {
                section.hidden = section.dataset.infoStep !== step;
            });
            next.hidden = permissions;
            back.hidden = save.hidden = !permissions;
            progress.textContent = permissions ? 'الخطوة 2 من 2 · صلاحيات الاطلاع' : 'الخطوة 1 من 2 · بيانات الصفحة';
            error.hidden = true;
            if (focus) {
                progress.focus();
                progress.scrollIntoView({ block: 'nearest' });
            }
        }

        function reject(field, message) {
            show('data', false);
            error.textContent = message;
            error.hidden = false;
            if (field.matches('[data-guide-rich-text]')) window.guideEditor.focus(field);
            else (field.nextElementSibling?.querySelector('.select2-selection') || field).focus();
            return false;
        }

        function validate() {
            if (!fields.brands.selectedOptions.length) return reject(fields.brands, 'اختر علامة تجارية واحدة على الأقل.');
            for (const key of ['titleAr', 'titleEn', 'summaryAr', 'summaryEn', 'order']) {
                const field = fields[key];
                if (!field.value.trim() || !field.checkValidity()) return reject(field, 'أكمل بيانات الصفحة المطلوبة بقيم صحيحة.');
            }
            for (const key of ['detailsAr', 'detailsEn']) {
                const field = fields[key];
                if (window.guideEditor.hasPendingImages(field)) return reject(field, 'انتظر حتى يكتمل تجهيز الصور قبل المتابعة.');
                if (!window.guideEditor.hasContent(field)) return reject(field, 'أدخل التفاصيل بالعربية والإنجليزية.');
            }
            if (fields.mode.value === 'scheduled') {
                if (!fields.start.value) return reject(fields.start, 'حدد بداية فترة العرض.');
                if (!fields.end.value || fields.end.value <= fields.start.value) {
                    return reject(fields.end, 'حدد نهاية عرض بعد تاريخ البداية.');
                }
            }
            return true;
        }

        next.addEventListener('click', () => { if (validate()) show('permissions', true); });
        back.addEventListener('click', () => show('data', true));
        show('data', false);
        return {
            reset() { show('data', false); },
            canSave() { return step === 'permissions' && validate(); }
        };
    }

    window.informationPageSteps = { create };
})();
