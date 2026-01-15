document.addEventListener("DOMContentLoaded", async () => {
    // Handle toggle for enabling/disabling badge checkout
    const checkoutToggle = document.getElementById("toggleCheckout");

    if (checkoutToggle) {
        try {
            const response = await fetch("/api/Admin/GetCheckoutEnabled");
            if (!response.ok) throw new Error("Failed to fetch backend setting");

            const data = await response.json();
            checkoutToggle.checked = data.enabled;
            localStorage.setItem("enableCheckout", data.enabled);
        } catch (error) {
            console.warn("Error loading checkout toggle from backend:", error);
            const storedState = localStorage.getItem("enableCheckout");
            checkoutToggle.checked = storedState === "true";
        }

        checkoutToggle.addEventListener("change", async () => {
            const newState = checkoutToggle.checked;

            try {
                const res = await fetch("/api/Admin/SetCheckoutEnabled", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ enabled: newState })
                });

                if (!res.ok) throw new Error("Backend failed to save toggle setting");
                localStorage.setItem("enableCheckout", newState);
            } catch (err) {
                console.error("Failed to update checkout setting:", err);
                alert("Error saving setting. Please try again.");
            }
        });
    }

    // Sign-myself-up button behavior
    const signUpBtn = document.getElementById('signMyselfUp');
    if (signUpBtn) {
        signUpBtn.addEventListener('click', () => {
            window.location.href = "/register/index.html";
        });
    }

    // Load available trainings
    await loadTrainings();
});

async function loadTrainings() {
    const container = document.getElementById("trainingList");

    try {
        const response = await fetch("/api/register/signup");
        const trainings = await response.json();

        trainings.forEach(t => {
            const button = document.createElement("button");
            button.type = "button";
            button.classList.add("training-button");

            const start = new Date(t.start).toLocaleString();
            const end = new Date(t.end).toLocaleString();

            button.innerHTML = `
                <strong>${start} - ${end}</strong><br>
                ${t.name}<br>
                <em>${t.description}</em>
            `;

            button.addEventListener("click", () => {
                const trainingName = encodeURIComponent(t.name);
                const trainingId = encodeURIComponent(t.id);
                window.location.href = `badgeReader/index.html?training-id=${trainingId}&training-name=${trainingName}`;
            });

            container.appendChild(button);
        });
    } catch (err) {
        container.innerHTML = `<p style="color:red;">Failed to load trainings. Please try again.</p>`;
        console.error("Training load error:", err);
    }
}
