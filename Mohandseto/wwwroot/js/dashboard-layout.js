(function () {
    var body = document.body;
    var toggle = document.getElementById('dashboardMenuToggle');
    var overlay = document.getElementById('dashboardOverlay');
    var sidebar = document.getElementById('dashboardSidebar');
    var navSearch = document.getElementById('dashboardNavSearch');
    var nav = document.getElementById('dashboardNav');

    function setNavigation(open) {
        body.classList.toggle('dash-nav-open', open);
        if (toggle) toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
    }

    if (toggle) {
        toggle.addEventListener('click', function () {
            setNavigation(!body.classList.contains('dash-nav-open'));
        });
    }

    if (overlay) {
        overlay.addEventListener('click', function () { setNavigation(false); });
    }

    if (sidebar) {
        sidebar.addEventListener('click', function (event) {
            if (window.innerWidth < 1200 && event.target.closest('a')) {
                setNavigation(false);
            }
        });
    }

    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') setNavigation(false);
    });

    if (navSearch && nav) {
        navSearch.addEventListener('input', function () {
            var query = navSearch.value.trim().toLocaleLowerCase('ar');
            nav.querySelectorAll('.dash-nav-link, .dash-nav-group').forEach(function (item) {
                var matches = !query || item.textContent.toLocaleLowerCase('ar').indexOf(query) !== -1;
                item.hidden = !matches;
                if (query && matches && item.tagName === 'DETAILS') item.open = true;
            });
            nav.querySelectorAll('.dash-nav-label').forEach(function (label) {
                label.hidden = !!query;
            });
        });
    }

    var bar = document.getElementById('global-loading-bar');
    if (!bar) return;

    var timer;
    var progress = 0;

    function startLoading() {
        clearInterval(timer);
        progress = Math.max(progress, 25);
        bar.classList.add('is-active');
        bar.style.width = progress + '%';
        timer = setInterval(function () {
            progress = Math.min(92, progress + Math.random() * 8);
            bar.style.width = progress + '%';
        }, 380);
    }

    function finishLoading() {
        clearInterval(timer);
        progress = 100;
        bar.style.width = '100%';
        window.setTimeout(function () {
            bar.classList.remove('is-active');
            bar.style.width = '0';
            progress = 0;
        }, 210);
    }

    window.mohandsetoLoading = { start: startLoading, done: finishLoading };

    document.addEventListener('submit', function (event) {
        if (event.target && event.target.matches('form')) startLoading();
    }, true);

    document.addEventListener('click', function (event) {
        var link = event.target.closest && event.target.closest('a[href]');
        if (!link) return;
        var href = link.getAttribute('href') || '';
        if (!href || href.charAt(0) === '#' || link.target === '_blank' || link.hasAttribute('download')) return;
        if (/^(javascript:|mailto:|tel:)/i.test(href)) return;
        startLoading();
    }, true);

    window.addEventListener('pageshow', finishLoading);
    window.addEventListener('load', finishLoading);
})();
