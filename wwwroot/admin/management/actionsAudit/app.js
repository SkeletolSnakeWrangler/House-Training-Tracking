document.addEventListener("DOMContentLoaded", () => {
    const traineeBtn = document.getElementById("traineeAudit");
    const adminBtn = document.getElementById("adminAudit");

    traineeBtn?.addEventListener("click", () => exportCsv("/api/audit/trainee", "trainee"));
    adminBtn?.addEventListener("click", () => exportCsv("/api/audit/admin", "admin"));

    loadRecentAuditLogs();
});

async function loadRecentAuditLogs() {
    const traineeTableBody = document.querySelector("#traineeAuditTable tbody");
    const adminTableBody = document.querySelector("#adminAuditTable tbody");

    if (!traineeTableBody || !adminTableBody) {
        console.error("Audit table bodies not found");
        return;
    }

    traineeTableBody.innerHTML = "";
    adminTableBody.innerHTML = "";

    try {
        const res = await fetch("/api/audit/recent", { credentials: "same-origin" });
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        const logs = await res.json();

        if (!Array.isArray(logs) || logs.length === 0) {
            appendEmptyRow(traineeTableBody);
            appendEmptyRow(adminTableBody);
            return;
        }

        for (const log of logs) {
            const tr = document.createElement("tr");

            const userTd = document.createElement("td");
            const actionTd = document.createElement("td");
            const detailsTd = document.createElement("td");
            const tsTd = document.createElement("td");
            const timeEl = document.createElement("time");

            userTd.textContent = log?.user ?? "";
            actionTd.textContent = log?.action ?? "";
            detailsTd.textContent = log?.details ?? "";
            // Optional tooltip for long details
            if (log?.details) detailsTd.title = log.details;

            const date = log?.timestamp ? new Date(log.timestamp) : null;
            const iso = date ? date.toISOString() : "";
            timeEl.setAttribute("datetime", iso);
            timeEl.textContent = date ? date.toLocaleString() : "";
            tsTd.appendChild(timeEl);

            tr.appendChild(userTd);
            tr.appendChild(actionTd);
            tr.appendChild(detailsTd);
            tr.appendChild(tsTd);

            if (log?.userType === "Trainee") {
                traineeTableBody.appendChild(tr);
            } else if (log?.userType === "Admin") {
                adminTableBody.appendChild(tr);
            } else {
                // If userType is missing or unknown, default to trainee table
                traineeTableBody.appendChild(tr);
            }
        }

        // If one table got nothing, show a friendly row
        if (!traineeTableBody.children.length) appendEmptyRow(traineeTableBody);
        if (!adminTableBody.children.length) appendEmptyRow(adminTableBody);

    } catch (err) {
        console.error("Failed to load audit logs", err);
        appendErrorRow(traineeTableBody, "Failed to load trainee audit logs.");
        appendErrorRow(adminTableBody, "Failed to load admin audit logs.");
    }
}

function appendEmptyRow(tbody) {
    const tr = document.createElement("tr");
    const td = document.createElement("td");
    td.colSpan = 4;
    td.textContent = "No recent actions.";
    tr.appendChild(td);
    tbody.appendChild(tr);
}

function appendErrorRow(tbody, msg) {
    const tr = document.createElement("tr");
    const td = document.createElement("td");
    td.colSpan = 4;
    td.textContent = msg;
    tr.appendChild(td);
    tbody.appendChild(tr);
}

async function exportCsv(endpoint, kind) {
    try {
        // Try to fetch as a blob for a seamless download
        const res = await fetch(endpoint, { credentials: "same-origin" });
        // If server forces a redirect to a file, fall back to location navigation
        if (!res.ok || !res.headers.get("content-type")?.includes("text/csv")) {
            window.location.href = endpoint;
            return;
        }
        const blob = await res.blob();
        const filename = `${kind}-audit-${new Date().toISOString().slice(0, 10)}.csv`;
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
    } catch (e) {
        console.error("Export failed, falling back to navigation", e);
        window.location.href = endpoint;
    }
}
