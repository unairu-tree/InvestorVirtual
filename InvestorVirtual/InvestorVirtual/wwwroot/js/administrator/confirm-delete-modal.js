(() => {
    const modalEl = document.getElementById("confirmDeleteModal");
    if (!modalEl) {
        return;
    }

    const formEl = document.getElementById("confirmDeleteForm");
    const idInputEl = document.getElementById("deleteTargetId");
    const nameEl = document.getElementById("deleteTargetName");
    const warningEl = document.getElementById("deleteWarningText");

    modalEl.addEventListener("show.bs.modal", (event) => {
        const triggerBtn = event.relatedTarget;
        if (!triggerBtn) {
            return;
        }

        const itemId = triggerBtn.getAttribute("data-delete-id") || "";
        const itemLabel = triggerBtn.getAttribute("data-delete-label") || "this item";
        const deleteUrl = triggerBtn.getAttribute("data-delete-url") || "";
        const paramName = triggerBtn.getAttribute("data-delete-param") || "id";
        const customWarning = triggerBtn.getAttribute("data-delete-warning");

        if (idInputEl) {
            idInputEl.name = paramName;
            idInputEl.value = itemId;
        }

        if (nameEl) {
            nameEl.textContent = itemLabel;
        }

        if (warningEl) {
            warningEl.textContent = customWarning || "This action cannot be undone.";
        }

        if (formEl && deleteUrl) {
            formEl.setAttribute("action", deleteUrl);
        }
    });

    modalEl.addEventListener("hidden.bs.modal", () => {
        if (idInputEl) {
            idInputEl.name = "id";
            idInputEl.value = "";
        }

        if (nameEl) {
            nameEl.textContent = "this item";
        }

        if (formEl) {
            formEl.removeAttribute("action");
        }
    });
})();