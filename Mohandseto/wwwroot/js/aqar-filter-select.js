(function () {
    function closeAll(except) {
        document.querySelectorAll('[data-filter-select].open').forEach(function (select) {
            if (select !== except) {
                select.classList.remove('open');
            }
        });
    }

    window.toggleFilterSelect = function (toggle, event) {
        if (event) {
            event.stopPropagation();
            if (typeof event.stopImmediatePropagation === 'function') {
                event.stopImmediatePropagation();
            }
        }

        var select = toggle.closest('[data-filter-select]');
        if (!select) {
            return;
        }

        var shouldOpen = !select.classList.contains('open');
        closeAll(select);
        select.classList.toggle('open', shouldOpen);
    };

    window.selectFilterOption = function (option, event) {
        if (event) {
            event.stopPropagation();
            if (typeof event.stopImmediatePropagation === 'function') {
                event.stopImmediatePropagation();
            }
        }

        var select = option.closest('[data-filter-select]');
        var input = select ? select.querySelector('input[type="hidden"]') : null;
        var label = select ? select.querySelector('[data-filter-label]') : null;

        if (!select || !input || !label) {
            return;
        }

        input.value = option.getAttribute('data-value') || 'All';
        label.textContent = option.textContent.trim();
        select.querySelectorAll('[data-value]').forEach(function (item) {
            item.classList.remove('active');
        });
        option.classList.add('active');
        select.classList.remove('open');
    };

    function bindFilterSelects() {
        document.querySelectorAll('[data-filter-select]').forEach(function (select) {
            var toggle = select.querySelector('[data-filter-toggle]');
            var options = select.querySelectorAll('[data-value]');

            if (toggle && toggle.getAttribute('data-filter-bound') !== 'true') {
                toggle.setAttribute('data-filter-bound', 'true');
                toggle.addEventListener('click', function (event) {
                    window.toggleFilterSelect(toggle, event);
                });
            }

            options.forEach(function (option) {
                if (option.getAttribute('data-filter-bound') === 'true') {
                    return;
                }

                option.setAttribute('data-filter-bound', 'true');
                option.addEventListener('click', function (event) {
                    window.selectFilterOption(option, event);
                });
            });
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', bindFilterSelects);
    } else {
        bindFilterSelects();
    }

    document.addEventListener('click', function (event) {
        if (!event.target.closest('[data-filter-select]')) {
            closeAll();
        }
    });

    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') {
            closeAll();
        }
    });
})();
