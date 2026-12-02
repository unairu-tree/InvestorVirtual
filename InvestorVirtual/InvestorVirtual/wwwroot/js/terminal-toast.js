function animateTerminalToast(toast) {
    if (!toast) return;

    setTimeout(() => {
        toast.classList.add("show");
    }, 100);

    setTimeout(() => {
        toast.classList.remove("show");
        setTimeout(() => {
            toast.remove();
        }, 400);
    }, 4000);
}

function showTerminalToast(message, type = "success") {
    if (!message) return;

    const existing = document.getElementById("terminal-toast");
    if (existing) existing.remove();

    const isError = type === "error";
    const toast = document.createElement("div");
    toast.id = "terminal-toast";
    toast.className = `terminal-toast ${isError ? "error" : "success"}`;

    const content = document.createElement("div");
    content.className = "toast-content";

    const icon = document.createElement("span");
    icon.className = "toast-icon";
    icon.textContent = isError ? "✕" : "✓";

    const text = document.createElement("span");
    text.className = "toast-message";
    text.textContent = message;

    content.appendChild(icon);
    content.appendChild(text);
    toast.appendChild(content);
    document.body.appendChild(toast);

    animateTerminalToast(toast);
}

window.showTerminalToast = showTerminalToast;

const PENDING_TOAST_KEY = "investorVirtual.pendingToast";

function flushPendingTerminalToast() {
    try {
        const raw = sessionStorage.getItem(PENDING_TOAST_KEY);
        if (!raw) return;

        sessionStorage.removeItem(PENDING_TOAST_KEY);
        const parsed = JSON.parse(raw);
        if (parsed && parsed.message) {
            showTerminalToast(String(parsed.message), parsed.type || "success");
        }
    } catch {
        // Ignore malformed storage entries or storage restrictions
    }
}

document.addEventListener("DOMContentLoaded", function () {
    animateTerminalToast(document.getElementById("terminal-toast"));
    flushPendingTerminalToast();
});