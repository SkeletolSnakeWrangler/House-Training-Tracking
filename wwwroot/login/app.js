const params = new URLSearchParams(window.location.search);
const error = params.get("error");

if (error === "invalid") {
    const msg = document.getElementById("errorMsg");
    if (msg) {
        msg.textContent = "Invalid username or password";
        msg.style.color = "red"; // Bonus UI tweak
    }
}

document.getElementById('homeLink').addEventListener('click', async (e) => {
    e.preventDefault();
    try {
        const response = await fetch('/api/home');
        const data = await response.json();
        window.location.href = data.url;
    } catch (error) {
        window.location.href = '/login';
    }
});