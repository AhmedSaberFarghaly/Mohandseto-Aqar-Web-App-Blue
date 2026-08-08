(() => {
    // Wires each rank <select> (data-rank-kind="type|target|region") to the matching
    // group <select> (data-rank-source) so its option list always spans 1..N, where N
    // is how many properties currently share that Type/OfferType/Region (plus the one
    // being placed). Re-queries the count whenever the group selection changes.
    const initRankSelect = (rankSelect) => {
        const kind = rankSelect.dataset.rankKind;
        const sourceId = rankSelect.dataset.rankSource;
        const sourceEl = sourceId ? document.getElementById(sourceId) : null;
        const excludeId = rankSelect.dataset.rankExcludeId || '';
        const endpoint = rankSelect.dataset.rankEndpoint;
        if (!sourceEl || !endpoint) return;

        const fillOptions = (count, selected) => {
            const total = Math.max(1, count + 1);
            const desired = Math.min(Math.max(1, selected || total), total);
            rankSelect.innerHTML = '';
            for (let position = 1; position <= total; position++) {
                const option = document.createElement('option');
                option.value = String(position);
                option.textContent = String(position);
                if (position === desired) option.selected = true;
                rankSelect.appendChild(option);
            }
        };

        const refresh = () => {
            const value = sourceEl.value;
            const currentSelection = rankSelect.value ? parseInt(rankSelect.value, 10) : null;
            const initial = rankSelect.dataset.rankInitial ? parseInt(rankSelect.dataset.rankInitial, 10) : null;
            delete rankSelect.dataset.rankInitial;

            if (!value) {
                fillOptions(0, currentSelection || initial || 1);
                return;
            }

            const url = `${endpoint}?groupKind=${encodeURIComponent(kind)}&value=${encodeURIComponent(value)}${excludeId ? `&excludeId=${encodeURIComponent(excludeId)}` : ''}`;
            fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
                .then(response => (response.ok ? response.json() : { count: 0 }))
                .then(data => fillOptions(data.count || 0, currentSelection || initial || (data.count || 0) + 1))
                .catch(() => fillOptions(0, currentSelection || initial || 1));
        };

        sourceEl.addEventListener('change', refresh);
        refresh();
    };

    document.querySelectorAll('select[data-rank-kind]').forEach(initRankSelect);
})();
