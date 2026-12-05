(function () {
    const modalEl = document.getElementById('manageRoleModal');
    if (!modalEl) {
        return;
    }

    modalEl.addEventListener('show.bs.modal', function (event) {
        const button = event.relatedTarget;
        if (!button) {
            return;
        }

        const userId = button.getAttribute('data-user-id') || '';
        const userEmail = button.getAttribute('data-user-email') || '';
        const currentRole = button.getAttribute('data-current-role') || '';

        const userIdInput = document.getElementById('manageRoleUserId');
        const userEmailEl = document.getElementById('manageRoleUserEmail');
        const selectEl = document.getElementById('manageRoleSelect');

        if (userIdInput) {
            userIdInput.value = userId;
        }

        if (userEmailEl) {
            userEmailEl.textContent = userEmail;
        }

        if (selectEl && currentRole) {
            selectEl.value = currentRole;
        }
    });
})();