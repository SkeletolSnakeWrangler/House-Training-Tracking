document.addEventListener("DOMContentLoaded", function () {
    const params = new URLSearchParams(window.location.search);
    const traineeId = params.get("traineeId");
    const isAdminMode = !!traineeId;

    const endpoint = isAdminMode
        ? `/api/admin/get-enrolled-trainings/${traineeId}`
        : `/api/confirmation/get-enrolled-trainings`;

    fetch(endpoint)
        .then(response => {
            if (!response.ok) {
                throw new Error("No trainings found or invalid trainee ID.");
            }
            return response.json();
        })
        .then(trainings => {
            const trainingListDiv = document.getElementById("trainingList");
            if (trainings.length === 0) {
                trainingListDiv.innerHTML = "<p>No trainings found for this user.</p>";
            } else {
                const list = document.createElement("div");
                let optionalIncompleteTrainings = [];

                trainings.forEach(training => {
                    const item = document.createElement('div');
                    const isMandatory = training.name.includes("MANDATORY");

                    if (!isMandatory) {
                        optionalIncompleteTrainings.push(training);
                    }

                    let statusColor, statusText;
                    if (training.isCompleted) {
                        if (training.isLate) {
                            statusColor = 'orange';
                            statusText = '🟠 Checked In (Late)';
                        } else {
                            statusColor = 'green';
                            statusText = '✅ Checked In';
                        }
                    } else {
                        statusColor = 'red';
                        statusText = '❌ Not Checked In';
                    }

                    item.innerHTML = `
                        <strong>${training.name}</strong><br>
                        <em>${training.description}</em><br>
                        <span><strong>Start:</strong> ${new Date(training.startDateTime).toLocaleString()}</span><br>
                        <span><strong>End:</strong> ${new Date(training.endDateTime).toLocaleString()}</span><br>
                        <p style="color:${statusColor}; font-weight:bold;">${statusText}</p>
                        ${isMandatory
                            ? !training.isCompleted
                                ? `
                                    <button class="changeBtn" data-training-id="${training.trainingId}" data-base-name="${training.name.split('|')[0].trim()}">Change Time</button>
                                    ${isAdminMode ? `<button class="removeBtn" data-training-id="${training.trainingId}">Remove</button>` : ``}
                                  `
                                : `<span style="color:gray;">(Cannot change — already checked in)</span>`
                            : !training.isCompleted
                                ? `<button class="removeBtn" data-training-id="${training.trainingId}">Remove</button>`
                                : `<span style="color:gray;">(Cannot remove — already checked in)</span>`
                        }
                        <hr>
                    `;

                    list.appendChild(item);
                });

                trainingListDiv.appendChild(list);
                attachRemoveButtonLogic();
                attachChangeTimeButtonLogic();

                function attachRemoveButtonLogic() {
                    document.querySelectorAll('.removeBtn').forEach(button => {
                        button.addEventListener('click', function () {
                            const trainingId = parseInt(this.getAttribute('data-training-id'));

                            if (!isAdminMode) {
                                if (optionalIncompleteTrainings.length <= 3) {
                                    showErrorModal("You must have at least 3 additonal trainings total. Add another one before removing this.");
                                    return;
                                }
                            }

                            if (!confirm("Are you sure you want to remove this training?")) return;

                            const url = isAdminMode ? '/api/admin/remove-training' : '/api/confirmation/remove-training';
                            const payload = isAdminMode
                                ? { traineeId: parseInt(traineeId), trainingId }
                                : { trainingId };

                            fetch(url, {
                                method: 'POST',
                                headers: { 'Content-Type': 'application/json' },
                                body: JSON.stringify(payload)
                            })
                                .then(response => {
                                    if (!response.ok) throw new Error("Could not remove training.");
                                    return response.text();
                                })
                                .then(msg => {
                                    if (!isAdminMode) {
                                        optionalIncompleteTrainings = optionalIncompleteTrainings.filter(t => t.trainingId !== trainingId);
                                    }
                                    showErrorModal("Training removed successfully!");
                                    this.closest('div').remove();
                                })
                                .catch(err => {
                                    showErrorModal("Error removing training: " + err.message);
                                });
                        });
                    });
                }

                function attachChangeTimeButtonLogic() {
                    document.querySelectorAll('.changeBtn').forEach(button => {
                        button.addEventListener('click', function () {
                            const baseName = this.getAttribute('data-base-name');

                            fetch('/api/admin/trainings')
                                .then(response => response.json())
                                .then(trainings => {
                                    const available = trainings.filter(t => t.name.includes(baseName));

                                    if (available.length === 0) {
                                        showErrorModal("No available sessions found.");
                                        return;
                                    }

                                    const modal = document.createElement('div');
                                    modal.style.position = 'fixed';
                                    modal.style.top = '0';
                                    modal.style.left = '0';
                                    modal.style.width = '100%';
                                    modal.style.height = '100%';
                                    modal.style.backgroundColor = 'rgba(0,0,0,0.5)';
                                    modal.style.display = 'flex';
                                    modal.style.justifyContent = 'center';
                                    modal.style.alignItems = 'center';
                                    modal.style.zIndex = '1000';

                                    const modalContent = document.createElement('div');
                                    modalContent.style.backgroundColor = 'white';
                                    modalContent.style.padding = '2rem';
                                    modalContent.style.borderRadius = '8px';
                                    modalContent.style.textAlign = 'center';

                                    const title = document.createElement('h3');
                                    title.textContent = `Select new session for ${baseName}`;
                                    modalContent.appendChild(title);

                                    const select = document.createElement('select');
                                    select.style.margin = '1rem';
                                    select.appendChild(new Option("-- Select a New Time --", ""));
                                    available.forEach(t => {
                                        const option = new Option(
                                            `${new Date(t.startDateTime).toLocaleString()} - ${new Date(t.endDateTime).toLocaleString()}`,
                                            t.id
                                        );
                                        select.appendChild(option);
                                    });
                                    modalContent.appendChild(select);

                                    const confirmBtn = document.createElement('button');
                                    confirmBtn.textContent = "Confirm Change";
                                    confirmBtn.style.marginRight = '1rem';

                                    const cancelBtn = document.createElement('button');
                                    cancelBtn.textContent = "Cancel";

                                    modalContent.appendChild(confirmBtn);
                                    modalContent.appendChild(cancelBtn);
                                    modal.appendChild(modalContent);
                                    document.body.appendChild(modal);

                                    confirmBtn.addEventListener('click', () => {
                                        const newTrainingId = parseInt(select.value);
                                        if (!newTrainingId) {
                                            showErrorModal("Please select a session.");
                                            return;
                                        }

                                        const payload = {
                                            traineeId: parseInt(traineeId),
                                            newTrainingId: newTrainingId,
                                            baseMandatoryName: baseName
                                        };

                                        fetch('/api/admin/change-mandatory-training', {
                                            method: 'POST',
                                            headers: { 'Content-Type': 'application/json' },
                                            body: JSON.stringify(payload)
                                        })
                                            .then(response => {
                                                if (!response.ok) throw new Error("Could not change session.");
                                                return response.text();
                                            })
                                            .then(msg => {
                                                showErrorModal(msg);
                                                window.location.reload();
                                            })
                                            .catch(err => {
                                                showErrorModal("Error changing session: " + err.message);
                                            });
                                    });

                                    cancelBtn.addEventListener('click', () => {
                                        modal.remove();
                                    });
                                });
                        });
                    });
                }

                function showErrorModal(message) {
                    const existingModal = document.getElementById('errorModal');
                    if (existingModal) existingModal.remove();

                    const modal = document.createElement('div');
                    modal.id = 'errorModal';
                    modal.style.position = 'fixed';
                    modal.style.top = '0';
                    modal.style.left = '0';
                    modal.style.width = '100%';
                    modal.style.height = '100%';
                    modal.style.backgroundColor = 'rgba(0,0,0,0.5)';
                    modal.style.display = 'flex';
                    modal.style.justifyContent = 'center';
                    modal.style.alignItems = 'center';
                    modal.style.zIndex = '1000';

                    const content = document.createElement('div');
                    content.style.backgroundColor = 'white';
                    content.style.padding = '2rem';
                    content.style.borderRadius = '8px';
                    content.style.textAlign = 'center';
                    content.style.maxWidth = '400px';

                    const msg = document.createElement('p');
                    msg.textContent = message;
                    msg.style.color = 'red';
                    msg.style.fontWeight = 'bold';
                    content.appendChild(msg);

                    const closeBtn = document.createElement('button');
                    closeBtn.textContent = 'Close';
                    closeBtn.style.marginTop = '1rem';
                    closeBtn.addEventListener('click', () => modal.remove());
                    content.appendChild(closeBtn);

                    modal.appendChild(content);
                    document.body.appendChild(modal);
                }
            }
        })
        .catch(error => {
            document.getElementById("trainingList").innerHTML =
                `<p style="color:red;">Error loading trainings: ${error.message}</p>`;
        });

    document.getElementById("signUp").addEventListener("click", function () {
        if (traineeId) {
            window.location.href = `/register/index.html?traineeId=${traineeId}`;
        } else {
            window.location.href = "/register/index.html";
        }
    });
});
