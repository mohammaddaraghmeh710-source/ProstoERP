(function () {
    'use strict';
    const root = document.getElementById('guideNotes');
    if (!root) return;
    const modal = document.getElementById('guideNotesModal');
    const admin = root.dataset.guideNotesAdmin === 'true';
    const message = root.querySelector('[data-guide-notes-message]');
    const list = root.querySelector('[data-guide-notes-list]');
    const body = document.getElementById('guideNoteBody');
    const send = root.querySelector('[data-guide-notes-send]');
    let target, busy = false, requestId, generation = 0;

    function feedback(text, error = false) {
        message.className = text ? 'alert ' + (error ? 'alert-danger' : 'alert-success') : '';
        message.textContent = text;
    }
    function updateCounts(counts) {
        const values = new Map(counts.map(row => [row.Kind + ':' + row.TargetID, row.NoteCount]));
        document.querySelectorAll('[data-guide-note-count]').forEach(badge => {
            badge.textContent = values.get(badge.dataset.guideNoteCount) || 0;
        });
        document.dispatchEvent(new Event('guide-notes-updated'));
    }
    async function call(data) {
        const query = new URLSearchParams({ kind: target.kind, target: target.id });
        const url = root.dataset.guideNotesEndpoint + (root.dataset.guideNotesEndpoint.includes('?') ? '&' : '?') + query;
        const response = await fetch(url, {
            method: data ? 'POST' : 'GET', credentials: 'same-origin', cache: 'no-store',
            headers: data ? { 'Content-Type': 'application/x-www-form-urlencoded', 'X-Guide-Notes-Token': root.dataset.guideNotesToken } : {},
            body: data ? new URLSearchParams(data) : undefined
        });
        const result = await response.json();
        if (!response.ok || !result.ok) throw new Error(result.message || 'تعذر تنفيذ العملية. أعد المحاولة.');
        return result;
    }
    function render(rows) {
        list.replaceChildren();
        if (!rows.length) {
            const empty = document.createElement('p');
            empty.className = 'text-muted'; empty.textContent = 'لا توجد ملاحظات لهذا العنصر.'; list.append(empty);
        }
        rows.forEach(row => {
            const card = document.createElement('article'); card.className = 'border rounded p-3 mb-3';
            const title = document.createElement('strong'); title.textContent = row.AuthorName;
            const metadata = document.createElement('small'); metadata.className = 'd-block text-muted mb-2';
            metadata.textContent = (row.SourceKind === 'customer' ? 'عميل' : 'موظف') + ' · ' + new Date(row.CreatedUtc + (/Z$/.test(row.CreatedUtc) ? '' : 'Z')).toLocaleString('ar-JO');
            const text = document.createElement('p'); text.className = 'text-break mb-2'; text.style.whiteSpace = 'pre-wrap'; text.dir = 'auto'; text.textContent = row.Body;
            const actions = document.createElement('div'); actions.className = 'd-flex flex-wrap gap-2 align-items-center';
            if (Number(row.State) === 0) {
                const resolve = document.createElement('button'); resolve.type = 'button'; resolve.className = 'btn btn-sm btn-label-success';
                resolve.textContent = 'تمت المعالجة'; resolve.addEventListener('click', () => act(row.ID, 1)); actions.append(resolve);
            } else {
                const status = document.createElement('span'); status.className = 'badge bg-label-success'; status.textContent = 'تمت المعالجة'; actions.append(status);
            }
            const remove = document.createElement('button'); remove.type = 'button'; remove.className = 'btn btn-sm btn-label-danger';
            remove.textContent = 'حذف الملاحظة'; remove.addEventListener('click', () => act(row.ID, 2)); actions.append(remove);
            card.append(title, metadata, text, actions); list.append(card);
        });
    }
    async function act(id, state) {
        if (busy) return;
        busy = true;
        list.querySelectorAll('button').forEach(button => { button.disabled = true; });
        try {
            const result = await call({ id, state }); render(result.rows); updateCounts(result.counts);
            feedback(state === 1 ? 'تم وضع علامة «تمت المعالجة» على الملاحظة.' : 'تم حذف الملاحظة.');
        } catch (error) { feedback(error.message, true); }
        finally { busy = false; list.querySelectorAll('button').forEach(button => { button.disabled = false; }); }
    }
    async function open(button) {
        if (busy) return;
        target = { kind: button.dataset.noteKind, id: button.dataset.noteTarget };
        requestId = crypto.randomUUID();
        root.querySelector('[data-guide-notes-target]').textContent = button.dataset.noteTitle || (target.kind === 'category' ? 'ملاحظات التصنيف' : 'ملاحظات القسم');
        feedback(''); list.replaceChildren(); if (body) body.value = '';
        bootstrap.Modal.getOrCreateInstance(modal).show();
        if (!admin) return;
        const current = ++generation;
        message.textContent = 'جارٍ تحميل الملاحظات…';
        try { const result = await call(); if (current !== generation) return; feedback(''); render(result.rows); updateCounts(result.counts); }
        catch (error) { if (current === generation) feedback(error.message, true); }
    }
    document.addEventListener('click', event => {
        const button = event.target.closest('[data-guide-note]');
        if (!button) return;
        event.preventDefault(); event.stopPropagation(); open(button);
    });
    send?.addEventListener('click', async () => {
        if (busy) return;
        if (!body.value.trim()) { feedback('اكتب الملاحظة أولًا.', true); body.focus(); return; }
        busy = true; send.disabled = true;
        try { await call({ body: body.value, requestId }); body.value = ''; feedback('تم إرسال ملاحظتك إلى مدير النظام.'); requestId = crypto.randomUUID(); }
        catch (error) { feedback(error.message, true); }
        finally { busy = false; send.disabled = false; }
    });
    modal.addEventListener('hide.bs.modal', event => { if (busy) event.preventDefault(); else generation++; });
    modal.addEventListener('shown.bs.modal', () => { if (body) body.focus(); });
    if (admin) {
        const query = new URLSearchParams(location.search);
        const kind = query.get('notes'), id = query.get('noteTarget');
        if (kind && id) {
            const button = [...document.querySelectorAll('[data-guide-note]')].find(item => item.dataset.noteKind === kind && item.dataset.noteTarget === id);
            if (button) open(button);
        }
    }
}());
