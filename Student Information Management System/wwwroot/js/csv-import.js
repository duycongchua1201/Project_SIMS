(() => {
    const root = document.getElementById("csvImport");
    if (!root) return;

    const entityInput = document.getElementById("csvEntity");
    const fileInput = document.getElementById("csvFile");
    const templateLink = document.getElementById("csvTemplate");
    const message = document.getElementById("csvMessage");
    const previewStep = document.getElementById("csvPreviewStep");
    const confirmStep = document.getElementById("csvConfirmStep");
    const resultStep = document.getElementById("csvResultStep");
    const previewButton = document.getElementById("csvPreviewButton");
    const importButton = document.getElementById("csvImportButton");
    let previewAvailable = false;

    const updateTemplateLink = () => {
        const url = new URL(root.dataset.templateUrl, window.location.origin);
        url.searchParams.set("entity", entityInput.value);
        templateLink.href = url.toString();
    };

    const showMessage = (text, kind) => {
        message.textContent = text;
        message.className = `alert alert-${kind} mt-3 mb-0`;
    };

    const clearPreview = () => {
        previewAvailable = false;
        previewStep.classList.add("d-none");
        confirmStep.classList.add("d-none");
        resultStep.classList.add("d-none");
        message.classList.add("d-none");
    };

    const antiforgeryToken = () =>
        document.querySelector('#csvImport input[name="__RequestVerificationToken"]')?.value ?? "";

    const request = async (url, formData) => {
        const response = await fetch(url, {
            method: "POST",
            headers: { "RequestVerificationToken": antiforgeryToken() },
            body: formData
        });
        const payload = await response.json().catch(() => ({}));
        if (!response.ok) throw new Error(payload.message || "Không thể xử lý tệp CSV.");
        return payload;
    };

    const renderPreview = (preview) => {
        const head = document.getElementById("csvPreviewHead");
        const body = document.getElementById("csvPreviewBody");
        head.replaceChildren();
        body.replaceChildren();

        const heading = document.createElement("tr");
        ["Dòng", ...preview.headers, "Trạng thái", "Lỗi"].forEach((label) => {
            const cell = document.createElement("th");
            cell.textContent = label;
            heading.appendChild(cell);
        });
        head.appendChild(heading);

        preview.rows.forEach((row) => {
            const tr = document.createElement("tr");
            tr.className = row.isValid ? (row.exists ? "table-warning" : "table-success") : "table-danger";
            const line = document.createElement("td");
            line.textContent = row.lineNumber;
            tr.appendChild(line);
            preview.headers.forEach((header) => {
                const cell = document.createElement("td");
                cell.textContent = row.values[header] ?? "";
                tr.appendChild(cell);
            });
            const status = document.createElement("td");
            status.textContent = !row.isValid ? "Lỗi" : row.exists ? "Đã tồn tại" : "Hợp lệ";
            tr.appendChild(status);
            const errors = document.createElement("td");
            errors.textContent = row.errors.join("; ");
            tr.appendChild(errors);
            body.appendChild(tr);
        });

        document.getElementById("csvCounts").textContent =
            `Tổng: ${preview.totalRows} · Hợp lệ: ${preview.validRows} · Lỗi: ${preview.errorRows} · Đã tồn tại: ${preview.existingRows}`;
        previewStep.classList.remove("d-none");
        confirmStep.classList.remove("d-none");
        resultStep.classList.add("d-none");
        previewAvailable = true;
    };

    const downloadErrorFile = (name, base64) => {
        const bytes = Uint8Array.from(atob(base64), (character) => character.charCodeAt(0));
        const blob = new Blob([bytes], { type: "text/csv;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement("a");
        anchor.href = url;
        anchor.download = name;
        anchor.click();
        window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    };

    entityInput.addEventListener("change", () => {
        clearPreview();
        updateTemplateLink();
    });
    fileInput.addEventListener("change", clearPreview);

    previewButton.addEventListener("click", async () => {
        if (!fileInput.files.length) {
            showMessage("Chọn tệp CSV trước khi xem trước.", "warning");
            return;
        }

        const formData = new FormData();
        formData.append("entity", entityInput.value);
        formData.append("file", fileInput.files[0]);
        previewButton.disabled = true;
        previewButton.innerHTML = '<span class="spinner-border spinner-border-sm me-1" role="status"></span>Đang kiểm tra...';
        try {
            renderPreview(await request(root.dataset.previewUrl, formData));
            showMessage("Đã kiểm tra xong. Hãy xem lỗi và chọn cách xử lý bản ghi đã tồn tại.", "success");
        } catch (error) {
            clearPreview();
            showMessage(error.message, "danger");
        } finally {
            previewButton.disabled = false;
            previewButton.innerHTML = '<i class="bi bi-eye me-1"></i>Xem trước';
        }
    });

    importButton.addEventListener("click", async () => {
        if (!previewAvailable || !fileInput.files.length) {
            showMessage("Hãy tải tệp lên và xem trước trước khi nhập.", "warning");
            return;
        }

        const formData = new FormData();
        formData.append("entity", entityInput.value);
        formData.append("conflictResolution", document.getElementById("csvConflict").value);
        formData.append("file", fileInput.files[0]);
        importButton.disabled = true;
        importButton.innerHTML = '<span class="spinner-border spinner-border-sm me-1" role="status"></span>Đang nhập...';
        try {
            const result = await request(root.dataset.importUrl, formData);
            const summary = document.createElement("p");
            summary.className = "mb-2";
            summary.textContent =
                `Đã thêm ${result.added}, cập nhật ${result.updated}, bỏ qua ${result.skipped}, lỗi ${result.errorCount}.`;
            const container = document.getElementById("csvResult");
            container.replaceChildren(summary);
            if (result.errorFileBase64 && result.errorFileName) {
                const button = document.createElement("button");
                button.type = "button";
                button.className = "btn btn-outline-danger";
                button.textContent = "Tải CSV các dòng lỗi";
                button.addEventListener("click", () => downloadErrorFile(result.errorFileName, result.errorFileBase64));
                container.appendChild(button);
            }
            resultStep.classList.remove("d-none");
            showMessage("Quá trình nhập đã hoàn tất.", result.errorCount ? "warning" : "success");
        } catch (error) {
            showMessage(error.message, "danger");
        } finally {
            importButton.disabled = false;
            importButton.innerHTML = '<i class="bi bi-upload me-1"></i>Nhập dữ liệu hợp lệ';
        }
    });

    updateTemplateLink();
})();
