// Global UI behaviors for Shakti - SAP Authorization Request System
(function () {
    "use strict";

    // Mobile navigation toggle
    const mobileToggle = document.getElementById("navMobileToggle");
    const navLinks = document.getElementById("primaryNavLinks");
    if (mobileToggle && navLinks) {
        mobileToggle.addEventListener("click", function () {
            const expanded = mobileToggle.getAttribute("aria-expanded") === "true";
            mobileToggle.setAttribute("aria-expanded", String(!expanded));
            navLinks.classList.toggle("is-open", !expanded);
        });
    }

    // Accessible dropdown menus (e.g. Master Data)
    const dropdowns = document.querySelectorAll("[data-dropdown]");
    dropdowns.forEach(function (dropdown) {
        const toggle = dropdown.querySelector(".nav-dropdown__toggle");
        if (!toggle) return;

        toggle.addEventListener("click", function (event) {
            event.stopPropagation();
            const isOpen = dropdown.classList.contains("is-open");
            closeAllDropdowns();
            if (!isOpen) {
                dropdown.classList.add("is-open");
                toggle.setAttribute("aria-expanded", "true");
            }
        });

        const menu = dropdown.querySelector(".nav-dropdown__menu");
        if (menu) {
            menu.addEventListener("click", function (event) {
                event.stopPropagation();
            });
        }
    });

    function closeAllDropdowns() {
        dropdowns.forEach(function (d) {
            d.classList.remove("is-open");
            const t = d.querySelector(".nav-dropdown__toggle");
            if (t) t.setAttribute("aria-expanded", "false");
        });
    }

    document.addEventListener("click", closeAllDropdowns);
    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape") {
            closeAllDropdowns();
        }
    });
})();
