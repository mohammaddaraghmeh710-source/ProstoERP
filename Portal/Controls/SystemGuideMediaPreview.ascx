<%@ Control Language="VB" %>
<div class="modal fade" id="sectionMediaModal" tabindex="-1" aria-labelledby="sectionMediaTitle" aria-hidden="true">
    <div class="modal-dialog modal-dialog-centered modal-lg">
        <div class="modal-content">
            <div class="modal-header">
                <h2 class="modal-title h5" id="sectionMediaTitle">المرفقات</h2>
                <button type="button" class="btn-close text-reset" data-bs-dismiss="modal" aria-label="إغلاق"></button>
            </div>
            <div class="modal-body">
                <div id="sectionMediaChooser">
                    <label for="sectionMediaFile" class="form-label">المرفق</label>
                    <select id="sectionMediaFile" class="form-select mb-3"></select>
                </div>
                <div id="sectionImageCarousel" class="carousel d-none" tabindex="0" role="region" aria-label="معرض صور القسم">
                    <div id="sectionImageSlides" class="carousel-inner"></div>
                    <div id="sectionImageNavigation" class="d-flex align-items-center justify-content-between gap-2 mt-3">
                        <button type="button" class="btn btn-label-secondary" data-bs-target="#sectionImageCarousel" data-bs-slide="prev">السابق</button>
                        <span id="sectionImagePosition" class="text-muted small" aria-live="polite"></span>
                        <button type="button" class="btn btn-label-secondary" data-bs-target="#sectionImageCarousel" data-bs-slide="next">التالي</button>
                    </div>
                </div>
                <video id="sectionMediaVideo" class="w-100 d-none" style="max-height:65vh" controls playsinline preload="metadata"></video>
            </div>
            <div class="modal-footer">
                <a id="sectionMediaDownload" class="btn btn-label-primary">تنزيل</a>
                <button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">إغلاق</button>
            </div>
        </div>
    </div>
</div>
<script src="/assets/js/system-guide-preview.js?v=3"></script>
