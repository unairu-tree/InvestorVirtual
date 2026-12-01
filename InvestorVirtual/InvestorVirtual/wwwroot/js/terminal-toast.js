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

document.addEventListener("DOMContentLoaded", function () {
    animateTerminalToast(document.getElementById("terminal-toast"));
});