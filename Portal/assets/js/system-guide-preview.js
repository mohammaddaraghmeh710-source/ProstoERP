document.addEventListener('DOMContentLoaded', function () {
    const mediaModal = document.getElementById('sectionMediaModal');
    const chooserGroup = document.getElementById('sectionMediaChooser');
    const chooser = document.getElementById('sectionMediaFile');
    const carousel = document.getElementById('sectionImageCarousel');
    const slides = document.getElementById('sectionImageSlides');
    const navigation = document.getElementById('sectionImageNavigation');
    const position = document.getElementById('sectionImagePosition');
    const video = document.getElementById('sectionMediaVideo');
    const download = document.getElementById('sectionMediaDownload');

    function previewUrl(href) {
        const url = new URL(href, location.href);
        if (url.protocol !== 'blob:') url.searchParams.set('preview', '1');
        return url.href;
    }

    function resetMedia() {
        slides.replaceChildren();
        video.pause();
        video.removeAttribute('src');
        video.load();
        carousel.classList.add('d-none');
        video.classList.add('d-none');
        download.removeAttribute('href');
        download.removeAttribute('download');
    }

    function setDownload(href, name) {
        download.href = href;
        if (href.startsWith('blob:')) download.download = name;
        else download.removeAttribute('download');
    }

    function showVideo() {
        const file = chooser.options[chooser.selectedIndex];
        if (!file) return;
        video.src = previewUrl(file.value);
        setDownload(file.value, file.textContent);
        video.classList.remove('d-none');
    }

    function showImage(slide, index) {
        const image = slide.querySelector('img');
        if (!image.hasAttribute('src')) image.src = previewUrl(slide.dataset.download);
        setDownload(slide.dataset.download, image.alt);
        position.textContent = (index + 1) + ' من ' + slides.children.length;
    }

    function openImages(links) {
        slides.replaceChildren(...links.map(function (link, index) {
            const slide = document.createElement('div');
            slide.className = index === 0 ? 'carousel-item active' : 'carousel-item';
            slide.dataset.download = link.href;
            const image = document.createElement('img');
            image.className = 'img-fluid d-block mx-auto';
            image.style.maxHeight = '65vh';
            image.alt = link.textContent.trim();
            slide.appendChild(image);
            return slide;
        }));
        navigation.classList.toggle('d-none', links.length < 2);
        carousel.classList.remove('d-none');
        showImage(slides.firstElementChild, 0);
        bootstrap.Carousel.getOrCreateInstance(carousel, { interval: false, touch: true });
    }

    mediaModal.addEventListener('show.bs.modal', function (event) {
        const button = event.relatedTarget;
        if (!button) return;
        const links = button.matches('[data-editor-preview], [data-gallery-preview]') ? [button] :
            Array.from(button.parentElement.querySelectorAll('[data-section-media] a'));
        if (!links.length) {
            event.preventDefault();
            return;
        }
        resetMedia();
        const isImage = button.dataset.mediaKind === 'image';
        chooserGroup.classList.toggle('d-none', isImage);
        document.getElementById('sectionMediaTitle').textContent = isImage ? 'الصور' : 'الفيديوهات';
        if (isImage) {
            openImages(links);
        } else {
            chooser.replaceChildren(...links.map(link => new Option(link.textContent.trim(), link.href)));
            showVideo();
        }
    });
    carousel.addEventListener('slide.bs.carousel', event => showImage(event.relatedTarget, event.to));
    mediaModal.addEventListener('shown.bs.modal', function () {
        if (!carousel.classList.contains('d-none')) carousel.focus();
    });
    chooser.addEventListener('change', showVideo);
    mediaModal.addEventListener('hidden.bs.modal', resetMedia);

    document.querySelectorAll('.offcanvas').forEach(panel => {
        panel.addEventListener('click', function (event) {
            const link = event.target.closest('[data-editor-preview]');
            if (!link || !window.bootstrap) return;
            event.preventDefault();
            const editor = bootstrap.Offcanvas.getOrCreateInstance(panel);
            panel.addEventListener('hidden.bs.offcanvas', function () {
                mediaModal.addEventListener('hidden.bs.modal', function () {
                    panel.addEventListener('shown.bs.offcanvas', () => link.focus(), { once: true });
                    editor.show();
                }, { once: true });
                bootstrap.Modal.getOrCreateInstance(mediaModal).show(link);
            }, { once: true });
            editor.hide();
        });
        panel.querySelectorAll('[data-pending-list]').forEach(function (input) {
            const list = document.getElementById(input.dataset.pendingList);
            const pending = Array.from(input.files);
            let previewUrls = [];

            function syncFiles() {
                const transfer = new DataTransfer();
                pending.forEach(file => transfer.items.add(file));
                input.files = transfer.files;
                showPendingFiles();
            }

            function showPendingFiles() {
                previewUrls.forEach(url => URL.revokeObjectURL(url));
                previewUrls = [];
                list.replaceChildren(...pending.map(function (file, index) {
                    const row = document.createElement('div');
                    row.className = 'list-group-item d-flex flex-wrap align-items-center gap-2';
                    const preview = document.createElement('a');
                    preview.className = 'd-flex align-items-center gap-2 text-break';
                    const url = URL.createObjectURL(file);
                    previewUrls.push(url);
                    preview.href = url;
                    preview.setAttribute('data-editor-preview', '');
                    preview.dataset.mediaKind = input.dataset.fileKind;
                    if (input.dataset.fileKind === 'image' && /^image\/(jpeg|png)$/.test(file.type)) {
                        const thumbnail = document.createElement('img');
                        thumbnail.src = url;
                        thumbnail.alt = '';
                        thumbnail.width = 48;
                        thumbnail.height = 36;
                        thumbnail.className = 'rounded flex-shrink-0';
                        thumbnail.style.objectFit = 'cover';
                        preview.appendChild(thumbnail);
                    } else {
                        const icon = document.createElement('i');
                        icon.className = input.dataset.fileKind === 'video' ? 'bx bx-video fs-5' : 'bx bx-image fs-5';
                        icon.setAttribute('aria-hidden', 'true');
                        preview.appendChild(icon);
                    }
                    const name = document.createElement('span');
                    name.className = 'text-break';
                    name.dir = 'auto';
                    name.textContent = file.name;
                    preview.appendChild(name);
                    const badge = document.createElement('span');
                    badge.className = 'badge bg-label-secondary ms-auto';
                    badge.textContent = 'جديد';
                    const remove = document.createElement('button');
                    remove.type = 'button';
                    remove.className = 'btn btn-sm btn-icon type-row-action text-danger flex-shrink-0';
                    remove.title = 'إزالة الملف من القائمة';
                    remove.setAttribute('aria-label', 'إزالة ' + file.name);
                    const trash = document.createElement('i');
                    trash.className = 'bx bx-trash';
                    trash.setAttribute('aria-hidden', 'true');
                    remove.appendChild(trash);
                    remove.addEventListener('click', function () {
                        pending.splice(index, 1);
                        syncFiles();
                        input.focus();
                    });
                    const actions = document.createElement('div');
                    actions.className = 'type-flex align-items-center gap-1';
                    const moves = [-1, 1].map(function (offset) {
                        const move = document.createElement('button');
                        const target = index + offset;
                        const caption = offset < 0 ? 'نقل للأعلى' : 'نقل للأسفل';
                        move.type = 'button';
                        move.className = 'btn btn-sm btn-icon type-row-action text-secondary';
                        move.title = caption;
                        move.setAttribute('aria-label', caption + ': ' + file.name);
                        move.disabled = target < 0 || target >= pending.length;
                        const arrow = document.createElement('i');
                        arrow.className = offset < 0 ? 'bx bx-chevron-up' : 'bx bx-chevron-down';
                        arrow.setAttribute('aria-hidden', 'true');
                        move.appendChild(arrow);
                        move.addEventListener('click', function () {
                            if (move.disabled) return;
                            [pending[index], pending[target]] = [pending[target], pending[index]];
                            syncFiles();
                            const buttons = list.children[target].querySelectorAll('button:not([disabled])');
                            if (buttons.length) buttons[0].focus();
                        });
                        return move;
                    });
                    actions.append(...moves, remove);
                    row.append(preview, badge, actions);
                    return row;
                }));
            }

            panel.addEventListener('guide-wizard-mode', event => {
                if (event.detail !== true) return;
                pending.length = 0;
                syncFiles();
            });

            input.addEventListener('change', function () {
                pending.push(...input.files);
                syncFiles();
            });
            showPendingFiles();
        });
    });
});
