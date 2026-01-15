document.addEventListener("DOMContentLoaded", () => {
    function loadEnrolledTrainees(url = '/api/admin/enrolled-trainees', searchText = "") {
        fetch(url)
            .then(res => res.json())
            .then(trainees => {
                const list = document.getElementById("traineeList");
                list.innerHTML = "";

                const filtered = trainees.filter(t => {
                    if (!searchText) return true;
                    const lowered = searchText.toLowerCase();
                    return (
                        t.userName.toLowerCase().includes(lowered) ||
                        (t.email && t.email.toLowerCase().includes(lowered))
                    );
                });

                filtered.forEach(t => {
                    const li = document.createElement("li");
                    const link = document.createElement("a");
                    link.href = "/checkEnrollment/index.html?traineeId=" + t.id;
                    link.textContent = t.userName;
                    li.appendChild(link);
                    list.appendChild(li);
                });
            })
            .catch(err => {
                document.getElementById("traineeList").innerHTML =
                    `<p style="color:red;">Failed to load trainees: ${err.message}</p>`;
            });
    }

    fetch('/api/admin/job-titles')
        .then(res => res.json())
        .then(jobTitles => {
            const filterSelect = document.getElementById("filterJobTitle");
            jobTitles.forEach(title => {
                const opt = document.createElement("option");
                opt.value = title;
                opt.textContent = title;
                filterSelect.appendChild(opt);
            });
        })
        .catch(err => {
            console.error("Failed to load filter job titles:", err);
        });

    document.getElementById("chkEnrollments").addEventListener("click", function () {
        window.location.href = "changeEnrollment/index.html";
    });

    document.getElementById("editTrainee").addEventListener("click", function () {
        window.location.href = "editEnrollment/index.html";
    });

    document.getElementById("newTrainee").addEventListener("click", function () {
        const container = document.getElementById("newTraineeFormContainer");

        if (container.style.display === "block") return;

        container.style.display = "block";
        container.innerHTML = `
            <h3>Enter New Trainee Info</h3>
            <label>Badge ID: <input type="number" id="newID" /><label><br /> 
            <label>Username: <input type="text" id="newUsername" /></label><br />
            <label>Email: <input type="email" id="newEmail" /></label><br />
            <label>Job Title:
                <select id="newJobTitle">
                    <option value="">Loading job titles...</option>
                </select>
            </label><br />
            <label>Party:
                <select id="newParty">
                    <option value="Republican">Republican</option>
                    <option value="Democrat">Democrat</option>
                </select>
            </label><br />
            <button id="submitNewTrainee">Submit Trainee</button>
            <p id="traineeSubmitMsg"></p>
        `;

        fetch('/api/admin/job-titles')
            .then(res => res.json())
            .then(jobTitles => {
                const jobSelect = document.getElementById("newJobTitle");
                jobSelect.innerHTML = '<option value="">Select a Job Title</option>';
                jobTitles.forEach(title => {
                    const opt = document.createElement("option");
                    opt.value = title;
                    opt.textContent = title;
                    jobSelect.appendChild(opt);
                });
            })
            .catch(err => {
                document.getElementById("newJobTitle").innerHTML =
                    '<option value="">❌ Failed to load titles</option>';
                console.error("Failed to load job titles:", err);
            });


        document.getElementById("submitNewTrainee").addEventListener("click", function () {
            const trainee = {
                Id: document.getElementById("newID").value.trim(),
                UserName: document.getElementById("newUsername").value.trim(),
                Email: document.getElementById("newEmail").value.trim(),
                JobTitle: document.getElementById("newJobTitle").value.trim(),
                Party: document.getElementById("newParty").value,
                isEnrolled: false
            };

            if (!trainee.Id || !trainee.UserName || !trainee.Email || !trainee.JobTitle) {
                document.getElementById("traineeSubmitMsg").textContent = "❌ Please fill out all required fields.";
                return;
            }

            fetch('/api/admin/add-trainee', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(trainee)
            })
                .then(res => {
                    if (res.ok) {
                        document.getElementById("traineeSubmitMsg").textContent = "✅ Trainee successfully added!";
                        document.getElementById("newID").value = "";
                        document.getElementById("newUsername").value = "";
                        document.getElementById("newEmail").value = "";
                        document.getElementById("newJobTitle").value = "";
                        document.getElementById("newParty").value = "Republican";

                        return fetch('/api/admin/enrolled-trainees')
                            .then(response => response.json())
                            .then(trainees => {
                                const list = document.getElementById("traineeList");
                                list.innerHTML = "";
                                trainees.forEach(t => {
                                    const li = document.createElement("li");
                                    const link = document.createElement("a");
                                    link.href = "/checkEnrollment/index.html?traineeId=" + t.id;
                                    link.textContent = t.userName;
                                    li.appendChild(link);
                                    list.appendChild(li);
                                });
                            });
                    } else {
                        throw new Error("Server returned an error");
                    }
                })
                .catch(err => {
                    document.getElementById("traineeSubmitMsg").textContent = `❌ Error: ${err.message}`;
                });
        });
    });

    fetch('/api/admin/enrolled-trainees')
        .then(response => response.json())
        .then(trainees => {
            console.log("Trainees loaded:", trainees);
            const list = document.getElementById("traineeList");

            trainees.forEach(t => {
                const li = document.createElement("li");
                const link = document.createElement("a");
                link.href = "/checkEnrollment/index.html?traineeId=" + t.id;
                link.textContent = t.userName;
                li.appendChild(link);
                list.appendChild(li);
            });
        })
        .catch(err => {
            document.getElementById("traineeList").innerHTML =
                `<p style="color:red;">Failed to load trainees: ${err.message}</p>`;
        });

    document.getElementById("applyFilters").addEventListener("click", function () {
        const party = document.getElementById("filterParty").value;
        const jobTitle = document.getElementById("filterJobTitle").value;
        const searchText = document.getElementById("searchInput").value;

        const url = `/api/admin/filter-trainees?${party ? `party=${party}&` : ""}${jobTitle ? `jobTitle=${encodeURIComponent(jobTitle)}&` : ""}isEnrolled=true`;
        loadEnrolledTrainees(url, searchText);
    });
});
