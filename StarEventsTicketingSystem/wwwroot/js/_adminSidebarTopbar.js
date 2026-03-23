document.addEventListener("DOMContentLoaded", () => {
    const toggleBtn = document.getElementById("toggleSidebar");
    const sidebar = document.getElementById("sidebar");

    toggleBtn?.addEventListener("click", () => {
        sidebar.classList.toggle("collapsed");
    });

    // Profile dropdown
    const profile = document.getElementById("profileMenu");
    const dropdown = document.getElementById("profileDropdown");

    profile.addEventListener("click", (e) => {
        dropdown.style.display = dropdown.style.display === "flex" ? "none" : "flex";
    });

    document.addEventListener("click", (e) => {
        if (!profile.contains(e.target)) dropdown.style.display = "none";
    });
});
