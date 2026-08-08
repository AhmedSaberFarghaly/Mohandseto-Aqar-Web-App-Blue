(() => {
    // Each [data-table-filter] input hides rows in its target table (selector in the
    // attribute) whose data-filter-text does not contain the typed text. Rows read
    // their filter text from a data attribute rather than textContent because the
    // visible name lives inside an <input value="..."> for inline editing.
    document.querySelectorAll('[data-table-filter]').forEach((input) => {
        const rows = document.querySelectorAll(input.dataset.tableFilter);
        input.addEventListener('input', () => {
            const query = input.value.trim().toLocaleLowerCase('ar');
            rows.forEach((row) => {
                const text = (row.dataset.filterText || '').toLocaleLowerCase('ar');
                row.hidden = query.length > 0 && !text.includes(query);
            });
        });
    });
})();
