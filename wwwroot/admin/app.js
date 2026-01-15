document.addEventListener("DOMContentLoaded", () => {
    document.getElementById("kioskBtn").addEventListener("click", () => {
        window.location.href = "/admin/kiosk/index.html";
    });

    document.getElementById("managementBtn").addEventListener("click", () => {
        window.location.href = "/admin/management/index.html";
    });
});
