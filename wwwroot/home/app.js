// Home Page JavaScript - Unified navigation with role-based access
document.addEventListener("DOMContentLoaded", async () => {
    // Get user role and display appropriate navigation
    await initializeHomePage();

    // Set up navigation button handlers
    setupNavigationHandlers();

    // Load default year content (2025)
    await loadYearContent(2025);
});

// Initialize the home page by fetching user role and configuring UI
async function initializeHomePage() {
    try {
        const roleResponse = await fetch('/api/home', {
            credentials: 'same-origin'
        });

        if (!roleResponse.ok) {
            console.error('Failed to get user role');
            window.location.href = '/login';
            return;
        }

        const roleData = await roleResponse.json();

        // Check if user needs to be redirected (not logged in or different landing)
        if (roleData.url && roleData.url !== '/home' && roleData.url !== window.location.pathname) {
            // User should be somewhere else, redirect
            console.log(`Redirecting to ${roleData.url}`);
            window.location.href = roleData.url;
            return;
        }

        // Determine role from session
        const userRole = await getUserRole();
        configureUIForRole(userRole);

    } catch (error) {
        console.error('Error initializing home page:', error);
        // Fallback: hide admin menu by default
        hideAdminMenu();
    }
}

// Fetch the current user's role from the session
async function getUserRole() {
    try {
        const response = await fetch('/api/user/role', {
            credentials: 'same-origin'
        });

        if (response.ok) {
            const data = await response.json();
            return data.role || 'trainee'; // Default to trainee if no role
        }
    } catch (error) {
        console.warn('Could not fetch user role, defaulting to trainee');
    }

    return 'trainee';
}

/**
 * Configure the UI based on user role
 */
function configureUIForRole(role) {
    const adminOptionWrapper = document.getElementById('adminOptionWrapper');

    if (role === 'admin' || role === 'kiosk') {
        // Show admin menu option
        if (adminOptionWrapper) {
            adminOptionWrapper.style.display = 'list-item';
        }
    } else {
        // Hide admin menu for regular trainees
        hideAdminMenu();
    }

    console.log(`UI configured for role: ${role}`);
}

/**
 * Hide the admin menu option
 */
function hideAdminMenu() {
    const adminOptionWrapper = document.getElementById('adminOptionWrapper');
    if (adminOptionWrapper) {
        adminOptionWrapper.style.display = 'none';
    }
}

/**
 * Set up click handlers for navigation buttons
 */
function setupNavigationHandlers() {
    // Year buttons
    const year2025Btn = document.getElementById('year2025');
    const year2026Btn = document.getElementById('year2026');
    const adminMenuBtn = document.getElementById('adminMenu');

    if (year2025Btn) {
        year2025Btn.addEventListener('click', () => {
            setActiveYear(year2025Btn);
            loadYearContent(2025);
        });
    }

    if (year2026Btn) {
        year2026Btn.addEventListener('click', () => {
            setActiveYear(year2026Btn);
            loadYearContent(2026);
        });
    }

    if (adminMenuBtn) {
        adminMenuBtn.addEventListener('click', () => {
            navigateToAdminMenu();
        });
    }
}

/**
 * Set active state for year buttons
 */
function setActiveYear(activeButton) {
    // Remove active class from all year buttons
    const yearButtons = document.querySelectorAll('#navigation button[id^="year"]');
    yearButtons.forEach(btn => btn.classList.remove('active'));

    // Add active class to clicked button
    if (activeButton) {
        activeButton.classList.add('active');
    }
}

/**
 * Load training content for the specified year
 */
async function loadYearContent(year) {
    const contentArea = document.getElementById('contentArea');

    if (!contentArea) {
        console.error('Content area not found');
        return;
    }

    // Show loading state
    contentArea.innerHTML = '<div class="loading">Loading trainings...</div>';

    try {
        // Fetch trainings for the specified year
        const response = await fetch(`/api/trainings/year/${year}`, {
            credentials: 'same-origin'
        });

        if (!response.ok) {
            throw new Error(`Failed to load trainings for ${year}`);
        }

        const trainings = await response.json();

        // Display trainings
        displayTrainings(trainings, year);

    } catch (error) {
        console.error(`Error loading ${year} content:`, error);
        contentArea.innerHTML = `
            <div class="error-message">
                <p>Unable to load trainings for ${year}.</p>
                <p>Please try again or contact support if the problem persists.</p>
            </div>
        `;
    }
}

/**
 * Display trainings in the content area
 */
function displayTrainings(trainings, year) {
    const contentArea = document.getElementById('contentArea');

    if (!trainings || trainings.length === 0) {
        contentArea.innerHTML = `
            <div class="no-trainings">
                <h2>${year} Trainings</h2>
                <p>No trainings are currently available for ${year}.</p>
                <p>Check back later or contact your administrator for more information.</p>
            </div>
        `;
        return;
    }

    // Build trainings list
    let html = `
        <div class="trainings-container">
            <h2>${year} Available Trainings</h2>
            <div class="trainings-grid">
    `;

    trainings.forEach(training => {
        const startDate = new Date(training.startDateTime);
        const endDate = new Date(training.endDateTime);

        html += `
            <div class="training-card" data-training-id="${training.id}">
                <h3>${escapeHtml(training.name)}</h3>
                <p class="training-description">${escapeHtml(training.description || 'No description available')}</p>
                <div class="training-details">
                    <p><strong>Start:</strong> ${startDate.toLocaleString()}</p>
                    <p><strong>End:</strong> ${endDate.toLocaleString()}</p>
                    ${training.location ? `<p><strong>Location:</strong> ${escapeHtml(training.location)}</p>` : ''}
                </div>
                <button class="enroll-btn" onclick="enrollInTraining(${training.id})">
                    Sign Up
                </button>
            </div>
        `;
    });

    html += `
            </div>
        </div>
    `;

    contentArea.innerHTML = html;
}

/**
 * Handle enrollment in a training
 */
async function enrollInTraining(trainingId) {
    try {
        const response = await fetch(`/api/register/enroll/${trainingId}`, {
            method: 'POST',
            credentials: 'same-origin'
        });

        if (!response.ok) {
            const error = await response.text();
            throw new Error(error || 'Enrollment failed');
        }

        // Show success message
        alert('Successfully enrolled in training!');

        // Optionally reload the content to show updated status
        const activeYearBtn = document.querySelector('#navigation button.active');
        if (activeYearBtn) {
            const year = activeYearBtn.id.includes('2025') ? 2025 : 2026;
            await loadYearContent(year);
        }

    } catch (error) {
        console.error('Enrollment error:', error);
        alert(`Failed to enroll: ${error.message}`);
    }
}

/**
 * Navigate to admin menu
 */
async function navigateToAdminMenu() {
    try {
        // Verify user has admin access
        const role = await getUserRole();

        if (role === 'admin') {
            window.location.href = '/admin/management/index.html';
        } else if (role === 'kiosk') {
            window.location.href = '/admin/kiosk/index.html';
        } else {
            alert('You do not have permission to access the admin menu.');
        }

    } catch (error) {
        console.error('Error navigating to admin menu:', error);
        alert('Unable to access admin menu. Please try again.');
    }
}

/**
 * Escape HTML to prevent XSS
 */
function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

// Make enrollInTraining available globally for onclick handlers
window.enrollInTraining = enrollInTraining;