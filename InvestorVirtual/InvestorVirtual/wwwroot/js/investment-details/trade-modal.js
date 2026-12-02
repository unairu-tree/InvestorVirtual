function queueReloadToast(message, type) {
    if (!message) return;
    try {
        sessionStorage.setItem(
            "investorVirtual.pendingToast",
            JSON.stringify({ message: String(message), type: type || "info" })
        );
    } catch {
        // Ignore storage errors (e.g., restricted browser mode)
    }
}

(function () {
    function getAntiForgeryToken(formEl) {
        const tokenInput = formEl.querySelector('input[name="__RequestVerificationToken"]');
        return tokenInput ? tokenInput.value : "";
    }

    function notify(message, type) {
        if (typeof window.showTerminalToast === "function") {
            window.showTerminalToast(message, type || "info");
        }
    }

    function wireTradeModal(config) {
        const modalEl = document.getElementById(config.modalId);
        const formEl = document.getElementById(config.formId);
        const swapBtn = document.getElementById(config.swapBtnId);
        const primaryLabel = document.getElementById(config.primaryLabelId);
        const primaryPrefix = document.getElementById(config.primaryPrefixId);
        const primaryInput = document.getElementById(config.primaryInputId);
        const secondaryLabel = document.getElementById(config.secondaryLabelId);
        const secondaryValue = document.getElementById(config.secondaryValueId);
        const priceEl = document.getElementById(config.priceId);
        const tickerInput = document.getElementById(config.tickerInputId);
        const computedSharesInput = document.getElementById(config.computedSharesId);
        const computedTotalInput = document.getElementById(config.computedTotalId);
        const validationEl = document.getElementById(config.validationId);
        const submitBtn = document.getElementById(config.submitBtnId);

        const availableCashEl = config.availableCashId ? document.getElementById(config.availableCashId) : null;
        const ownedSharesEl = config.ownedSharesId ? document.getElementById(config.ownedSharesId) : null;

        if (!modalEl || !formEl || !primaryInput || !secondaryValue || !priceEl || !tickerInput) return;

        const unitPrice = parseFloat(priceEl.getAttribute("data-unit-price") || "0") || 0;
        const availableCash = availableCashEl ? (parseFloat(availableCashEl.getAttribute("data-available-cash") || "0") || 0) : 0;
        const ownedShares = ownedSharesEl ? (parseFloat(ownedSharesEl.getAttribute("data-owned-shares") || "0") || 0) : 0;

        let mode = "shares"; // "shares" | "amount"
        let isSubmitting = false;

        function setValidationError(message) {
            if (!validationEl) return;
            if (message) {
                validationEl.textContent = message;
                validationEl.classList.remove("d-none");
            } else {
                validationEl.textContent = "";
                validationEl.classList.add("d-none");
            }
        }

        function updateSubmitState(isValid) {
            if (submitBtn) {
                submitBtn.disabled = isSubmitting || !isValid;
            }
        }

        function applyModeUi() {
            setValidationError("");

            if (mode === "shares") {
                formEl.setAttribute("data-trade-mode", "shares");
                if (primaryLabel) primaryLabel.textContent = config.sharesLabel;
                if (primaryPrefix) primaryPrefix.classList.add("d-none");

                primaryInput.step = "any";
                primaryInput.min = "0.00000001";
                primaryInput.placeholder = "0.00000001";
                primaryInput.value = "1";

                if (secondaryLabel) secondaryLabel.textContent = config.totalLabel;
                secondaryValue.className = "fw-bold " + config.accentClass + " fs-5";
            } else {
                formEl.setAttribute("data-trade-mode", "amount");
                if (primaryLabel) primaryLabel.textContent = config.amountLabel;
                if (primaryPrefix) primaryPrefix.classList.remove("d-none");

                primaryInput.step = "any";
                primaryInput.min = "0.01";
                primaryInput.placeholder = "0.00";
                primaryInput.value = unitPrice > 0 ? unitPrice.toFixed(2) : "100.00";

                if (secondaryLabel) secondaryLabel.textContent = "Estimated Shares";
                secondaryValue.className = "fw-bold " + config.accentClass + " fs-5";
            }

            recalculate();
        }

        function recalculate() {
            const rawVal = parseFloat(primaryInput.value);
            const cleanVal = Number.isFinite(rawVal) && rawVal > 0 ? rawVal : 0;

            let shares = 0;
            let total = 0;

            if (mode === "shares") {
                shares = cleanVal;
                total = unitPrice > 0 ? shares * unitPrice : 0;

                secondaryValue.textContent = "$" + total.toFixed(2);
                if (computedSharesInput) computedSharesInput.value = shares > 0 ? shares.toFixed(8) : "0";
                if (computedTotalInput) computedTotalInput.value = total.toFixed(2);
            } else {
                total = cleanVal;
                shares = unitPrice > 0 ? total / unitPrice : 0;

                secondaryValue.textContent = shares.toLocaleString(undefined, {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 8
                }) + " shares";

                if (computedSharesInput) computedSharesInput.value = shares > 0 ? shares.toFixed(8) : "0";
                if (computedTotalInput) computedTotalInput.value = total.toFixed(2);
            }

            if (unitPrice <= 0) {
                setValidationError("Current price is unavailable for trading.");
                updateSubmitState(false);
                return { isValid: false, shares: 0 };
            }

            if (cleanVal <= 0 || shares <= 0) {
                setValidationError(mode === "shares"
                    ? "Enter a positive share quantity."
                    : "Enter a positive dollar amount.");
                updateSubmitState(false);
                return { isValid: false, shares: 0 };
            }

            if (config.side === "buy" && total > availableCash + 0.000001) {
                setValidationError(`Insufficient cash ($${availableCash.toFixed(2)} available).`);
                updateSubmitState(false);
                return { isValid: false, shares };
            }

            if (config.side === "sell" && shares > ownedShares + 0.00000001) {
                setValidationError(`Insufficient shares (${ownedShares.toLocaleString(undefined, { maximumFractionDigits: 8 })} owned).`);
                updateSubmitState(false);
                return { isValid: false, shares };
            }

            setValidationError("");
            updateSubmitState(true);
            return { isValid: true, shares };
        }

        if (swapBtn) {
            swapBtn.addEventListener("click", function () {
                mode = mode === "shares" ? "amount" : "shares";
                applyModeUi();
                primaryInput.focus();
                primaryInput.select();
            });
        }

        modalEl.addEventListener("show.bs.modal", function () {
            isSubmitting = false;
            mode = "shares";
            applyModeUi();
        });

        primaryInput.addEventListener("input", recalculate);

        formEl.addEventListener("submit", async function (e) {
            e.preventDefault();
            if (isSubmitting) return;

            const state = recalculate();
            if (!state.isValid) return;

            const ticker = (tickerInput.value || "").trim();
            const quantity = parseFloat(computedSharesInput ? computedSharesInput.value : String(state.shares));
            if (!ticker || !Number.isFinite(quantity) || quantity <= 0) {
                setValidationError("Invalid ticker or share quantity.");
                updateSubmitState(false);
                return;
            }

            isSubmitting = true;
            updateSubmitState(false);

            try {
                const headers = {
                    "Content-Type": "application/json",
                    "Accept": "application/json"
                };
                const token = getAntiForgeryToken(formEl);
                if (token) {
                    headers["RequestVerificationToken"] = token;
                }

                const response = await fetch(config.endpoint, {
                    method: "POST",
                    headers,
                    credentials: "same-origin",
                    body: JSON.stringify({
                        ticker,
                        quantity
                    })
                });

                const payload = await response.json().catch(function () { return null; });

                if (!response.ok) {
                    const msg = (payload && payload.message) || "Order could not be completed.";
                    notify(msg, "error");
                    isSubmitting = false;
                    const state = recalculate();
                    updateSubmitState(state.isValid);
                    setValidationError(msg);
                    return;
                }

                const successMsg = (payload && payload.message) ||
                    (config.side === "buy" ? "Buy order executed." : "Sell order executed.");
                queueReloadToast(successMsg, "success");
                window.location.reload();
            } catch (err) {
                const fallbackMsg = "Network error while submitting order. Please try again.";
                setValidationError(fallbackMsg);
                notify(fallbackMsg, "error");
                isSubmitting = false;
                updateSubmitState(true);
            }
        });
    }

    wireTradeModal({
        side: "buy",
        endpoint: "/api/trading/buy",
        modalId: "buyModal",
        formId: "buyOrderForm",
        swapBtnId: "buySwapModeBtn",
        primaryLabelId: "buyPrimaryLabel",
        primaryPrefixId: "buyPrimaryPrefix",
        primaryInputId: "buyPrimaryInput",
        secondaryLabelId: "buySecondaryLabel",
        secondaryValueId: "buySecondaryValue",
        priceId: "buyModalPrice",
        tickerInputId: "buyTicker",
        availableCashId: "buyAvailableCash",
        computedSharesId: "buyComputedShares",
        computedTotalId: "buyComputedTotal",
        validationId: "buyValidationMessage",
        submitBtnId: "buySubmitBtn",
        sharesLabel: "Shares to Buy",
        amountLabel: "Amount to Spend",
        totalLabel: "Estimated Total",
        accentClass: "text-success"
    });

    wireTradeModal({
        side: "sell",
        endpoint: "/api/trading/sell",
        modalId: "sellModal",
        formId: "sellOrderForm",
        swapBtnId: "sellSwapModeBtn",
        primaryLabelId: "sellPrimaryLabel",
        primaryPrefixId: "sellPrimaryPrefix",
        primaryInputId: "sellPrimaryInput",
        secondaryLabelId: "sellSecondaryLabel",
        secondaryValueId: "sellSecondaryValue",
        priceId: "sellModalPrice",
        tickerInputId: "sellTicker",
        ownedSharesId: "sellOwnedShares",
        computedSharesId: "sellComputedShares",
        computedTotalId: "sellComputedTotal",
        validationId: "sellValidationMessage",
        submitBtnId: "sellSubmitBtn",
        sharesLabel: "Shares to Sell",
        amountLabel: "Target Proceeds Amount",
        totalLabel: "Estimated Proceeds",
        accentClass: "text-danger"
    });
})();