document.addEventListener("DOMContentLoaded", function () {

    async function logTraineeAction(user, action, details) {
        try {
            await fetch("/api/audit/log", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    user: user,
                    userType: "Trainee",
                    action: action,
                    details: details
                })
            });
        } catch (err) {
            console.error("Failed to log audit action", err);
        }
    }

    const list = document.getElementById("trainingList");

    const urlParams = new URLSearchParams(window.location.search);
    const traineeId = urlParams.get("traineeId");
    const traineeUser = sessionStorage.getItem("traineeName") || `Trainee ID ${traineeId}`;
    const apiUrl = traineeId
        ? `/api/confirmation/get-enrolled-trainings?traineeId=${traineeId}`
        : `/api/confirmation/get-enrolled-trainings`;

    // Fetch enrolled trainings and display them
    fetch(apiUrl)
        .then(response => {
            if (response.status === 401) {
                document.body.innerHTML = `
                    <h1>Unauthorized</h1>
                    <p>Please <a href="/login/">log in</a> to view your training confirmation.</p>`;
                throw new Error("Unauthorized");
            }
            if (!response.ok) throw new Error("Failed to fetch trainings");
            return response.json();
        })
        .then(userTrainings => {
            if (!userTrainings || userTrainings.length === 0) {
                list.innerHTML = "<li>You have not enrolled in any trainings yet.</li>";
                return;
            }

            list.innerHTML = "";

            userTrainings.forEach(training => {
                const item = document.createElement("li");
                item.innerHTML = `
                    <strong>${training.name}</strong><br/>
                    ${training.description}<br/>
                    <em>${new Date(training.startDateTime).toLocaleString()} - ${new Date(training.endDateTime).toLocaleString()}</em>
                `;
                list.appendChild(item);
            });
            logTraineeAction(traineeUser, "Registration Complete", `Completed enrollment in ${userTrainings.length} trainings`);
        })
        .catch(error => {
            console.error("Error:", error);
            list.innerHTML = "<li>Error loading trainings.</li>";
        });

    // Send confirmation email
    const sendConfirmation = async () => {
        const payload = traineeId
            ? { traineeId: parseInt(traineeId) }
            : {};

        try {
            const response = await fetch("/api/confirmation/send-confirmation", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify(payload)
            });

            if (!response.ok) {
                const errText = await response.text();
                console.error("❌ Email failed:", errText);
            } else {
                console.log("✅ Confirmation email sent");
                logTraineeAction(traineeUser, "Sent Confirmation Email", "Confirmation email successfully sent");
            }
        } catch (err) {
            console.error("❌ Error sending confirmation email:", err);
            logTraineeAction(traineeUser, "Email Failed", `Error sending confirmation email: ${errText}`);
        }
    };

    // Send email as soon as page loads
    sendConfirmation();

    // Return to login button
    document.getElementById("RetrnToLog")?.addEventListener("click", function () {
        window.location.href = "/login/";
    });
});
