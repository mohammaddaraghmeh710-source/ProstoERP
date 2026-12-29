document.addEventListener('DOMContentLoaded', function () {
    const images = document.getElementById('sectionImages');
    if (images) {
        images.addEventListener('slide.bs.carousel', event => {
            const image = event.relatedTarget.querySelector('img[data-src]');
            if (image && !image.hasAttribute('src')) image.src = image.dataset.src;
        });
    }
    const videos = document.getElementById('sectionVideos');
    if (videos) {
        videos.addEventListener('slide.bs.carousel', () => {
            const active = videos.querySelector('.carousel-item.active video');
            if (active) active.pause();
        });
    }
    const search = document.getElementById('guideReaderSearch');
    if (!search) return;
    const empty = document.getElementById('guideReaderEmpty');
    const normalize = value => value.normalize('NFKC').toLowerCase()
        .replace(/[\u064b-\u065f\u0670\u0640]/g, '')
        .replace(/[أإآٱ]/g, 'ا').replace(/ى/g, 'ي').trim().replace(/\s+/g, ' ');
    const entries = Array.from(document.querySelectorAll('[data-reader-card]'), card => ({
        card,
        position: card.querySelector('[data-reader-position]'),
        names: Array.from(card.querySelectorAll('[data-reader-name]'), name => normalize(name.textContent))
    }));

    search.addEventListener('input', function () {
        const query = normalize(search.value);
        let matches = 0;
        entries.forEach(({ card, names, position }) => {
            const match = names.some(name => name.includes(query));
            card.classList.toggle('d-none', !match);
            if (match) {
                matches++;
                if (position) position.textContent = String(matches).padStart(2, '0');
            }
        });
        empty.classList.toggle('d-none', matches > 0);
    });
    search.addEventListener('keydown', function (event) {
        if (event.key === 'Enter') event.preventDefault();
    });
});

document.addEventListener('DOMContentLoaded', function () {
    const query = new URLSearchParams(location.search).get('highlight');
    if (!query || query.length > 150) return;

    const normalize = text => text.normalize().toLowerCase()
        .replace(/[\u064b-\u065f\u0670\u0640]/g, '')
        .replace(/[أإآٱ]/g, 'ا').replace(/ى/g, 'ي');
    const terms = [...new Set(normalize(query).trim().split(/\s+/))].filter(Boolean);
    if (!terms.length) return;
    const pattern = new RegExp(terms.sort((a, b) => b.length - a.length)
        .map(term => term.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('|'), 'g');
    const destination = document.getElementById('guideSearchDestination');
    if (destination && !new URLSearchParams(location.search).has('section')) {
        const title = document.createElement('h2');
        title.className = 'h5 mb-3';
        title.setAttribute('data-reader-name', '');
        title.textContent = destination.content.textContent.trim();
        document.querySelector('.guide-library-intro')?.after(title);
    }
    const selectors = '.guide-reader-section .card-header h2, .guide-reader-section .card-header small, ' +
        '.guide-reader-section .card-body > [lang], [data-reader-name]';
    for (const element of document.querySelectorAll(selectors)) {
        const walker = document.createTreeWalker(element, NodeFilter.SHOW_TEXT);
        const nodes = [];
        while (walker.nextNode()) nodes.push(walker.currentNode);
        for (const node of nodes) {
            if (node.parentElement.closest('script, style, mark')) continue;
            const text = node.data;
            let normalized = '';
            const starts = [], ends = [];
            let offset = 0;
            for (const character of text) {
                const part = normalize(character);
                for (let i = 0; i < part.length; i++) {
                    starts.push(offset);
                    ends.push(offset + character.length);
                }
                offset += character.length;
                if (!part && ends.length) ends[ends.length - 1] = offset;
                normalized += part;
            }
            const matches = [...normalized.matchAll(pattern)];
            if (!matches.length) continue;
            const result = document.createDocumentFragment();
            let cursor = 0;
            for (const match of matches) {
                const start = starts[match.index];
                const end = ends[match.index + match[0].length - 1];
                result.append(text.slice(cursor, start));
                const mark = document.createElement('mark');
                mark.className = 'guide-search-match';
                mark.textContent = text.slice(start, end);
                result.append(mark);
                cursor = end;
            }
            result.append(text.slice(cursor));
            node.replaceWith(result);
        }
    }
});
