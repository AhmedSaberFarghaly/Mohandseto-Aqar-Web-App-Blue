// Navbar active state is rendered server-side from the current route.
// Dropdowns stay open while moving the pointer and also toggle reliably on click.
$(document).ready(function () {
    var $navDropdowns = $('.mhs-nav .nav-item.dropdown');
    var desktopBreakpoint = 992;

    function setDropdownOpen($dropdown, shouldOpen) {
        var closeTimer = $dropdown.data('mhs-close-timer');
        if (closeTimer) {
            window.clearTimeout(closeTimer);
            $dropdown.removeData('mhs-close-timer');
        }

        $dropdown.toggleClass('show', shouldOpen);
        $dropdown.children('.dropdown-menu').toggleClass('show', shouldOpen);
        $dropdown.children('.dropdown-toggle').attr('aria-expanded', shouldOpen ? 'true' : 'false');
    }

    function closeOtherDropdowns($current) {
        $navDropdowns.not($current).each(function () {
            setDropdownOpen($(this), false);
        });
    }

    $navDropdowns.children('.dropdown-toggle').on('click', function (event) {
        event.preventDefault();
        event.stopPropagation();

        var $dropdown = $(this).parent('.dropdown');
        var shouldOpen = !$dropdown.hasClass('show');
        closeOtherDropdowns($dropdown);
        setDropdownOpen($dropdown, shouldOpen);
    });

    $navDropdowns.on('mouseenter', function () {
        if (window.innerWidth < desktopBreakpoint) return;

        var $dropdown = $(this);
        closeOtherDropdowns($dropdown);
        setDropdownOpen($dropdown, true);
    });

    $navDropdowns.on('mouseleave', function () {
        if (window.innerWidth < desktopBreakpoint) return;

        var $dropdown = $(this);
        var closeTimer = window.setTimeout(function () {
            setDropdownOpen($dropdown, false);
        }, 220);
        $dropdown.data('mhs-close-timer', closeTimer);
    });

    $navDropdowns.on('keydown', function (event) {
        if (event.key !== 'Escape') return;

        setDropdownOpen($(this), false);
        $(this).children('.dropdown-toggle').trigger('focus');
    });

    $(document).on('click.mhsNavDropdown', function (event) {
        if ($(event.target).closest('.mhs-nav .nav-item.dropdown').length) return;

        $navDropdowns.each(function () {
            setDropdownOpen($(this), false);
        });
    });
});

(function () {
    var bar = document.getElementById('global-loading-bar');
    if (!bar) return;

    var timer;
    var progress = 0;

    function startLoading() {
        clearInterval(timer);
        progress = Math.max(progress, 28);
        bar.classList.add('is-active');
        bar.style.width = progress + '%';
        timer = setInterval(function () {
            progress = Math.min(92, progress + Math.random() * 9);
            bar.style.width = progress + '%';
        }, 420);
    }

    function finishLoading() {
        clearInterval(timer);
        progress = 100;
        bar.style.width = '100%';
        window.setTimeout(function () {
            bar.classList.remove('is-active');
            bar.style.width = '0';
            progress = 0;
        }, 220);
    }

    window.mohandsetoLoading = { start: startLoading, done: finishLoading };

    document.addEventListener('submit', function (event) {
        if (event.target && event.target.matches('form')) {
            startLoading();
        }
    }, true);

    document.addEventListener('click', function (event) {
        var link = event.target.closest && event.target.closest('a[href]');
        if (!link) return;

        var href = link.getAttribute('href') || '';
        if (!href || href.charAt(0) === '#' || link.target === '_blank' || link.hasAttribute('download')) return;
        if (/^(javascript:|mailto:|tel:|https:\/\/wa\.me)/i.test(href)) return;

        startLoading();
    }, true);

    window.addEventListener('pageshow', finishLoading);
    window.addEventListener('load', finishLoading);
})();
