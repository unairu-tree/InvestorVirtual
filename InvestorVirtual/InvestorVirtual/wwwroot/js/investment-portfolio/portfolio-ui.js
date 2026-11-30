document.addEventListener("DOMContentLoaded", () => {
    // Segmented Client-Side Pagination (Owned, Watchlist & Transactions)
    const paginatedCards = document.querySelectorAll("[data-paginated-card]");

    paginatedCards.forEach((card) => {
        const pageSize = parseInt(card.getAttribute("data-page-size") || "5", 10);
        const items = Array.from(card.querySelectorAll(".paginated-item"));
        const controlsContainer = card.querySelector("[data-pagination-controls]");

        if (!controlsContainer || items.length <= pageSize) {
            return;
        }

        const totalPages = Math.ceil(items.length / pageSize);
        let currentPage = 1;

        function renderPage(page) {
            currentPage = page;
            const start = (currentPage - 1) * pageSize;
            const end = start + pageSize;

            items.forEach((item, index) => {
                if (index >= start && index < end) {
                    item.classList.remove("d-none");
                    item.style.opacity = "0";
                    item.style.transition = "opacity 180ms ease";
                    requestAnimationFrame(() => {
                        item.style.opacity = "1";
                    });
                } else {
                    item.classList.add("d-none");
                }
            });

            renderControls();
        }

        function renderControls() {
            controlsContainer.innerHTML = "";

            for (let p = 1; p <= totalPages; p++) {
                const segmentBtn = document.createElement("button");
                segmentBtn.type = "button";
                segmentBtn.className = "btn btn-sm p-0 border-0";
                segmentBtn.setAttribute("aria-label", `Page ${p}`);
                segmentBtn.style.height = "6px";
                segmentBtn.style.flex = "1 1 0";
                segmentBtn.style.maxWidth = "44px";
                segmentBtn.style.borderRadius = "999px";
                segmentBtn.style.transition = "background-color 180ms ease, opacity 180ms ease";
                segmentBtn.style.backgroundColor = p === currentPage
                    ? "var(--terminal-accent, #10b981)"
                    : "var(--terminal-border, rgba(255,255,255,0.25))";
                segmentBtn.style.opacity = p === currentPage ? "1" : "0.55";

                segmentBtn.addEventListener("click", () => renderPage(p));
                controlsContainer.appendChild(segmentBtn);
            }
        }

        renderPage(1);
    });
});