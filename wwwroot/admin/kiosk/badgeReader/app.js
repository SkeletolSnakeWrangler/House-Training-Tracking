let enableCheckout = false;
let trainingId = null;
let badgeInput = null;
let successMessage = null;
let expectedTraineesList = null;

document.addEventListener("DOMContentLoaded", async () => {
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

    const params = new URLSearchParams(window.location.search);
    trainingId = params.get("training-id");
    const trainingName = params.get("training-name");

    const header = document.getElementById("checkinHeader");
    badgeInput = document.getElementById("badgeInput");
    successMessage = document.getElementById("successMessage");
    expectedTraineesList = document.getElementById("expectedTraineesList");

    if (trainingName && header) {
        header.textContent = trainingName;
    }

    if (badgeInput) {
        badgeInput.focus();
    }

    if (trainingId) {
        await fetchExpectedTrainees(trainingId);
    }

    await fetchCheckoutSetting();

    onScan.attachTo(document);
    document.addEventListener("scan", function (sScancode, iQuantity) {
        const scanCode = sScancode.detail.scanCode;
        if (isNaN(parseInt(scanCode))) return;

        logTraineeAction(`ScanCode:${scanCode}`, "Badge Scanned", `Attempted scan for training ID ${trainingId}`);
        handleCheckIn(`/api/BadgeReader/${scanCode}?trainingId=${trainingId}`);
    });

    document.querySelector("button[onclick='manualCheckIn()']")?.addEventListener("click", manualCheckIn);
    document.querySelector("button[onclick='manualCheckOut()']")?.addEventListener("click", manualCheckOut);
});

async function fetchCheckoutSetting() {
    try {
        const res = await fetch("/api/Admin/GetCheckoutEnabled");
        const data = await res.json();
        enableCheckout = data.enabled;

        const label = document.getElementById("checkoutStatusLabel");
        if (label) {
            label.textContent = enableCheckout
                ? "Checkout mode is ENABLED"
                : "Checkout mode is DISABLED";
        }
    } catch (e) {
        console.warn("Failed to fetch checkout setting:", e);
    }
}

async function manualCheckIn() {
    let username = document.getElementById("usernameInput")?.value.trim();
    if (!username) return;

    username = username.toLowerCase();

    try {
        const response = await fetch(`/api/BadgeReader/byUsername/checkin/${username}?trainingId=${trainingId}`, {
            method: "POST"
        });

        if (!response.ok) throw new Error("Failed to check in");

        const data = await response.json();
        await handleResponse(data);
        logTraineeAction(username, "Check-In", `Manual check-in for training ID ${trainingId}`);
    } catch (error) {
        showError("Check-in failed.");
    }

    badgeInput.value = "";
    badgeInput.focus();
}

async function manualCheckOut() {
    if (!enableCheckout) return;

    let username = document.getElementById("usernameInput")?.value.trim();
    if (!username) return;

    username = username.toLowerCase();

    try {
        const response = await fetch(`/api/BadgeReader/byUsername/checkout/${username}?trainingId=${trainingId}`, {
            method: "POST"
        });

        if (!response.ok) throw new Error("Failed to check out");

        const data = await response.json();
        await handleResponse(data);
    } catch (error) {
        showError("Check-out failed.");
        logTraineeAction(username, "Check-In Failed", `Manual check-in failed for training ID ${trainingId}`);
    }

    badgeInput.value = "";
    badgeInput.focus();
}

async function handleCheckIn(apiUrl) {
    try {
        const response = await fetch(apiUrl);

        if (!response.ok) {
            const text = await response.text();
            throw new Error(text || "Unknown error");
        }


        const data = await response.json();
        await handleResponse(data);
    } catch (error) {
        showError(error.message);
    }


    badgeInput.value = "";
    badgeInput.focus();
}

async function fetchExpectedTrainees(trainingId) {
    try {
        const response = await fetch(`/api/BadgeReader/expected/${encodeURIComponent(trainingId)}`);
        if (!response.ok) throw new Error("Could not fetch expected trainees");

        const trainees = await response.json();
        expectedTraineesList.innerHTML = "";

        if (trainees.length === 0) {
            expectedTraineesList.innerHTML = "<li>No one is currently registered for this training.</li>";
        } else {
            trainees.forEach(trainee => {
                const li = document.createElement("li");
                const firstName = trainee.firstName || "[First]";
                const lastName = trainee.lastName || "[Last]";
                const userName = trainee.userName || "[username]";
                li.textContent = `${firstName} ${lastName} (${userName})`;
                expectedTraineesList.appendChild(li);
            });
        }
    } catch (error) {
        expectedTraineesList.innerHTML = `<li>Error loading expected trainees: ${error.message}</li>`;
    }
}

async function handleResponse(data) {
    const fullName = `${data.firstName} ${data.lastName}`;
    const isLate = data.isLate;
    const wasRemoved = data.removed;

    successMessage.textContent = wasRemoved
        ? `${fullName} has been checked OUT.`
        : `${fullName} has been checked in${isLate ? " (Unregistered)" : ""}`;
    successMessage.style.color = wasRemoved ? "black" : isLate ? "orange" : "green";
    successMessage.style.display = "block";

    const listItems = Array.from(expectedTraineesList.getElementsByTagName("li"));
    const matchingItem = listItems.find(li =>
        li.textContent.toLowerCase().includes(data.firstName.toLowerCase()) &&
        li.textContent.toLowerCase().includes(data.lastName.toLowerCase())
    );

    if (matchingItem) {
        matchingItem.classList.remove("not-checked-in", "checked-out", "late-checkin");
        if (wasRemoved && enableCheckout) {
            matchingItem.classList.add("not-checked-in");
        } else {
            matchingItem.classList.add("checked-in");
            expectedTraineesList.removeChild(matchingItem);
            expectedTraineesList.insertBefore(matchingItem, expectedTraineesList.firstChild);
        }
    } else {
        const lateList = document.getElementById("unregisteredList");
        const unregItems = Array.from(lateList.getElementsByTagName("li"));
        const matchingUnreg = unregItems.find(li =>
            li.textContent.toLowerCase() === fullName.toLowerCase()
        );

        if (matchingUnreg) {
            matchingUnreg.classList.remove("late-checkin", "checked-out");
            if (wasRemoved && enableCheckout) {
                matchingUnreg.classList.add("checked-out");
                matchingUnreg.style.color = "black";
            } else {
                matchingUnreg.classList.add("late-checkin");
                matchingUnreg.style.color = "orange";
            }
        } else if (!wasRemoved) {
            const li = document.createElement("li");
            li.classList.add("late-checkin");
            li.textContent = fullName;
            document.getElementById("unregisteredList").appendChild(li);
        }
    }
    const action = wasRemoved ? "Check-Out" : "Check-In";
    const details = wasRemoved
        ? `Checked OUT of training ID ${trainingId}`
        : `Checked IN to training ID ${trainingId}${isLate ? " (Unregistered)" : ""}`;
    logTraineeAction(data.userName, action, details);
}

function showError(message) {
    successMessage.textContent = message;
    successMessage.style.color = "red";
    successMessage.style.display = "block";
}
