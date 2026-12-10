const transferForm = document.querySelector("#transfer-form");
const historyForm = document.querySelector("#history-form");
const createMessage = document.querySelector("#create-message");
const historyMessage = document.querySelector("#history-message");
const historyList = document.querySelector("#history");
const health = document.querySelector("#health");
const themeToggle = document.querySelector("#theme-toggle");
const pagination = document.querySelector("#pagination");
const previousPage = document.querySelector("#previous-page");
const nextPage = document.querySelector("#next-page");
const pageInfo = document.querySelector("#page-info");
const pageSize = 8;
let transfers = [];
let currentPage = 1;
let historyRequest = 0;
let pendingTransferKey = null;

function setTheme(isDark) {
    document.body.classList.toggle("dark", isDark);
    themeToggle.textContent = isDark ? "☀ Light" : "☾ Dark";
    themeToggle.setAttribute("aria-label", isDark ? "Switch to light mode" : "Switch to dark mode");
    try {
        localStorage.setItem("transfer-theme", isDark ? "dark" : "light");
    } catch {
        // The toggle still works when browser storage is unavailable.
    }
}

try {
    setTheme(localStorage.getItem("transfer-theme") === "dark");
} catch {
    setTheme(false);
}

themeToggle.addEventListener("click", () => {
    setTheme(!document.body.classList.contains("dark"));
});

function showMessage(element, message, isError = false) {
    element.textContent = message;
    element.classList.toggle("error", isError);
}

async function request(url, options) {
    const response = await fetch(url, options);
    const data = await response.json().catch(() => null);

    if (!response.ok) {
        throw new Error(data?.error || data?.title || "Request failed. Please try again.");
    }

    return data;
}

async function checkHealth() {
    try {
        await request("/health");
        health.textContent = "● Database connected";
    } catch {
        health.textContent = "● Database unavailable";
    }
}

transferForm.addEventListener("input", () => {
    pendingTransferKey = null;
});

transferForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const button = transferForm.querySelector("button");
    button.disabled = true;
    showMessage(createMessage, "Creating transfer...");

    const customerId = Number(transferForm.elements.customerId.value);
    const recipientId = Number(transferForm.elements.recipientId.value);
    const amount = Number(transferForm.elements.amount.value);

    try {
        pendingTransferKey ??= crypto.randomUUID();
        const transfer = await request("/transfers", {
            method: "POST",
            headers: { "Content-Type": "application/json", "Idempotency-Key": pendingTransferKey },
            body: JSON.stringify({ customerId, recipientId, amount })
        });
        pendingTransferKey = null;
        showMessage(createMessage,
            `Transfer #${transfer.id} created. Fee: $${transfer.fee.toFixed(2)} · Total: $${transfer.total.toFixed(2)}`);
        historyForm.elements.customerId.value = customerId;
        historyForm.elements.status.value = "";
        await loadHistory();
    } catch (error) {
        showMessage(createMessage, error.message, true);
    } finally {
        button.disabled = false;
    }
});

historyForm.addEventListener("submit", (event) => {
    event.preventDefault();
    loadHistory();
});

historyForm.elements.status.addEventListener("change", () => {
    if (historyForm.reportValidity()) {
        loadHistory();
    }
});

previousPage.addEventListener("click", () => {
    if (currentPage > 1) {
        currentPage--;
        renderHistory();
    }
});

nextPage.addEventListener("click", () => {
    if (currentPage < Math.ceil(transfers.length / pageSize)) {
        currentPage++;
        renderHistory();
    }
});

async function loadHistory(keepPage = false) {
    const customerId = Number(historyForm.elements.customerId.value);
    const status = historyForm.elements.status.value;
    const filter = status ? `?status=${encodeURIComponent(status)}` : "";
    const requestNumber = ++historyRequest;
    showMessage(historyMessage, "Loading transfers...");
    historyList.replaceChildren();
    pagination.hidden = true;

    try {
        const result = await request(`/customers/${customerId}/transfers${filter}`);
        if (requestNumber !== historyRequest) return;
        transfers = result;
        if (!keepPage) currentPage = 1;
        showMessage(historyMessage, "");
        renderHistory();
    } catch (error) {
        if (requestNumber === historyRequest) {
            showMessage(historyMessage, error.message, true);
        }
    }
}

function renderHistory() {
    historyList.replaceChildren();
    if (transfers.length === 0) {
        pagination.hidden = true;
        const empty = document.createElement("p");
        empty.className = "empty";
        empty.textContent = "No transfers found for this customer.";
        historyList.append(empty);
        return;
    }

    const totalPages = Math.ceil(transfers.length / pageSize);
    currentPage = Math.min(currentPage, totalPages);
    const start = (currentPage - 1) * pageSize;
    const pageTransfers = transfers.slice(start, start + pageSize);
    pagination.hidden = totalPages <= 1;
    previousPage.disabled = currentPage === 1;
    nextPage.disabled = currentPage === totalPages;
    pageInfo.textContent = `Page ${currentPage} of ${totalPages}`;

    for (const transfer of pageTransfers) {
        const row = document.createElement("div");
        row.className = "transfer";
        const details = document.createElement("div");
        const title = document.createElement("div");
        title.className = "transfer-title";
        title.textContent = `Transfer #${transfer.id} · Recipient ${transfer.recipientId}`;
        const description = document.createElement("div");
        description.className = "transfer-detail";
        description.textContent = `Amount: $${transfer.amount.toFixed(2)} · Fee: $${transfer.fee.toFixed(2)} · Total: $${transfer.total.toFixed(2)}`;
        details.append(title, description);

        const side = document.createElement("div");
        side.className = "transfer-side";
        const state = document.createElement("div");
        state.className = "status";
        state.textContent = transfer.status;
        side.append(state);

        if (transfer.status === "PENDING") {
            const cancel = document.createElement("button");
            cancel.type = "button";
            cancel.className = "cancel";
            cancel.textContent = "Cancel transfer";
            cancel.addEventListener("click", async () => {
                cancel.disabled = true;
                try {
                    await request(`/transfers/${transfer.id}/cancel`, { method: "PATCH" });
                    await loadHistory(true);
                } catch (error) {
                    showMessage(historyMessage, error.message, true);
                    cancel.disabled = false;
                }
            });
            side.append(cancel);
        }

        row.append(details, side);
        historyList.append(row);
    }
}

checkHealth();
loadHistory();
