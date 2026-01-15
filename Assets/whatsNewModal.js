// whats-new-modal.js
// Displays "What's New" modal for users and kiosk admins (NOT full admins)
// Only shows once per version update

(function () {
    'use strict';

    /**
     * Check if user should see the What's New modal
     */
    async function shouldShowModal() {
        try {
            // Check if user has seen the current version's changelog
            const response = await fetch('/api/version/has-seen-changelog', {
                credentials: 'same-origin'
            });

            if (response.ok) {
                const data = await response.json();
                return !data.hasSeen; // Show if not seen
            }
        } catch (error) {
            console.warn('Failed to check changelog status:', error);
        }

        return false;
    }

    /**
     * Get user role to determine if modal should be shown
     */
    async function getUserRole() {
        try {
            const response = await fetch('/api/user/role', {
                credentials: 'same-origin'
            });

            if (response.ok) {
                const data = await response.json();
                return data.role || 'trainee';
            }
        } catch (error) {
            console.warn('Failed to fetch user role:', error);
        }

        return 'trainee';
    }

    /**
     * Fetch changelog data
     */
    async function fetchChangelog() {
        try {
            const response = await fetch('/api/version/changelog', {
                credentials: 'same-origin'
            });

            if (response.ok) {
                return await response.json();
            }
        } catch (error) {
            console.error('Failed to fetch changelog:', error);
        }

        return [];
    }

    /**
     * Mark that user has seen the changelog
     */
    async function markChangelogSeen() {
        try {
            await fetch('/api/version/mark-changelog-seen', {
                method: 'POST',
                credentials: 'same-origin'
            });
        } catch (error) {
            console.warn('Failed to mark changelog as seen:', error);
        }
    }

    /**
     * Create and display the What's New modal
     */
    async function showWhatsNewModal() {
        const changelog = await fetchChangelog();

        if (!changelog || changelog.length === 0) {
            return;
        }

        // Get the latest version (first in array)
        const latest = changelog[0];

        // Create modal HTML
        const modalHTML = `
            <div id="whatsNewModal" class="whats-new-modal">
                <div class="whats-new-content">
                    <div class="whats-new-header">
                        <h2>🎉 What's New in v${latest.version}</h2>
                        <span class="whats-new-date">${formatDate(latest.date)}</span>
                    </div>
                    
                    <div class="whats-new-body">
                        <h3>${latest.title}</h3>
                        
                        ${latest.features && latest.features.length > 0 ? `
                            <div class="whats-new-section">
                                <h4>✨ New Features</h4>
                                <ul>
                                    ${latest.features.map(f => `<li>${f}</li>`).join('')}
                                </ul>
                            </div>
                        ` : ''}
                        
                        ${latest.bugFixes && latest.bugFixes.length > 0 ? `
                            <div class="whats-new-section">
                                <h4>🐛 Bug Fixes</h4>
                                <ul>
                                    ${latest.bugFixes.map(f => `<li>${f}</li>`).join('')}
                                </ul>
                            </div>
                        ` : ''}
                    </div>
                    
                    <div class="whats-new-footer">
                        <button id="whatsNewClose" class="whats-new-button">Got it!</button>
                    </div>
                </div>
            </div>
        `;

        // Insert modal into page
        document.body.insertAdjacentHTML('beforeend', modalHTML);

        // Add event listener to close button
        const closeButton = document.getElementById('whatsNewClose');
        if (closeButton) {
            closeButton.addEventListener('click', async () => {
                await markChangelogSeen();
                const modal = document.getElementById('whatsNewModal');
                if (modal) {
                    modal.classList.add('fade-out');
                    setTimeout(() => modal.remove(), 300);
                }
            });
        }

        // Add click outside to close
        const modal = document.getElementById('whatsNewModal');
        if (modal) {
            modal.addEventListener('click', async (e) => {
                if (e.target === modal) {
                    await markChangelogSeen();
                    modal.classList.add('fade-out');
                    setTimeout(() => modal.remove(), 300);
                }
            });
        }

        // Animate in
        setTimeout(() => {
            if (modal) {
                modal.classList.add('show');
            }
        }, 100);
    }

    /**
     * Format date string
     */
    function formatDate(dateString) {
        const date = new Date(dateString);
        return date.toLocaleDateString('en-US', {
            year: 'numeric',
            month: 'long',
            day: 'numeric'
        });
    }

    /**
     * Initialize and check if modal should be shown
     */
    async function initialize() {
        // Get user role
        const role = await getUserRole();

        // Don't show for full admins (they don't need to see it)
        if (role === 'admin') {
            return;
        }

        // Check if user has already seen this version's changelog
        const shouldShow = await shouldShowModal();

        if (shouldShow) {
            // Wait a brief moment for page to fully load
            setTimeout(() => {
                showWhatsNewModal();
            }, 500);
        }
    }

    // Run when DOM is ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initialize);
    } else {
        initialize();
    }

    // Export for manual triggering if needed
    window.WhatsNew = {
        show: showWhatsNewModal,
        initialize: initialize
    };
})();