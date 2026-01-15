document.addEventListener("DOMContentLoaded", function () {
    let emailList = [];

    function loadUnenrolledTrainees(url = '/api/admin/get-unenrolled-trainees', searchText = "") {
        fetch(url)
            .then(response => {
                if (!response.ok) throw new Error("Failed to load unenrolled trainees.");
                return response.json();
            })
            .then(unenrolled => {
                const ul = document.getElementById("unenrolledList");
                ul.innerHTML = ""; // clear previous
                emailList = []; // reset emails

                // Client-side filtering for search
                const filtered = unenrolled.filter(user => {
                    if (!searchText) return true;
                    const lowered = searchText.toLowerCase();
                    return (
                        user.userName.toLowerCase().includes(lowered) ||
                        user.email.toLowerCase().includes(lowered)
                    );
                });

                filtered.forEach(user => {
                    const li = document.createElement("li");
                    const link = document.createElement("a");

                    const fullName = user.userName.replace('.', ' ');
                    link.href = "/register/index.html?traineeId=" + user.id;
                    link.textContent = `${fullName}`;
                    link.className = "btn-link";

                    li.appendChild(link);
                    ul.appendChild(li);
                    emailList.push(user.email);
                });

                console.log("Filtered emails:", emailList);
            })
            .catch(error => {
                document.getElementById("unenrolledList").innerHTML =
                    `<p style="color:red;">Error loading unenrolled users: ${error.message}</p>`;
            });
    }

    function loadJobTitles() {
        fetch('/api/admin/job-titles')
            .then(response => {
                if (!response.ok) throw new Error("Failed to load job titles.");
                return response.json();
            })
            .then(jobTitles => {
                const jobTitleSelect = document.getElementById("filterJobTitle");
                jobTitles.forEach(title => {
                    const option = document.createElement("option");
                    option.value = title;
                    option.textContent = title;
                    jobTitleSelect.appendChild(option);
                });
            })
            .catch(err => {
                console.error("Error loading job titles:", err.message);
            });
    }



    document.getElementById("applyFilters").addEventListener("click", function () {
        const party = document.getElementById("filterParty").value;
        const jobTitle = document.getElementById("filterJobTitle").value;
        const searchText = document.getElementById("searchInput").value;

        const url = `/api/admin/filter-trainees?${party ? `party=${party}&` : ""}${jobTitle ? `jobTitle=${encodeURIComponent(jobTitle)}&` : ""}`.slice(0, -1);
        loadUnenrolledTrainees(url, searchText);
    });

    document.getElementById("searchInput").addEventListener("keydown", function (e) {
        if (e.key === "Enter") {
            document.getElementById("applyFilters").click();
        }
    });


    document.getElementById("sendEmail").addEventListener("click", function () {
        if (emailList.length === 0) {
            alert("No users to email!");
            return;
        }

        const confirmSend = confirm(`Are you sure you want to send a reminder email to ${emailList.length} unenrolled user(s)?`);
        if (!confirmSend) return;
        const emailBody = `
            <p>Hello,</p>

            <p>Our records show that you haven’t yet registered for the <strong>2025 Summer Training Series</strong>. To ensure you're up to date on all required sessions, please register by <strong>COB July 8th</strong>.</p>

            <p>You can view the full training calendar and register here: 
                <a href="trainings.ohiohouse.gov" style="color: #1a65c0; text-decoration: underline;">View & Register</a>
            </p>

            <p>If you believe this is an error or you’ve already signed up, please reply to this email and we’ll double-check for you.</p>

            <br/>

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

        fetch("/api/admin/send-reminder-email", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                recipients: emailList,
                subject: "Action Needed: Register for Upcoming Summer Training Series",
                body: emailBody,
                isAdmin: true
            })
        })
            .then(res => {
                if (!res.ok) throw new Error("Email failed.");
                return res.text();
            })
            .then(msg => alert(msg))
            .catch(err => alert("Error sending email: " + err.message));
    });

    // Load all unenrolled by default
    loadUnenrolledTrainees();
    loadJobTitles();
});