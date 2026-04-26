(function () {
    var scheduled = false;

    function hasVisibleLoading() {
        var selectors = [
            ".dxbl-loading-panel",
            ".dxbl-wait-indicator",
            ".xaf-loading-indicator",
            ".xaf-loading"
        ];

        for (var i = 0; i < selectors.length; i++) {
            var nodes = document.querySelectorAll(selectors[i]);
            for (var j = 0; j < nodes.length; j++) {
                var node = nodes[j];
                var style = window.getComputedStyle(node);
                if (style.display !== "none" && style.visibility !== "hidden" && parseFloat(style.opacity || "1") > 0) {
                    return true;
                }
            }
        }
        return false;
    }

    function syncBodyState() {
        document.body.classList.toggle("glass-busy", hasVisibleLoading());
        document.body.classList.toggle("glass-popup-open", !!document.querySelector(".dxbl-popup,.dxbl-dialog,.dxbl-modal"));
    }

    function scheduleSync() {
        if (scheduled) {
            return;
        }
        scheduled = true;
        window.requestAnimationFrame(function () {
            scheduled = false;
            syncBodyState();
        });
    }

    function observeState() {
        var observer = new MutationObserver(scheduleSync);
        observer.observe(document.body, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ["class", "style"]
        });
        document.body.addEventListener("click", scheduleSync, { passive: true });
        document.body.addEventListener("keyup", scheduleSync, { passive: true });
        syncBodyState();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", observeState);
    } else {
        observeState();
    }
})();
