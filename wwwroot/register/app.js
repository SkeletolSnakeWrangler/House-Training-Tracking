const params = new URLSearchParams(window.location.search);
const traineeId = params.get("traineeId");
const isAdmin = !!traineeId;

// Dynamic function that loads the trainings for this page to have options for the user to select
async function loadTrainings() {
    const container = document.getElementById("trainingList");

    if (!container) {
        console.error("❌ Element with id 'trainingList' not found in DOM.");
        return;
    }

    container.innerHTML = "<p>Loading trainings...</p>";

    try {
        // Fetch available trainings
        const trainingsResponse = await fetch("/api/register/signup");
        const trainings = await trainingsResponse.json();

        // Filter out limited trainings that are full
        const availableTrainings = trainings.filter(t => {
            if (!t.maxCapacity) return true; // unlimited
            return t.currentCount < t.maxCapacity;
        });

        // Fetch already enrolled trainings
        const enrolledUrl = isAdmin
            ? `/api/admin/get-enrolled-trainings/${traineeId}`
            : `/api/register/get-enrolled-trainings`;

        const enrolledResponse = await fetch(enrolledUrl);

        if (!enrolledResponse.ok) {
            const text = await enrolledResponse.text();
            throw new Error(`Failed to fetch enrolled trainings: ${text || enrolledResponse.status}`);
        }
        const enrolledData = await enrolledResponse.json();


        const enrolledMandatoryBases = new Set();

        enrolledData.forEach(t => {
            if (t.name.includes("MANDATORY")) {
                const baseName = t.name.split("|")[0].trim();
                enrolledMandatoryBases.add(baseName);
            }
        });

        // Group trainings by name if MANDATORY
        const mandatoryGroups = {};
        const regularTrainings = [];

        availableTrainings.forEach(t => {
            if (t.name.includes("MANDATORY")) {
                const baseName = t.name.split("|")[0].trim();
                if (!mandatoryGroups[baseName]) {
                    mandatoryGroups[baseName] = [];
                }
                mandatoryGroups[baseName].push(t);
            } else {
                regularTrainings.push(t);
            }
        });


        // Clear loading message
        container.innerHTML = "";

        // Add grouped mandatory trainings (only if trainee hasn't already signed up)
        for (const [baseName, group] of Object.entries(mandatoryGroups)) {
            if (!enrolledMandatoryBases.has(baseName)) {
                container.appendChild(buildMandatoryDropdown(baseName, group));
            }
        }

        // Add regular trainings
        regularTrainings.forEach(t => {
            container.appendChild(buildTrainingCheckbox(t));
        });

    } catch (error) {
        container.innerHTML = "<p style='color:red'>Error loading trainings. Please try again.</p>";
        console.error("Failed to load trainings:", error);
    }
}

// This function builds the checkbox for optional trainings
function buildTrainingCheckbox(t) {
    const wrapper = document.createElement("div");

    const checkbox = document.createElement("input");
    checkbox.type = "checkbox";
    checkbox.name = "options";
    checkbox.value = t.id;

    const label = document.createElement("label");
    const textContainer = document.createElement("div");
    const name = document.createElement("h3");
    const description = document.createElement("p");
    const date = document.createElement("p");
    const location = document.createElement("p");

    name.textContent = t.name;
    if (t.maxCapacity) {
        const remaining = t.maxCapacity - t.currentCount;
        name.textContent += ` (LIMITED ENROLLMENT: ${remaining} slot${remaining !== 1 ? 's' : ''} left)`;
    }
    description.textContent = t.description;
    date.textContent = `${new Date(t.start).toLocaleString()} - ${new Date(t.end).toLocaleString()}`;
    location.textContent = `Location: ${t.location || 'TBD'}`;

    textContainer.appendChild(name);
    textContainer.appendChild(description);
    textContainer.appendChild(date);
    textContainer.appendChild(location);

    label.appendChild(checkbox);
    label.appendChild(textContainer);
    wrapper.appendChild(label);

    return wrapper;
}

// This function builds the dropdown for each MANDATORY training group
function buildMandatoryDropdown(baseName, group) {
    const wrapper = document.createElement("div");

    const mandatoryText = document.createElement("h3");
    mandatoryText.textContent = `${baseName} (MANDATORY)`;

    const select = document.createElement("select");
    select.id = `selection-${baseName.replace(/\s+/g, '-')}`;
    select.name = "options";
    select.required = true;
    select.appendChild(new Option("-- Select Date/Time --", ""));

    // Add dropdown options
    group.forEach(t => {
        const optionText = `${new Date(t.start).toLocaleString()} - ${new Date(t.end).toLocaleString()}`;
        const option = new Option(optionText, t.id);
        select.appendChild(option);
    });

    const infoList = document.createElement("ul");
    infoList.style.marginTop = "0.5em";
    infoList.style.paddingLeft = "1.2em";
    infoList.style.listStyle = "disc";

    group.forEach(t => {
        const li = document.createElement("ul");
        li.innerHTML = `
            <em>Description:</em> ${t.description}<br>
            <em>Location:</em> ${t.location || 'TBD'}
        `;
        infoList.appendChild(li);
    });

    wrapper.appendChild(mandatoryText);
    wrapper.appendChild(select);
    wrapper.appendChild(infoList);
    wrapper.classList.add('mandatory-wrapper');
    return wrapper;
}



function showErrorModal(message) {
    const modal = document.getElementById("errorModal");
    const modalText = document.getElementById("modalErrorText");
    const closeBtn = document.getElementById("closeModal");

    modalText.textContent = message;
    modal.style.display = "flex";

    closeBtn.onclick = () => {
        modal.style.display = "none";
    };

    window.onclick = (event) => {
        if (event.target === modal) {
            modal.style.display = "none";
        }
    };
}


document.addEventListener("DOMContentLoaded", () => {

    loadTrainings();

    document.getElementById("registrationForm")?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const form = e.target;
        const formData = new FormData(form);

        try {
            const submitUrl = isAdmin
                ? `/api/admin/register-for-trainee/${traineeId}`
                : "/api/register";

            const response = await fetch(submitUrl, {
                method: "POST",
                body: formData
            });


            if (!response.ok) {
                const errorText = await response.text();
                showErrorModal(errorText);
                return;
            }

            if (isAdmin) {
                window.location.href = `/confirmation/index.html?traineeId=${traineeId}`;
            } else {
                window.location.href = "/confirmation/index.html";
            }
        } catch (err) {
            showErrorModal("Something went wrong. Please try again.");
            console.error(err);
        }
    });
});
