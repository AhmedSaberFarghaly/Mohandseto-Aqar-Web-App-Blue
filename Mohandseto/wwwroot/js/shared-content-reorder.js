(function () {
    "use strict";

    function getAntiForgeryToken() {
        var field = document.querySelector('input[name="__RequestVerificationToken"]');
        return field ? field.value : null;
    }

    function renumber(grid) {
        var cards = grid.querySelectorAll(".slide-admin-card");
        cards.forEach(function (card, index) {
            var badge = card.querySelector(".slide-admin-position");
            if (badge) badge.textContent = "#" + (index + 1);
        });
    }

    function collectOrderedIds(grid) {
        return Array.prototype.map.call(grid.querySelectorAll(".slide-admin-card"), function (card) {
            return card.getAttribute("data-shared-id");
        });
    }

    function showStatus(grid, message, isError) {
        var status = grid.parentElement.querySelector(".slide-admin-reorder-status");
        if (!status) {
            status = document.createElement("div");
            status.className = "slide-admin-reorder-status";
            grid.insertAdjacentElement("afterend", status);
        }
        status.textContent = message;
        status.classList.toggle("is-error", !!isError);
        status.classList.add("is-visible");
        window.clearTimeout(status._hideTimer);
        status._hideTimer = window.setTimeout(function () {
            status.classList.remove("is-visible");
        }, 2500);
    }

    function persistOrder(grid) {
        var resource = grid.getAttribute("data-reorder-resource");
        var token = getAntiForgeryToken();
        if (!resource || !token) return;

        var orderedIds = collectOrderedIds(grid);
        var formData = new FormData();
        formData.append("__RequestVerificationToken", token);
        formData.append("resource", resource);
        orderedIds.forEach(function (id) {
            formData.append("orderedIds", id);
        });

        fetch("/Dashboard/ReorderSharedContent", {
            method: "POST",
            body: formData,
            credentials: "same-origin"
        })
            .then(function (response) { return response.json(); })
            .then(function (result) {
                if (result && result.succeeded) {
                    renumber(grid);
                    showStatus(grid, "تم حفظ الترتيب الجديد", false);
                } else {
                    showStatus(grid, (result && result.warning) || "تعذر حفظ الترتيب", true);
                }
            })
            .catch(function () {
                showStatus(grid, "تعذر الاتصال بالخادم لحفظ الترتيب", true);
            });
    }

    function initGrid(grid) {
        var draggedCard = null;

        grid.addEventListener("dragstart", function (event) {
            var card = event.target.closest(".slide-admin-card");
            if (!card) return;
            draggedCard = card;
            card.classList.add("is-dragging");
            event.dataTransfer.effectAllowed = "move";
            try { event.dataTransfer.setData("text/plain", card.getAttribute("data-shared-id") || ""); } catch (err) { /* Safari/IE */ }
        });

        grid.addEventListener("dragend", function (event) {
            var card = event.target.closest(".slide-admin-card");
            if (card) card.classList.remove("is-dragging");
            grid.querySelectorAll(".slide-admin-card.is-drop-target").forEach(function (el) {
                el.classList.remove("is-drop-target");
            });
            if (draggedCard) {
                persistOrder(grid);
                draggedCard = null;
            }
        });

        grid.addEventListener("dragover", function (event) {
            event.preventDefault();
            event.dataTransfer.dropEffect = "move";
            var target = event.target.closest(".slide-admin-card");
            if (!target || !draggedCard || target === draggedCard) return;

            var rect = target.getBoundingClientRect();
            var isAfter = (event.clientX < rect.left + rect.width / 2);
            var parent = target.parentElement;
            if (isAfter) {
                parent.insertBefore(draggedCard, target.nextSibling);
            } else {
                parent.insertBefore(draggedCard, target);
            }
        });

        grid.addEventListener("dragenter", function (event) {
            var target = event.target.closest(".slide-admin-card");
            if (target && target !== draggedCard) target.classList.add("is-drop-target");
        });

        grid.addEventListener("dragleave", function (event) {
            var target = event.target.closest(".slide-admin-card");
            if (target) target.classList.remove("is-drop-target");
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll(".slide-admin-grid[data-reorder-resource]").forEach(initGrid);
    });
})();
