document.querySelectorAll('[data-property-gallery]').forEach(gallery => {
    const main = gallery.querySelector('[data-gallery-main]');
    const image = gallery.querySelector('[data-gallery-image]');
    const current = gallery.querySelector('[data-gallery-current]');
    const thumbs = Array.from(gallery.querySelectorAll('[data-gallery-thumb]'));
    const prev = gallery.querySelector('[data-gallery-prev]');
    const next = gallery.querySelector('[data-gallery-next]');
    const open = gallery.querySelector('[data-gallery-open]');
    const galleryScope = gallery.parentElement || document;
    const lightbox = galleryScope.querySelector('[data-gallery-lightbox]');
    const lightboxImage = galleryScope.querySelector('[data-gallery-lightbox-image]');
    const closeLightbox = galleryScope.querySelector('[data-gallery-close]');
    const autoMs = Number(gallery.dataset.autoMs || 3000);
    let activeIndex = 0;
    let timer = null;

    function setActive(index) {
        if (!thumbs.length || !image) return;

        activeIndex = (index + thumbs.length) % thumbs.length;
        const selected = thumbs[activeIndex];
        const nextSrc = selected.dataset.src;

        if (!nextSrc || image.getAttribute('src') === nextSrc) {
            if (current) current.textContent = String(activeIndex + 1);
            return;
        }

        main?.classList.add('is-changing');
        window.setTimeout(() => {
            image.src = nextSrc;
            image.alt = selected.getAttribute('aria-label') || 'صورة العقار';
            if (lightboxImage) lightboxImage.src = nextSrc;
            if (current) current.textContent = String(activeIndex + 1);
            thumbs.forEach((thumb, thumbIndex) => {
                thumb.classList.toggle('is-active', thumbIndex === activeIndex);
            });
            main?.classList.remove('is-changing');
        }, 100);
    }

    function restartAuto() {
        if (timer) window.clearInterval(timer);
        if (thumbs.length <= 1) return;
        timer = window.setInterval(() => setActive(activeIndex + 1), autoMs);
    }

    thumbs.forEach((thumb, index) => {
        thumb.addEventListener('click', () => {
            setActive(index);
            restartAuto();
        });
    });

    prev?.addEventListener('click', () => {
        setActive(activeIndex - 1);
        restartAuto();
    });

    next?.addEventListener('click', () => {
        setActive(activeIndex + 1);
        restartAuto();
    });

    open?.addEventListener('click', () => {
        if (!lightbox || !image) return;
        if (lightboxImage) lightboxImage.src = image.src;
        lightbox.classList.add('is-open');
        lightbox.setAttribute('aria-hidden', 'false');
        if (timer) window.clearInterval(timer);
    });

    closeLightbox?.addEventListener('click', () => {
        lightbox?.classList.remove('is-open');
        lightbox?.setAttribute('aria-hidden', 'true');
        restartAuto();
    });

    lightbox?.addEventListener('click', event => {
        if (event.target === lightbox) {
            lightbox.classList.remove('is-open');
            lightbox.setAttribute('aria-hidden', 'true');
            restartAuto();
        }
    });

    gallery.addEventListener('mouseenter', () => {
        if (timer) window.clearInterval(timer);
    });

    gallery.addEventListener('mouseleave', restartAuto);

    restartAuto();
});

document.querySelectorAll('[data-video-load]').forEach(button => {
    button.addEventListener('click', function () {
        const wrapper = button.closest('[data-video-wrapper]');
        const video = wrapper.querySelector('[data-video-player]');
        const source = video.querySelector('source[data-src]');
        const cover = wrapper.querySelector('[data-video-cover]');
        const errorMessage = wrapper.querySelector('[data-video-error]');

        if (source && !source.src) {
            source.src = source.dataset.src;
            video.load();
        }

        video.hidden = false;
        cover.hidden = true;
        video.play().catch(() => {
            if (errorMessage) errorMessage.hidden = false;
        });

        video.addEventListener('error', () => {
            if (errorMessage) errorMessage.hidden = false;
        }, { once: true });
    });
});
