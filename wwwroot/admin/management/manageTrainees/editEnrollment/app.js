document.addEventListener("DOMContentLoaded", () => {
    const jobTitleDropdown = document.getElementById("filterJobTitle");
    const enrollmentFilter = document.getElementById("filterEnrollment");
    const partyFilter = document.getElementById("filterParty");
    const searchInput = document.getElementById("searchInput");
    const applyFiltersBtn = document.getElementById("applyFilters");
    const tableBody = document.querySelector("#TraineeTable tbody");

    function loadJobTitles() {
        fetch("/api/admin/job-titles")
            .then(res => res.json())
            .then(titles => {
                jobTitleDropdown.innerHTML = '<option value="">--All--</option>';
                titles.forEach(title => {
                    const opt = document.createElement("option");
                    opt.value = title;
                    opt.textContent = title;
                    jobTitleDropdown.appendChild(opt);
                });
            });
    }

    function loadTrainees() {
        const params = new URLSearchParams({
            party: partyFilter.value,
            jobTitle: jobTitleDropdown.value,
            isEnrolled: enrollmentFilter.value,
            search: searchInput.value.trim()
        });

        fetch(`/api/admin/editable-trainees?${params.toString()}`)
            .then(res => res.json())
            .then(data => {
                tableBody.innerHTML = "";
                data.forEach(t => {
                    const row = document.createElement("tr");
                    row.innerHTML = `
                        <td><input type="text" value="${t.id}" /></td>
                        <td><input type="text" value="${t.userName}" class="edit-username" /></td>
                        <td><input type="email" value="${t.email}" class="edit-email" /></td>
                        <td>
                            <select class="edit-enrolled">
                                <option value="true" ${t.isEnrolled ? "selected" : ""}>Yes</option>
                                <option value="false" ${!t.isEnrolled ? "selected" : ""}>No</option>
                            </select>
                        </td>
                        <td><input type="text" value="${t.jobTitle}" class="edit-jobTitle" /></td>
                        <td><input type="text" value="${t.party}" class="edit-party" /></td>
                        <td>
                            <button class="save-btn">Save</button>
                            <button class="delete-btn" style="margin-left:5px; background-color:darkred; color:white;">Delete</button>
                        </td>
                    `;

                    row.setAttribute("data-original-id", t.id);

                    // Save button logic
                    row.querySelector(".save-btn").addEventListener("click", () => {
                        const updated = {
                            OriginalId: row.getAttribute("data-original-id"),
                            NewId: row.querySelector("td:nth-child(1) input").value.trim(),
                            UserName: row.querySelector(".edit-username").value.trim(),
                            Email: row.querySelector(".edit-email").value.trim(),
                            IsEnrolled: row.querySelector(".edit-enrolled").value === "true",
                            JobTitle: row.querySelector(".edit-jobTitle").value.trim(),
                            Party: row.querySelector(".edit-party").value.trim()
                        };

                        fetch("/api/admin/update-trainee", {
                            method: "POST",
                            headers: {
                                "Content-Type": "application/json"
                            },
                            body: JSON.stringify(updated)
                        })
                            .then(res => {
                                if (!res.ok) throw new Error("Update failed");
                                return res.text();
                            })
                            .then(msg => alert("✅ " + msg))
                            .catch(err => alert("❌ " + err.message));
                    });

                    // Delete button logic
                    row.querySelector(".delete-btn").addEventListener("click", () => {
                        const confirmed = confirm(`Are you sure you want to delete trainee ${t.userName} (${t.email})? This cannot be undone.`);
                        if (!confirmed) return;

                        fetch(`/api/admin/delete-trainee/${t.id}`, {
                            method: "DELETE"
                        })
                            .then(res => {
                                if (!res.ok) throw new Error("Delete failed");
                                return res.text();
                            })
                            .then(msg => {
                                alert("✅ " + msg);
                                row.remove();
                            })
                            .catch(err => alert("❌ " + err.message));
                    });

                    tableBody.appendChild(row);
                });
            })
            .catch(err => {
                tableBody.innerHTML = "<tr><td colspan='7'>Failed to load trainees: " + err.message + "</td></tr>";
            });
    }

    applyFiltersBtn.addEventListener("click", loadTrainees);
    loadJobTitles();
    loadTrainees();
});
