(() => {
    const search = document.getElementById('supplies-search');
    if (!search) return;

    const filters = Array.from(document.querySelectorAll('[data-supply-filter]'));
    const categories = Array.from(document.querySelectorAll('[data-supply-category]'));
    const noResults = document.getElementById('supplies-no-results');
    let activeCategory = 'all';

    const normalize = value => (value || '')
        .toLocaleLowerCase('ar')
        .normalize('NFKD')
        .replace(/[\u064B-\u065F\u0670]/g, '')
        .trim();

    const applyFilters = () => {
        const query = normalize(search.value);
        let visibleCategories = 0;

        categories.forEach(category => {
            const categoryMatches = activeCategory === 'all'
                || category.dataset.supplyCategory === activeCategory;
            let visibleRows = 0;

            category.querySelectorAll('[data-supply-row]').forEach(row => {
                const rowMatches = !query || normalize(row.dataset.search).includes(query);
                const visible = categoryMatches && rowMatches;
                row.hidden = !visible;
                if (visible) visibleRows++;
            });

            category.hidden = visibleRows === 0;
            const count = category.querySelector('[data-category-count]');
            if (count) count.textContent = `${visibleRows} ${visibleRows === 1 ? 'صنف' : 'أصناف'}`;
            if (visibleRows > 0) visibleCategories++;
        });

        if (noResults) noResults.style.display = visibleCategories ? 'none' : 'block';
    };

    search.addEventListener('input', applyFilters);
    filters.forEach(button => {
        button.addEventListener('click', () => {
            activeCategory = button.dataset.supplyFilter;
            filters.forEach(filter => filter.classList.toggle('active', filter === button));
            applyFilters();
        });
    });
})();
