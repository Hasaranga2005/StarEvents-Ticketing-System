document.addEventListener("DOMContentLoaded", function () {
    const addUserBtn = document.getElementById("addUserBtn");
    const userModal = document.getElementById("userModal");
    const closeModalBtns = userModal.querySelectorAll("[data-close]");
    const userForm = document.getElementById("userForm");

    const userSearch = document.getElementById("userSearch");
    const roleFilter = document.getElementById("roleFilter");
    const sortFilter = document.getElementById("sortFilter");
    const exportBtn = document.getElementById("exportUsers");

    function openModal(edit = false, user = null) {
        userModal.setAttribute("aria-hidden", "false");
        if (edit && user) {
            document.getElementById("modalTitle").textContent = "Edit User";
            document.getElementById("userId").value = user.userId;
            document.getElementById("fullName").value = user.fullName;
            document.getElementById("email").value = user.email;
            document.getElementById("role").value = user.role;
            document.getElementById("phone").value = user.phone || "";
            document.getElementById("password").value = "";
            userForm.action = `/Users/Edit`;
        } else {
            document.getElementById("modalTitle").textContent = "Add User";
            userForm.reset();
            document.getElementById("userId").value = "";
            userForm.action = `/Users/Create`;
        }
    }

    function closeModal() {
        userModal.setAttribute("aria-hidden", "true");
    }

    addUserBtn.addEventListener("click", () => openModal());
    closeModalBtns.forEach(btn => btn.addEventListener("click", closeModal));

    document.querySelectorAll(".editUserBtn").forEach(btn => {
        btn.addEventListener("click", e => {
            const row = e.target.closest("tr");
            openModal(true, {
                userId: row.cells[0].textContent,
                fullName: row.cells[1].textContent,
                email: row.cells[2].textContent,
                role: row.cells[3].textContent,
                phone: row.cells[4].textContent
            });
        });
    });

    // Filter & Search
    function filterTable() {
        const search = userSearch.value.toLowerCase();
        const role = roleFilter.value;
        document.querySelectorAll("#usersTable tbody tr").forEach(r => {
            const name = r.cells[1].textContent.toLowerCase();
            const email = r.cells[2].textContent.toLowerCase();
            const userRole = r.cells[3].textContent;
            r.style.display = ((name.includes(search) || email.includes(search)) && (!role || userRole === role)) ? "" : "none";
        });
    }

    userSearch.addEventListener("input", filterTable);
    roleFilter.addEventListener("change", filterTable);

    // Export CSV
    exportBtn.addEventListener("click", () => {
        let csv = "UserID,FullName,Email,Role,Phone,LoyaltyPoints,Created\n";
        document.querySelectorAll("#usersTable tbody tr").forEach(r => {
            if (r.style.display !== "none") {
                csv += Array.from(r.cells).slice(0, 7).map(c => c.textContent).join(",") + "\n";
            }
        });
        const blob = new Blob([csv], { type: "text/csv" });
        const a = document.createElement("a");
        a.href = URL.createObjectURL(blob);
        a.download = "users.csv";
        a.click();
        URL.revokeObjectURL(a.href);
    });
});
