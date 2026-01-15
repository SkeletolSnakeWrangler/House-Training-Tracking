const DEFAULT_MAX_CAPACITY = 999999;

function loadTrainings() {
    fetch('/api/admin/trainings')
        .then(r => r.json())
        .then(trainings => {
            const tbody = document.querySelector('#trainingTable tbody');
            tbody.innerHTML = "";
            trainings.forEach(t => {
                const row = document.createElement('tr');
                row.innerHTML = `
                                    <td data-label="ID">${t.id}</td>
                                    <td data-label="Name"><input type="text" value="${t.name}" data-field="name"></td>
                                    <td data-label="Description"><input type="text" value="${t.description}" data-field="description"></td>
                                    <td data-label="Start"><input type="datetime-local" value="${toDatetimeLocal(t.startDateTime)}" data-field="startDateTime"></td>
                                    <td data-label="End"><input type="datetime-local" value="${toDatetimeLocal(t.endDateTime)}" data-field="endDateTime"></td>
                                    <td data-label="Location"><input type="text" value="${t.location || ''}" data-field="location"></td>
                                    <td data-label="MaxCapacity"><input type="number"  value="${t.maxCapacity === DEFAULT_MAX_CAPACITY ? '' : t.maxCapacity || ''}" data-field="maxcapacity"></td>
                                    <td data-label="Actions">
                                        <button class="saveBtn">Save</button>
                                        <button class="delBtn">Delete</button>
                                        <button class="postBtn">View Report</button>
                                        <button class="csvBtn">Print CSV</button>
                                        <button class="sndEML">Send Reminder Email</button>
                                    </td>
                                `;

                const reportRow = document.createElement('tr');
                reportRow.classList.add("report-row");
                reportRow.style.display = "none";
                reportRow.innerHTML = `<td colspan="6"><div class="report-content">Loading...</div></td>`;

                tbody.appendChild(row);
                tbody.appendChild(reportRow);

                row.querySelector('.saveBtn').onclick = () => saveTraining(t.id, row);
                row.querySelector('.delBtn').onclick = () => deleteTraining(t.id);
                row.querySelector('.postBtn').onclick = () => toggleReport(t.id, reportRow);
                row.querySelector('.csvBtn').onclick = () => downloadCsv(t.id, t.name);
                row.querySelector('.sndEML').onclick = () => sendEmailReminder(t.id, t.name, t.startDateTime);
            });

        });
}

function loadMandatorySessions() {
    fetch('/api/admin/trainings')
        .then(res => res.json())
        .then(trainings => {
            const tbody = document.querySelector('#mandatoryTable tbody');
            tbody.innerHTML = "";

            trainings
                .filter(t => t.name.includes("MANDATORY"))
                .forEach(t => {
                    const row = document.createElement('tr');
                    row.innerHTML = `
                            <td>${t.name}</td>
                            <td>${new Date(t.startDateTime).toLocaleString()}</td>
                            <td>${new Date(t.endDateTime).toLocaleString()}</td>
                        `;
                    row.onclick = () => {
                        if (confirm(`Delete mandatory session:\n${t.name} @ ${new Date(t.startDateTime).toLocaleString()}?`)) {
                            fetch(`/api/admin/trainings/${t.id}`, { method: "DELETE" })
                                .then(res => {
                                    if (res.ok) loadMandatorySessions();
                                    else alert("Delete failed");
                                });
                        }
                    };
                    tbody.appendChild(row);
                });
        });
}

function toDatetimeLocal(dateStr) {
    const d = new Date(dateStr);
    d.setMinutes(d.getMinutes() - d.getTimezoneOffset()); // adjust for local time
    return d.toISOString().slice(0, 16); // correct local-friendly format
}


function saveTraining(id, row) {
    const maxCapInput = row.querySelector('[data-field="maxcapacity"]').value.trim();

    const data = {
        name: row.querySelector('[data-field="name"]').value,
        description: row.querySelector('[data-field="description"]').value,
        startDateTime: row.querySelector('[data-field="startDateTime"]').value,
        endDateTime: row.querySelector('[data-field="endDateTime"]').value,
        location: row.querySelector('[data-field="location"]').value,
        maxCapacity: maxCapInput === "" ? DEFAULT_MAX_CAPACITY : parseInt(maxCapInput)
    };

    fetch('/api/admin/trainings/' + id, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(data)
    })
        .then(res => res.ok ? loadTrainings() : alert("Save failed"));
}


function deleteTraining(id) {
    if (!confirm("Are you sure you want to delete this training?")) return;
    fetch('/api/admin/trainings/' + id, { method: 'DELETE' })
        .then(res => res.ok ? loadTrainings() : alert("Delete failed"));
}

function postTrainingReport(id) {
    fetch(`/api/BadgeReader/report/${id}`)
        .then(res => res.json())
        .then(report => {
            const container = document.getElementById('trainingReportContainer');
            if (report.length === 0) {
                container.innerHTML = "<p>No trainees found for this training.</p>";
                return;
            }

            const table = document.createElement('table');
            table.className = 'report-table';
            table.innerHTML = `
                                        <thead>
                                            <tr>
                                                <th>Full Name</th>
                                                <th>Username</th>
                                                <th>Status</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            ${report.map(r => `
                                                <tr>
                                                    <td>${r.fullName}</td>
                                                    <td>${r.userName}</td>
                                                    <td class="${r.isCompleted ? 'checked-in-status' : 'not-checked-in-status'}">
                                                                ${r.isCompleted ? 'Checked In' : 'Not Checked In'}
                                                    </td>

                                                </tr>`).join('')}
                                        </tbody>
                                    `;
            container.innerHTML = "";
            container.appendChild(table);
        })
        .catch(err => {
            console.error(err);
            document.getElementById('trainingReportContainer').innerHTML = "<p>Error loading report.</p>";
        });
}

function toggleReport(trainingId, reportRow) {
    const contentDiv = reportRow.querySelector('.report-content');

    if (reportRow.style.display === "none") {
        // Expand and load content
        reportRow.style.display = "table-row";
        fetch(`/api/BadgeReader/report/${trainingId}`)
            .then(res => res.json())
            .then(report => {
                if (report.length === 0) {
                    contentDiv.innerHTML = "<p>No trainees enrolled in this training.</p>";
                    return;
                }

                let html = `<table border="1" width="100%">
                            <thead>
                                <tr>
                                    <th>Full Name</th>
                                    <th>Username</th>
                                    <th>Status</th>
                                </tr>
                            </thead>
                            <tbody>
                                ${report.map(r => {
                    const statusText = r.isCompleted
                        ? (r.isLate ? "Checked In (Late)" : "Checked In")
                        : "Not Checked In";

                    const statusClass = r.isCompleted
                        ? (r.isLate ? "late-checkin-status" : "checked-in-status")
                        : "not-checked-in-status";

                    return `
                            <tr>
                                <td>${r.fullName}</td>
                                <td>${r.userName}</td>
                                <td class="${statusClass}">${statusText}</td>
                            </tr>
                        `;
                }).join('')}
                            </tbody>
                        </table>`;

                contentDiv.innerHTML = html;
            })
            .catch(err => {
                console.error("Error fetching report:", err);
                contentDiv.innerHTML = "<p>Error loading report.</p>";
            });

    } else {
        // Collapse
        reportRow.style.display = "none";
    }
}

async function loadMandatoryTypes() {
    const dropdown = document.getElementById("mandatoryTypeDropdown");
    const response = await fetch('/api/admin/mandatory-training-types');
    const types = await response.json();

    types.forEach(type => {
        const opt = document.createElement("option");
        opt.value = type;
        opt.textContent = type;
        dropdown.appendChild(opt);
    });
}

function downloadCsv(trainingId, trainingName) {
    fetch(`/api/admin/export-training/${trainingId}`)
        .then(response => response.blob())
        .then(blob => {
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement("a");
            a.href = url;
            a.download = `${trainingName.replace(/[^a-z0-9]/gi, '_')}_Report.csv`;
            document.body.appendChild(a);
            a.click();
            a.remove();
        })
        .catch(err => {
            console.error("CSV download failed:", err);
            alert("Failed to export CSV.");
        });
}


document.getElementById('addBtn').onclick = () => {
    // Add empty row for new training
    const tbody = document.querySelector('#trainingTable tbody');
    const row = document.createElement('tr');
    row.innerHTML = `
                                    <td>—</td>
                                    <td><input type="text" data-field="name"></td>
                                    <td><input type="text" data-field="description"></td>
                                    <td><input type="datetime-local" data-field="startDateTime"></td>
                                    <td><input type="datetime-local" data-field="endDateTime"></td>
                                    <td><input type="text" data-field="location"></td>
                                    <td><button class="addSaveBtn">Save</button></td>
                                `;
    tbody.prepend(row);
    row.querySelector('.addSaveBtn').onclick = () => {
        const data = {
            name: row.querySelector('[data-field="name"]').value,
            description: row.querySelector('[data-field="description"]').value,
            startDateTime: row.querySelector('[data-field="startDateTime"]').value,
            endDateTime: row.querySelector('[data-field="endDateTime"]').value
        };
        fetch('/api/admin/trainings', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        })
            .then(res => res.ok ? loadTrainings() : alert("Add failed"));
    };
};

document.getElementById("addMandatorySessionBtn").onclick = () => {
    const baseName = document.getElementById("mandatoryTypeDropdown").value;
    const start = document.getElementById("newStartDate").value;
    const end = document.getElementById("newEndDate").value;

    if (!baseName || !start || !end) {
        alert("Please fill out all fields.");
        return;
    }

    const newTraining = {
        name: `${baseName} | ${new Date(start).toLocaleDateString()}`,
        description: "Required training session",
        startDateTime: start,
        endDateTime: end
    };

    fetch('/api/admin/trainings', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(newTraining)
    })
        .then(res => res.ok ? loadTrainings() : alert("Failed to add session."));
    location.reload();
};

function sendEmailReminder(trainingId, trainingName, startDateTime) {
    // Step 1: Fetch enrolled emails for this training
    fetch(`/api/admin/enrolled-emails/${trainingId}`)
        .then(res => res.json())
        .then(emailList => {
            if (!emailList.length) {
                alert("No enrolled users found for this training.");
                return;
            }

            // Step 2: Confirm before sending email
            const confirmSend = confirm(`Are you sure you want to send a reminder email to all enrolled users for "${trainingName}"?`);
            if (!confirmSend) {
                return;
            }
            const emailbody2 = `
            <p>Hello,</p>

            <p>This is a friendly reminder that you're registered for the following training:</p>

            <p>
              <strong>${trainingName}</strong><br>
              <em>${startDateTime}</em>
            </p>

            <p>We look forward to seeing you there! Please arrive a few minutes early and bring a pen and paper to take notes.</p>

            <p>If your availability has changed, please use the registration link below to update your status:</p>

            <p>
              <a href="Trainings.ohiohouse.gov" style="color: #1a65c0; text-decoration: underline;">
                Manage Your Registration
              </a>
            </p>

            <!-- Signature block -->
            <table style="width: 100%; max-width: 600px; background-color: #1f2c39; color: white; font-family: Arial, sans-serif; padding: 1em; border-radius: 6px;">
                <tr>
                    <td style="width: 80px;">
                        <img src="cid:ClassicSeal.png" alt="Ohio House Seal" height="75" align="center" />
                    </td>
                    <td style="padding-left: 1em;">
                        <div style="font-size: 1.2em; font-weight: bold;">House Trainings</div>
                        <div>Ohio House of Representatives</div>
                        <div>77 S. High Street | 12th Floor | Columbus, OH 43215</div>
                        <div>O: 614.466.4308 | E: 
                            <a href="mailto:Trainings@ohiohouse.gov" style="color: #73b1ff;">Trainings@ohiohouse.gov</a>
                        </div>
                    </td>
                </tr>
            </table>
            `;


            // Step 3: Compose and send the email
            const subject = `Reminder: Upcoming Training – "${trainingName}"`;
            const body = emailbody2;

            return fetch("/api/admin/send-reminder-email", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    recipients: emailList,
                    subject: subject,
                    body: body
                })
            });
        })
        .then(res => {
            if (res && res.ok) {
                alert("Reminder email sent!");
            } else if (res) {
                throw new Error("Email failed to send.");
            }
        })
        .catch(err => {
            console.error(err);
            alert("Error sending email: " + err.message);
        });
}

document.addEventListener("DOMContentLoaded", () => {
    loadMandatoryTypes();
    loadTrainings();
    loadMandatorySessions();
});
