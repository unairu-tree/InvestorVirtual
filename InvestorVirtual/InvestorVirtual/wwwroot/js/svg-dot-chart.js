(function () {
    function initDotChart(options) {
        const svg = document.getElementById(options.svgId);
        const tooltip = document.getElementById(options.tooltipId);
        if (!svg || !tooltip) {
            return;
        }

        const chartBox = tooltip.parentElement;
        const groups = Array.from(svg.querySelectorAll(options.groupSelector));
        if (groups.length === 0) {
            return;
        }

        let activeGroup = null;
        let animRafId = null;

        const warmupDuration = options.warmupDuration ?? 220;
        const breathePeriod = options.breathePeriod ?? 1500;
        const pulsePeriod = options.pulsePeriod ?? 1050;
        const baseScale = options.baseScale ?? 1.68;
        const breatheAmplitude = options.breatheAmplitude ?? 0.16;

        function resetVisuals(group) {
            if (!group) {
                return;
            }
            const halo = group.querySelector(options.haloSelector);
            const dot = group.querySelector(options.dotSelector);
            const baseR = parseFloat(group.getAttribute("data-base-r") || "3.2");

            if (halo) {
                halo.setAttribute("r", baseR.toFixed(2));
                halo.setAttribute("opacity", "0");
            }
            if (dot) {
                dot.setAttribute("r", baseR.toFixed(2));
            }
        }

        function stopAnimation() {
            if (animRafId !== null) {
                cancelAnimationFrame(animRafId);
                animRafId = null;
            }
        }

        function startBreatheAndPulse(group) {
            stopAnimation();

            const halo = group.querySelector(options.haloSelector);
            const dot = group.querySelector(options.dotSelector);
            const baseR = parseFloat(group.getAttribute("data-base-r") || "3.2");
            const startTime = performance.now();

            function step(now) {
                if (activeGroup !== group) {
                    resetVisuals(group);
                    animRafId = null;
                    return;
                }

                const elapsed = now - startTime;
                const warmupT = Math.min(1, elapsed / warmupDuration);
                const warmupEased = warmupT < 0.5
                    ? 4 * warmupT * warmupT * warmupT
                    : 1 - Math.pow(-2 * warmupT + 2, 3) / 2;

                const wave = Math.sin((elapsed / breathePeriod) * Math.PI * 2);
                const targetScale = baseScale + wave * breatheAmplitude;
                const currentScale = 1 + (targetScale - 1) * warmupEased;

                if (dot) {
                    dot.setAttribute("r", (baseR * currentScale).toFixed(2));
                }

                if (halo) {
                    const pulseProgress = (elapsed % pulsePeriod) / pulsePeriod;
                    const pulseEased = 1 - Math.pow(1 - pulseProgress, 2);
                    const haloMinR = baseR * 1.5;
                    const haloMaxR = baseR * 3.85;
                    const haloR = haloMinR + (haloMaxR - haloMinR) * pulseEased;
                    const haloOpacity = 0.36 * (1 - pulseProgress) * warmupEased;

                    halo.setAttribute("r", haloR.toFixed(2));
                    halo.setAttribute("opacity", haloOpacity.toFixed(3));
                }

                animRafId = requestAnimationFrame(step);
            }

            animRafId = requestAnimationFrame(step);
        }

        function positionTooltipAtDot(group) {
            if (!chartBox) {
                return;
            }

            const cx = parseFloat(group.getAttribute("data-cx") || "0");
            const cy = parseFloat(group.getAttribute("data-cy") || "0");
            const svgRect = svg.getBoundingClientRect();
            const boxRect = chartBox.getBoundingClientRect();

            if (!svgRect.width || !svgRect.height || !boxRect.width || !boxRect.height) {
                return;
            }

            const vbAttr = (svg.getAttribute("viewBox") || "0 0 400 160")
                .trim()
                .split(/[\s,]+/)
                .map(Number);

            const vbMinX = vbAttr.length === 4 && !Number.isNaN(vbAttr[0]) ? vbAttr[0] : 0;
            const vbMinY = vbAttr.length === 4 && !Number.isNaN(vbAttr[1]) ? vbAttr[1] : 0;
            const vbWidth = vbAttr.length === 4 && vbAttr[2] > 0 ? vbAttr[2] : 400;
            const vbHeight = vbAttr.length === 4 && vbAttr[3] > 0 ? vbAttr[3] : 160;

            const scaleX = svgRect.width / vbWidth;
            const scaleY = svgRect.height / vbHeight;

            const dotLeftInBox = (svgRect.left - boxRect.left) + ((cx - vbMinX) * scaleX);
            const dotTopInBox = (svgRect.top - boxRect.top) + ((cy - vbMinY) * scaleY);

            tooltip.classList.remove("d-none");
            tooltip.style.display = "block";

            const tipRect = tooltip.getBoundingClientRect();
            const tipWidth = tipRect.width || tooltip.offsetWidth;
            const tipHeight = tipRect.height || tooltip.offsetHeight;

            let left = dotLeftInBox - tipWidth / 2;
            left = Math.max(6, Math.min(left, boxRect.width - tipWidth - 6));

            let top = dotTopInBox - tipHeight - 14;
            if (top < 6) {
                top = dotTopInBox + 16;
            }
            top = Math.max(6, Math.min(top, boxRect.height - tipHeight - 6));

            tooltip.style.left = `${Math.round(left)}px`;
            tooltip.style.top = `${Math.round(top)}px`;
        }

        function activateDot(group) {
            if (activeGroup && activeGroup !== group) {
                resetVisuals(activeGroup);
            }

            activeGroup = group;

            const label = group.getAttribute("data-label") || "";
            const price = group.getAttribute("data-price") || "";

            tooltip.textContent = `${label} • €${price}`;
            positionTooltipAtDot(group);
            startBreatheAndPulse(group);
        }

        function deactivateDot(group) {
            if (activeGroup === group) {
                activeGroup = null;
                stopAnimation();
                tooltip.classList.add("d-none");
                tooltip.style.display = "none";
            }
            resetVisuals(group);
        }

        groups.forEach((group) => {
            group.addEventListener("pointerenter", () => activateDot(group));
            group.addEventListener("pointerleave", () => deactivateDot(group));
            group.addEventListener("focus", () => activateDot(group));
            group.addEventListener("blur", () => deactivateDot(group));
        });

        window.addEventListener("resize", () => {
            if (activeGroup) {
                positionTooltipAtDot(activeGroup);
            }
        });
    }

    // Stock Details chart
    initDotChart({
        svgId: "stockPriceSvg",
        tooltipId: "stockPriceTooltip",
        groupSelector: ".price-point-group",
        haloSelector: ".price-point-halo",
        dotSelector: ".price-point-dot"
    });

    // Portfolio Day 1..10 holdings chart
    initDotChart({
        svgId: "portfolioValueSvg",
        tooltipId: "portfolioValueTooltip",
        groupSelector: ".portfolio-point-group",
        haloSelector: ".portfolio-point-halo",
        dotSelector: ".portfolio-point-dot",
        breathePeriod: 1750
    });
})();