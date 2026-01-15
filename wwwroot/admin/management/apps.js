document.addEventListener("DOMContentLoaded", async () => {
    document.getElementById("ManageTrn").addEventListener("click", () => {
        window.location.href = "/admin/management/manageTrainings/index.html";
    });

    document.getElementById("ManageUsers").addEventListener("click", () => {
        window.location.href = "/admin/management/manageTrainees/index.html";
    });

    document.getElementById("KioskMde").addEventListener("click", () => {
        window.location.href = "/admin/kiosk/index.html";
    });

    document.getElementById("BcktoLogin").addEventListener("click", () => {
        window.location.href = "/login";
    });

    document.getElementById("Audit").addEventListener("click", () => {
        window.location.href = "/admin/management/actionsAudit/index.html";
    })
});