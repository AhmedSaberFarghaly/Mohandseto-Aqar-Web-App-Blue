(function () {
    function enhanceSelect(select) {
        if (!select || select.multiple || select.dataset.nativeSelect === 'true' || select.dataset.enhancedSelect === 'true') {
            return;
        }

        select.dataset.enhancedSelect = 'true';
        select.classList.add('mohandseto-native-select');

        var shell = document.createElement('div');
        shell.className = 'mohandseto-select';
        var dirParent = select.closest('[dir]');
        shell.setAttribute('dir', (dirParent && dirParent.getAttribute('dir')) || document.documentElement.getAttribute('dir') || 'rtl');

        var toggle = document.createElement('button');
        toggle.type = 'button';
        toggle.className = 'mohandseto-select-toggle';

        var label = document.createElement('span');
        label.className = 'mohandseto-select-label';

        var menu = document.createElement('div');
        menu.className = 'mohandseto-select-menu';

        function selectedOptionText() {
            var option = select.options[select.selectedIndex];
            return option ? option.text.trim() : 'اختر';
        }

        function renderOptions() {
            menu.innerHTML = '';
            Array.from(select.options).forEach(function (option) {
                var item = document.createElement('button');
                item.type = 'button';
                item.className = 'mohandseto-select-option';
                item.textContent = option.text;
                item.dataset.value = option.value;
                if (option.selected) item.classList.add('active');
                item.disabled = option.disabled;
                item.addEventListener('click', function (event) {
                    event.stopPropagation();
                    select.value = option.value;
                    select.dispatchEvent(new Event('change', { bubbles: true }));
                    label.textContent = selectedOptionText();
                    menu.querySelectorAll('.mohandseto-select-option').forEach(function (node) {
                        node.classList.remove('active');
                    });
                    item.classList.add('active');
                    shell.classList.remove('open');
                });
                menu.appendChild(item);
            });
        }

        label.textContent = selectedOptionText();
        toggle.appendChild(label);
        shell.appendChild(toggle);
        shell.appendChild(menu);
        select.insertAdjacentElement('afterend', shell);
        renderOptions();

        toggle.addEventListener('click', function (event) {
            event.stopPropagation();
            document.querySelectorAll('.mohandseto-select.open').forEach(function (node) {
                if (node !== shell) node.classList.remove('open');
            });
            shell.classList.toggle('open');
        });

        select.addEventListener('change', function () {
            label.textContent = selectedOptionText();
            renderOptions();
        });
    }

    function enhanceAllSelects() {
        document.querySelectorAll('select.form-control, select.form-select, .form-a select').forEach(enhanceSelect);
    }

    document.addEventListener('click', function (event) {
        if (!event.target.closest('.mohandseto-select')) {
            document.querySelectorAll('.mohandseto-select.open').forEach(function (node) {
                node.classList.remove('open');
            });
        }
    });

    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') {
            document.querySelectorAll('.mohandseto-select.open').forEach(function (node) {
                node.classList.remove('open');
            });
        }
    });

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', enhanceAllSelects);
    } else {
        enhanceAllSelects();
    }
})();
