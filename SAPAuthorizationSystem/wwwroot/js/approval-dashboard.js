// Shared behavior for Power User Verification & HOD Final Approval Dashboards
(function () {
    "use strict";

    const comments = document.getElementById("approvalComments");
    const counter = document.getElementById("approvalCommentsCounter");
    const errorEl = document.getElementById("approvalCommentsError");
    const form = document.getElementById("dashboardActionForm");

    if (comments && counter) {
        const limit = Number(comments.getAttribute("maxlength")) || 500;
        function updateCounter() {
            if (comments.value.length > limit) {
                comments.value = comments.value.slice(0, limit);
            }
            const len = comments.value.length;
            counter.textContent = `${len} / ${limit} characters`;
            counter.classList.toggle("is-limit", len >= limit);
        }
        comments.addEventListener("input", updateCounter);
        updateCounter();
    }

    if (form) {
        let submitted = false;
        form.querySelectorAll("button[data-action-confirm]").forEach(function (btn) {
            btn.addEventListener("click", function (e) {
                if (submitted) {
                    e.preventDefault();
                    return;
                }

                const mode = btn.getAttribute("data-action-confirm");
                const text = comments ? comments.value.trim() : "";

                if (mode === "reject" && !text) {
                    e.preventDefault();
                    if (errorEl) {
                        errorEl.textContent = "Please provide a reason for rejecting this request.";
                    }
                    if (comments) comments.focus();
                    return;
                }

                if (errorEl) errorEl.textContent = "";

                const msg = mode === "approve"
                    ? (btn.getAttribute("data-confirm-message") || "Confirm approval of this SAP authorization request?")
                    : "Confirm rejection of this SAP authorization request?";

                if (!window.confirm(msg)) {
                    e.preventDefault();
                    return;
                }

                submitted = true;
            });
        });
    }
})();
