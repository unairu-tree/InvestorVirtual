document.addEventListener("DOMContentLoaded", function () {
    const btn = document.getElementById("watchlistToggleBtn");
    if (!btn) return;

    const iconEl = document.getElementById("watchlistToggleIcon");
    const textEl = document.getElementById("watchlistToggleText");

    function setWatchlistState(isBookmarked) {
        btn.dataset.inWatchlist = String(isBookmarked);

        btn.classList.toggle("btn-warning", isBookmarked);
        btn.classList.toggle("btn-outline-warning", !isBookmarked);

        if (iconEl) {
            iconEl.src = isBookmarked ? btn.dataset.removeIcon : btn.dataset.addIcon;
            iconEl.classList.toggle("detail-icon-remove", isBookmarked);
        }

        if (textEl) {
            textEl.textContent = isBookmarked ? "Remove from Watchlist" : "Add to Watchlist";
        }
    }

    btn.addEventListener("click", async function () {
        if (btn.disabled) return;

        const ticker = btn.dataset.ticker;
        const tokenInput = document.querySelector('#watchlist-toggle-container input[name="__RequestVerificationToken"]')
            || document.querySelector('input[name="__RequestVerificationToken"]');
        const antiForgeryToken = tokenInput ? tokenInput.value : "";

        btn.disabled = true;

        try {
            const response = await fetch(`/api/watchlist?ticker=${encodeURIComponent(ticker)}`, {
                method: "POST",
                credentials: "same-origin",
                headers: {
                    "RequestVerificationToken": antiForgeryToken
                }
            });

            if (response.status === 401) {
                const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);
                window.location.href = `/Identity/Account/Login?returnUrl=${returnUrl}`;
                return;
            }

            const contentType = response.headers.get("content-type") || "";
            if (!contentType.includes("application/json")) {
                if (typeof window.showTerminalToast === "function") {
                    window.showTerminalToast("Please sign in to update your watchlist.", "error");
                }
                return;
            }

            const data = await response.json();

            if (!response.ok) {
                if (typeof window.showTerminalToast === "function") {
                    window.showTerminalToast(data.message || "Could not update watchlist.", "error");
                }
                return;
            }

            setWatchlistState(Boolean(data.isBookmarked));

            if (typeof window.showTerminalToast === "function" && data.message) {
                window.showTerminalToast(data.message, "success");
            }
        } catch (err) {
            if (typeof window.showTerminalToast === "function") {
                window.showTerminalToast("Network error while updating watchlist.", "error");
            }
        } finally {
            btn.disabled = false;
        }
    });
});