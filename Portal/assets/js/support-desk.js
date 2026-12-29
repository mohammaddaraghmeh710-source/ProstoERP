document.addEventListener('DOMContentLoaded', function () {
    function bindCatalog(scope, brandName, typeName, allowAll) {
        if (!scope) return;
        var brand = scope.querySelector('select[name=' + brandName + ']');
        var type = scope.querySelector('select[name=' + typeName + ']');
        if (!brand || !type) return;
        function refreshTypes() {
            Array.from(type.options).forEach(function (option) {
                var available = option.value === '0' || (allowAll && brand.value === '0') || option.dataset.brand === brand.value;
                option.hidden = option.disabled = !available;
            });
            if (type.selectedOptions.length && type.selectedOptions[0].disabled) type.value = '0';
        }
        brand.addEventListener('change', refreshTypes);
        refreshTypes();
    }
    bindCatalog(document.querySelector('[data-support-catalog-filter]'), 'filterBrand', 'filterType', true);
    bindCatalog(document.querySelector('[data-support-catalog-editor]'), 'supportBrand', 'supportType', false);

    var remove = document.getElementById('catalogDelete');
    if (remove) {
        var key = document.querySelector('input[name=supportDeleteID]');
        var confirm = remove.querySelector('[data-catalog-confirm]');
        remove.addEventListener('show.bs.modal', function(event) {
            var trigger = event.relatedTarget;
            if (!trigger || !trigger.dataset.catalogId) { event.preventDefault(); return; }
            key.value = trigger.dataset.catalogId;
            remove.querySelector('[data-catalog-name]').textContent = trigger.dataset.catalogTitle;
            confirm.disabled = false;
        });
        remove.addEventListener('hidden.bs.modal', function() { key.value='0'; confirm.disabled=true; });
    }
    var editor = document.querySelector('[data-support-editor]');
    if (editor && window.bootstrap && window.bootstrap.Offcanvas) {
        editor.addEventListener('shown.bs.offcanvas', function () {
            var focus = editor.querySelector('[data-support-editor-error], input:not([type=hidden]), textarea');
            if (focus) focus.focus();
        }, { once: true });
        editor.addEventListener('hidden.bs.offcanvas', function () {
            window.location.replace(editor.dataset.returnUrl);
        }, { once: true });
        window.bootstrap.Offcanvas.getOrCreateInstance(editor).show();
    }

    var form = document.querySelector('[data-support-request]');
    if (!form) return;
    var brand = form.querySelector('[name=supportBrand]');
    var branch = form.querySelector('[name=supportBranch]');
    var type = form.querySelector('[name=supportType]');
    var topic = form.querySelector('[name=supportTopic]');
    function filter(select, matches) {
        if (!select) return;
        Array.from(select.options).forEach(function (option) {
            option.hidden = option.disabled = option.value !== '0' && !matches(option);
        });
        if (select.selectedOptions.length && select.selectedOptions[0].disabled) select.value = '0';
    }
    function refresh() {
        filter(branch, function (option) { return option.dataset.brand === brand.value; });
        filter(type, function (option) { return option.dataset.brand === brand.value; });
        filter(topic, function (option) { return option.dataset.brand === brand.value && option.dataset.type === type.value; });
    }
    brand.addEventListener('change', refresh);
    type.addEventListener('change', refresh);
    refresh();
});
