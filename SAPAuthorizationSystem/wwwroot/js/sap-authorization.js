// Dependent dropdowns, automatic approver lookup, remarks counter,
// attachment validation, and duplicate-submit protection.
(function () {
    "use strict";

    const MAX_ATTACHMENT_BYTES = 5 * 1024 * 1024; // 5,242,880 bytes
    const MAX_REMARKS_LENGTH = 500;
    const ALLOWED_EXTENSIONS = [".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png"];

    const form = document.getElementById("sapAuthorizationForm");
    if (!form) return;

    const requestTypeSelect = document.getElementById("requestTypeSelect");
    const companySelect = document.getElementById("companySelect");
    const moduleSelect = document.getElementById("moduleSelect");
    const processSelect = document.getElementById("processSelect");

    const powerUserCard = document.getElementById("powerUserCard");
    const powerUserName = document.getElementById("powerUserName");
    const powerUserPsNo = document.getElementById("powerUserPsNo");
    const powerUserError = document.getElementById("powerUserError");

    const hodCard = document.getElementById("hodCard");
    const hodName = document.getElementById("hodName");
    const hodPsNo = document.getElementById("hodPsNo");
    const hodError = document.getElementById("hodError");

    const powerUserSelect = document.getElementById("powerUserSelect");
    const confirmPowerUserBtn = document.getElementById("confirmPowerUserBtn");
    const hodSelect = document.getElementById("hodSelect");
    const confirmHodBtn = document.getElementById("confirmHodBtn");

    if (powerUserSelect && confirmPowerUserBtn) {
        powerUserSelect.addEventListener("change", function () {
            const opt = powerUserSelect.options[powerUserSelect.selectedIndex];
            if (powerUserSelect.value && opt) {
                setPowerUserState(opt.getAttribute("data-name") || "Power User", powerUserSelect.value, "", false);
                confirmPowerUserBtn.textContent = "Confirm";
            }
        });
        confirmPowerUserBtn.addEventListener("click", function () {
            const opt = powerUserSelect.options[powerUserSelect.selectedIndex];
            if (!powerUserSelect.value || !opt) {
                powerUserError.textContent = "Please select a Power User from the list first.";
                return;
            }
            setPowerUserState(opt.getAttribute("data-name") || "Power User", powerUserSelect.value, "", false);
            confirmPowerUserBtn.textContent = "Confirmed ✓";
            isDirty = true;
        });
    }

    if (hodSelect && confirmHodBtn) {
        hodSelect.addEventListener("change", function () {
            const opt = hodSelect.options[hodSelect.selectedIndex];
            if (hodSelect.value && opt) {
                setHODState(opt.getAttribute("data-name") || "HOD", hodSelect.value, "", false);
                confirmHodBtn.textContent = "Confirm";
            }
        });
        confirmHodBtn.addEventListener("click", function () {
            const opt = hodSelect.options[hodSelect.selectedIndex];
            if (!hodSelect.value || !opt) {
                hodError.textContent = "Please select an HOD from the list first.";
                return;
            }
            setHODState(opt.getAttribute("data-name") || "HOD", hodSelect.value, "", false);
            confirmHodBtn.textContent = "Confirmed ✓";
            isDirty = true;
        });
    }

    const remarks = document.getElementById("remarks");
    const remarksCounter = document.getElementById("remarksCounter");

    const dropzone = document.getElementById("attachmentDropzone");
    const fileInput = document.getElementById("attachmentInput");
    const chooseFileBtn = document.getElementById("chooseFileBtn");
    const attachmentPrompt = document.getElementById("attachmentPrompt");
    const attachmentSelected = document.getElementById("attachmentSelected");
    const attachmentFileMeta = document.getElementById("attachmentFileMeta");
    const removeAttachmentBtn = document.getElementById("removeAttachmentBtn");
    const attachmentError = document.getElementById("attachmentError");

    const submitBtn = document.getElementById("submitRequestBtn");
    const submitBtnLabel = document.getElementById("submitBtnLabel");
    const cancelBtn = document.getElementById("cancelFormBtn");
    const cancelModal = document.getElementById("cancelConfirmModal");
    const cancelStayBtn = document.getElementById("cancelModalStay");

    let isDirty = false;
    let isSubmitting = false;
    let hasValidPowerUser = Boolean(powerUserPsNo && powerUserPsNo.textContent && !powerUserPsNo.textContent.includes("—"));
    let hasValidHOD = Boolean(hodPsNo && hodPsNo.textContent && !hodPsNo.textContent.includes("—"));

    let processesAbort = null;
    let puAbort = null;
    let hodAbort = null;

    form.addEventListener("input", () => { isDirty = true; });
    form.addEventListener("change", () => { isDirty = true; });

    function buildHandlerUrl(handler, params) {
        const url = new URL(window.location.href);
        const search = new URLSearchParams({ handler, ...params });
        url.search = search.toString();
        return url;
    }

    function resetSelect(selectEl, placeholderText, disabled) {
        while (selectEl.options.length > 0) {
            selectEl.remove(0);
        }
        const opt = document.createElement("option");
        opt.value = "";
        opt.textContent = placeholderText;
        selectEl.appendChild(opt);
        selectEl.disabled = Boolean(disabled);
    }

    function populateSelect(selectEl, placeholderText, items) {
        resetSelect(selectEl, placeholderText, false);
        items.forEach((item) => {
            const opt = document.createElement("option");
            opt.value = String(item.id);
            opt.textContent = item.name;
            selectEl.appendChild(opt);
        });
    }

    function setPowerUserState(name, psNo, errorText, isLoading) {
        powerUserName.textContent = name;
        powerUserPsNo.textContent = `PS No: ${psNo}`;
        powerUserError.textContent = errorText || "";
        powerUserCard.classList.toggle("is-error", Boolean(errorText));
        powerUserCard.classList.toggle("is-loading", Boolean(isLoading));
        hasValidPowerUser = Boolean(!errorText && !isLoading && psNo && psNo !== "—");
    }

    function setHODState(name, psNo, errorText, isLoading) {
        hodName.textContent = name;
        hodPsNo.textContent = `PS No: ${psNo}`;
        hodError.textContent = errorText || "";
        hodCard.classList.toggle("is-error", Boolean(errorText));
        hodCard.classList.toggle("is-loading", Boolean(isLoading));
        hasValidHOD = Boolean(!errorText && !isLoading && psNo && psNo !== "—");
    }

    // Company -> HOD (server resolves DepartmentID from authenticated employee)
    companySelect.addEventListener("change", async function () {
        if (hodAbort) hodAbort.abort();
        setHODState("HOD", "—", "", false);
        window.ShaktiValidation?.clearFieldError("Input.CompanyID");

        const companyId = companySelect.value;
        if (!companyId) return;

        hodAbort = new AbortController();
        setHODState("Loading...", "—", "", true);

        try {
            const response = await fetch(buildHandlerUrl("HOD", { companyId }), {
                signal: hodAbort.signal,
                headers: { "Accept": "application/json" }
            });
            const data = await response.json().catch(() => ({}));
            if (!response.ok) {
                setHODState("Not Configured", "—", data.message || "No active HOD is configured for the selected organization.", false);
                return;
            }
            setHODState(data.name || "HOD", data.psNo || "—", "", false);
        } catch (err) {
            if (err.name === "AbortError") return;
            setHODState("HOD", "—", "Unable to retrieve assigned HOD. Please try again.", false);
        }
    });

    // SAP Module -> Processes (reset Process & Power User)
    moduleSelect.addEventListener("change", async function () {
        if (processesAbort) processesAbort.abort();
        if (puAbort) puAbort.abort();

        resetSelect(processSelect, "Select Process", true);
        setPowerUserState("Power User", "—", "", false);
        window.ShaktiValidation?.clearFieldError("Input.ModuleID");
        window.ShaktiValidation?.clearFieldError("Input.ProcessID");

        const moduleId = moduleSelect.value;
        if (!moduleId) return;

        processesAbort = new AbortController();
        resetSelect(processSelect, "Loading processes...", true);

        try {
            const response = await fetch(buildHandlerUrl("Processes", { moduleId }), {
                signal: processesAbort.signal,
                headers: { "Accept": "application/json" }
            });
            if (!response.ok) {
                throw new Error("Unable to load SAP processes.");
            }
            const processes = await response.json();
            if (!Array.isArray(processes) || processes.length === 0) {
                resetSelect(processSelect, "No active processes found", true);
                return;
            }
            populateSelect(processSelect, "Select Process", processes);
        } catch (err) {
            if (err.name === "AbortError") return;
            resetSelect(processSelect, "Unable to load processes", true);
            window.ShaktiValidation?.setFieldError("Input.ProcessID", "Unable to load SAP processes. Please try again.");
        }
    });

    // Process -> Power User
    processSelect.addEventListener("change", async function () {
        if (puAbort) puAbort.abort();
        setPowerUserState("Power User", "—", "", false);
        window.ShaktiValidation?.clearFieldError("Input.ProcessID");

        const processId = processSelect.value;
        if (!processId) return;

        puAbort = new AbortController();
        setPowerUserState("Loading...", "—", "", true);

        try {
            const response = await fetch(buildHandlerUrl("PowerUser", { processId }), {
                signal: puAbort.signal,
                headers: { "Accept": "application/json" }
            });
            const data = await response.json().catch(() => ({}));
            if (!response.ok) {
                setPowerUserState("Not Configured", "—", data.message || "No active Power User is configured for the selected process.", false);
                return;
            }
            setPowerUserState(data.name || "Power User", data.psNo || "—", "", false);
        } catch (err) {
            if (err.name === "AbortError") return;
            setPowerUserState("Power User", "—", "Unable to retrieve assigned Power User. Please try again.", false);
        }
    });

    // Live Remarks counter
    function updateRemarksCounter() {
        if (!remarks || !remarksCounter) return;
        const len = remarks.value.length;
        remarksCounter.textContent = `${len} / ${MAX_REMARKS_LENGTH} characters`;
        remarksCounter.classList.toggle("is-limit", len >= MAX_REMARKS_LENGTH);
    }
    if (remarks) {
        remarks.addEventListener("input", updateRemarksCounter);
        updateRemarksCounter();
    }

    // Live 250-character counters & strict limit for Section 5 Authorization Information textareas
    document.querySelectorAll("textarea[data-char-limit][data-counter-target]").forEach(function (textarea) {
        const limit = Number(textarea.getAttribute("data-char-limit")) || 250;
        const counterEl = document.getElementById(textarea.getAttribute("data-counter-target"));
        if (!counterEl) return;

        function updateCounter() {
            if (textarea.value.length > limit) {
                textarea.value = textarea.value.slice(0, limit);
            }
            const len = textarea.value.length;
            counterEl.textContent = `${len} / ${limit} characters`;
            counterEl.classList.toggle("is-limit", len >= limit);
        }

        textarea.addEventListener("input", updateCounter);
        updateCounter();
    });

    // Attachment drag & drop + validation
    function formatFileSize(bytes) {
        if (bytes < 1024) return `${bytes} B`;
        if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
        return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
    }

    function clearAttachment() {
        fileInput.value = "";
        attachmentSelected.classList.remove("is-visible");
        attachmentPrompt.style.display = "";
        attachmentFileMeta.textContent = "";
    }

    function validateSelectedFile(file) {
        if (!file) {
            clearAttachment();
            attachmentError.textContent = "";
            return true;
        }

        const dotIdx = file.name.lastIndexOf(".");
        const ext = dotIdx >= 0 ? file.name.slice(dotIdx).toLowerCase() : "";

        if (!ALLOWED_EXTENSIONS.includes(ext)) {
            clearAttachment();
            attachmentError.textContent = "Invalid file format. Allowed formats: PDF, DOC, DOCX, XLS, XLSX, JPG, PNG.";
            return false;
        }

        if (file.size <= 0) {
            clearAttachment();
            attachmentError.textContent = "Please select a valid attachment.";
            return false;
        }

        if (file.size > MAX_ATTACHMENT_BYTES) {
            clearAttachment();
            attachmentError.textContent = "Attachment size cannot exceed 5 MB.";
            return false;
        }

        attachmentError.textContent = "";
        attachmentFileMeta.textContent = `${file.name} (${formatFileSize(file.size)})`;
        attachmentSelected.classList.add("is-visible");
        attachmentPrompt.style.display = "none";
        return true;
    }

    chooseFileBtn.addEventListener("click", function (e) {
        e.stopPropagation();
        fileInput.click();
    });

    dropzone.addEventListener("click", function (e) {
        if (e.target === removeAttachmentBtn) return;
        fileInput.click();
    });

    fileInput.addEventListener("change", function () {
        const file = fileInput.files && fileInput.files[0];
        validateSelectedFile(file);
    });

    removeAttachmentBtn.addEventListener("click", function (e) {
        e.stopPropagation();
        clearAttachment();
        attachmentError.textContent = "";
    });

    ["dragenter", "dragover"].forEach((evt) => {
        dropzone.addEventListener(evt, function (e) {
            e.preventDefault();
            e.stopPropagation();
            dropzone.classList.add("is-dragover");
        });
    });

    ["dragleave", "drop"].forEach((evt) => {
        dropzone.addEventListener(evt, function (e) {
            e.preventDefault();
            e.stopPropagation();
            dropzone.classList.remove("is-dragover");
        });
    });

    dropzone.addEventListener("drop", function (e) {
        const files = e.dataTransfer && e.dataTransfer.files;
        if (!files || files.length === 0) return;

        const dt = new DataTransfer();
        dt.items.add(files[0]);
        fileInput.files = dt.files;
        validateSelectedFile(files[0]);
    });

    // Cancel confirmation modal
    cancelBtn.addEventListener("click", function () {
        if (!isDirty) {
            window.location.href = "/";
            return;
        }
        cancelModal.classList.add("is-open");
    });

    cancelStayBtn.addEventListener("click", function () {
        cancelModal.classList.remove("is-open");
    });

    // Client-side validation & double-submit protection (server remains authoritative)
    form.addEventListener("submit", function (e) {
        if (isSubmitting) {
            e.preventDefault();
            return;
        }

        let valid = true;

        if (!requestTypeSelect.value) {
            window.ShaktiValidation?.setFieldError("Input.RequestTypeID", "Please select a request type.");
            valid = false;
        }
        if (!companySelect.value) {
            window.ShaktiValidation?.setFieldError("Input.CompanyID", "Please select a company.");
            valid = false;
        }
        if (!moduleSelect.value) {
            window.ShaktiValidation?.setFieldError("Input.ModuleID", "Please select a SAP module.");
            valid = false;
        }
        if (!processSelect.value) {
            window.ShaktiValidation?.setFieldError("Input.ProcessID", "Please select a process.");
            valid = false;
        }
        if (processSelect.value && !hasValidPowerUser) {
            if (!powerUserError.textContent) {
                powerUserError.textContent = "No active Power User is configured for the selected process.";
            }
            valid = false;
        }
        if (companySelect.value && !hasValidHOD) {
            if (!hodError.textContent) {
                hodError.textContent = "No active HOD is configured for the selected organization.";
            }
            valid = false;
        }
        if (remarks && remarks.value.length > MAX_REMARKS_LENGTH) {
            window.ShaktiValidation?.setFieldError("Input.Remarks", "Remarks cannot exceed 500 characters.");
            valid = false;
        }
        if (fileInput.files && fileInput.files[0] && !validateSelectedFile(fileInput.files[0])) {
            valid = false;
        }

        if (!valid) {
            e.preventDefault();
            return;
        }

        isSubmitting = true;
        isDirty = false;
        submitBtn.disabled = true;
        submitBtnLabel.textContent = "Submitting...";
    });
})();
