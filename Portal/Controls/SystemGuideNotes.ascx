<%@ Control Language="VB" Inherits="CRM.SystemGuideNotesPanel" %>
<div id="guideNotes" data-guide-notes-endpoint="<%: NotesEndpoint %>" data-guide-notes-token="<%: NotesToken %>" data-guide-notes-admin="<%: AdminMode.ToString().ToLowerInvariant() %>">
    <div class="modal fade" id="guideNotesModal" tabindex="-1" aria-labelledby="guideNotesTitle" aria-hidden="true" dir="rtl">
        <div class="modal-dialog modal-dialog-scrollable"><div class="modal-content">
            <div class="modal-header"><h2 class="modal-title h5" id="guideNotesTitle">الملاحظات</h2><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق"></button></div>
            <div class="modal-body">
                <p class="text-muted" data-guide-notes-target></p>
                <div role="status" aria-live="polite" data-guide-notes-message></div>
                <div data-guide-notes-list></div>
                <% If Not AdminMode Then %>
                <label for="guideNoteBody" class="form-label">ملاحظتك</label>
                <textarea id="guideNoteBody" class="form-control" rows="5" maxlength="2000" placeholder="اكتب ملاحظتك على هذا العنصر" dir="auto"></textarea>
                <small class="text-muted d-block mt-2">تُرسل الملاحظة إلى مدير النظام لمراجعتها.</small>
                <% End If %>
            </div>
            <div class="modal-footer"><% If Not AdminMode Then %><button type="button" class="btn btn-primary" data-guide-notes-send>إرسال الملاحظة</button><% End If %><button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">إغلاق</button></div>
        </div></div>
    </div>
</div>
<script src="/assets/js/system-guide-notes.js?v=1" defer></script>
