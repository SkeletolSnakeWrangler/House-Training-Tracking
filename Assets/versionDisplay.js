// version-display.js
// Automatically fetch and display version number in page headers
// Include this in pages where you want the version displayed

(function () {
    'use strict';

    let cachedVersion = null;

    /**
     * Fetch version from backend API
     */
    async function fetchVersion() {
        if (cachedVersion) {
            return cachedVersion;
        }

        try {
            const response = await fetch('/api/version', {
                credentials: 'same-origin'
            });

            if (response.ok) {
                const data = await response.json();
                cachedVersion = data.version;
                return cachedVersion;
            }
        } catch (error) {
            console.warn('Failed to fetch version:', error);
        }

        return 'Unknown';
    }

    /**
     * Display version in the header
     */
    async function displayVersion() {
        // Find the version info span
        const versionElement = document.querySelector('.version-info');

        if (!versionElement) {
            return; // No version element on this page
        }

        // Fetch and display version
        const version = await fetchVersion();
        versionElement.textContent = `v${version}`;

        // Add title for additional info on hover
        versionElement.title = `Application Version ${version}`;
    }

    /**
     * Initialize version display when DOM is ready
     */
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', displayVersion);
    } else {
        displayVersion();
    }

    // Export for use in other scripts if needed
    window.AppVersion = {
        fetch: fetchVersion,
        display: displayVersion
    };
})();