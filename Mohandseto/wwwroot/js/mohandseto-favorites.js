(function () {
    var config = window.mohandsetoFavoritesConfig || {};
    var storageKey = 'mohandseto-favorite-properties';
    var migrationKey = 'mohandseto-account-favorites-migrated';
    var isAuthenticated = !!config.isAuthenticated;
    var favoriteKeysUrl = config.favoriteKeysUrl;
    var toggleFavoriteUrl = config.toggleFavoriteUrl;
    var syncFavoritesUrl = config.syncFavoritesUrl;

    function readFavorites() {
        try {
            var saved = JSON.parse(window.localStorage.getItem(storageKey) || '[]');
            return new Set(Array.isArray(saved) ? saved : []);
        } catch (_) {
            return new Set();
        }
    }

    function saveFavorites(favorites) {
        try {
            window.localStorage.setItem(storageKey, JSON.stringify(Array.from(favorites)));
        } catch (_) {
            // Keep the current-page interaction available if browser storage is blocked.
        }
    }

    function renderFavoriteButton(button, isFavorite) {
        button.classList.toggle('is-active', isFavorite);
        button.setAttribute('aria-pressed', isFavorite ? 'true' : 'false');
        button.setAttribute('aria-label', isFavorite ? 'إزالة العقار من المفضلة' : 'إضافة العقار إلى المفضلة');
        button.title = isFavorite ? 'إزالة من المفضلة' : 'إضافة إلى المفضلة';

        var icon = button.querySelector('i');
        if (icon) {
            icon.classList.toggle('fa-heart', isFavorite);
            icon.classList.toggle('fa-heart-o', !isFavorite);
        }
    }

    function syncFavoriteButtons(favorites) {
        document.querySelectorAll('[data-favorite-button]').forEach(function (button) {
            renderFavoriteButton(button, favorites.has(button.dataset.favoriteKey));
        });
    }

    var favorites = readFavorites();
    syncFavoriteButtons(favorites);

    function getAntiForgeryToken() {
        var input = document.querySelector('#favoriteAntiForgery input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    function postFavoriteJson(url, body) {
        return fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': getAntiForgeryToken()
            },
            body: JSON.stringify(body)
        }).then(function (response) {
            if (!response.ok) {
                throw new Error('Favorite request failed: ' + response.status);
            }
            return response.json();
        });
    }

    function applyAccountFavorites(keys, count) {
        favorites = new Set(Array.isArray(keys) ? keys : []);
        saveFavorites(favorites);
        syncFavoriteButtons(favorites);
    }

    if (isAuthenticated) {
        fetch(favoriteKeysUrl, {
            credentials: 'same-origin',
            headers: { 'Accept': 'application/json' }
        })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('Could not load account favorites.');
                }
                return response.json();
            })
            .then(function (accountData) {
                var shouldMigrate = !window.localStorage.getItem(migrationKey) && favorites.size > 0;
                if (!shouldMigrate) {
                    return accountData;
                }

                return postFavoriteJson(syncFavoritesUrl, {
                    propertyKeys: Array.from(favorites)
                }).then(function (syncedData) {
                    window.localStorage.setItem(migrationKey, '1');
                    return syncedData;
                });
            })
            .then(function (data) {
                applyAccountFavorites(data.keys, data.count);
            })
            .catch(function () {
                // Keep local favorites usable if the account service is temporarily unavailable.
                syncFavoriteButtons(favorites);
            });
    }

    document.addEventListener('click', function (event) {
        var button = event.target.closest && event.target.closest('[data-favorite-button]');
        if (!button) return;

        event.preventDefault();
        event.stopPropagation();

        var propertyKey = button.dataset.favoriteKey;
        if (!propertyKey) return;

        if (!isAuthenticated) {
            var localIsFavorite = !favorites.has(propertyKey);
            if (localIsFavorite) {
                favorites.add(propertyKey);
            } else {
                favorites.delete(propertyKey);
            }

            saveFavorites(favorites);
            syncFavoriteButtons(favorites);
            document.dispatchEvent(new CustomEvent('mohandseto:favorite-changed', {
                detail: { propertyKey: propertyKey, isFavorite: localIsFavorite, count: favorites.size }
            }));
            return;
        }

        button.disabled = true;
        postFavoriteJson(toggleFavoriteUrl, { propertyKey: propertyKey })
            .then(function (data) {
                if (data.isFavorite) {
                    favorites.add(data.propertyKey);
                } else {
                    favorites.delete(data.propertyKey);
                }

                saveFavorites(favorites);
                syncFavoriteButtons(favorites);
                document.dispatchEvent(new CustomEvent('mohandseto:favorite-changed', {
                    detail: {
                        propertyKey: data.propertyKey,
                        isFavorite: data.isFavorite,
                        count: data.count
                    }
                }));
            })
            .finally(function () {
                button.disabled = false;
            });
    });
})();
