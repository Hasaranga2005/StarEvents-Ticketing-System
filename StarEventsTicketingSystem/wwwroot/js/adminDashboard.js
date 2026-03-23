document.addEventListener("DOMContentLoaded", function () {

    // -------------------- KPI COUNTERS --------------------
    const kpi = {
        users: 1245,
        events: 86,
        tickets: 4312,
        revenue: "LKR 12.5M"
    };

    document.getElementById("kpiUsers").textContent = kpi.users.toLocaleString();
    document.getElementById("kpiEvents").textContent = kpi.events.toString();
    document.getElementById("kpiTickets").textContent = kpi.tickets.toLocaleString();
    document.getElementById("kpiRevenue").textContent = kpi.revenue;

    // -------------------- EVENTS DATA --------------------
    const eventsData = [
        { name: "Rock Night", date: "2025-10-01", venue: "Grand Hall", tickets: 900, revenue: 2800000, status: "Confirmed" },
        { name: "Drama Festival", date: "2025-10-02", venue: "City Theater", tickets: 700, revenue: 1900000, status: "Confirmed" },
        { name: "Food Carnival", date: "2025-10-05", venue: "Open Air Arena", tickets: 650, revenue: 1500000, status: "Confirmed" },
        { name: "Indie Live", date: "2025-10-10", venue: "Studio 3", tickets: 210, revenue: 420000, status: "Pending" },
        { name: "Classical Evenings", date: "2025-10-12", venue: "City Theater", tickets: 320, revenue: 640000, status: "Confirmed" }
    ];

    const eventsTableBody = document.querySelector("#eventsTable tbody");

    function renderEvents(filter = "") {
        eventsTableBody.innerHTML = "";
        const filtered = eventsData.filter(e => !filter || (e.name + e.venue).toLowerCase().includes(filter.toLowerCase()));
        filtered.forEach(ev => {
            const tr = document.createElement("tr");
            tr.innerHTML = `
                <td>${ev.name}</td>
                <td>${ev.date}</td>
                <td>${ev.venue}</td>
                <td>${ev.tickets.toLocaleString()}</td>
                <td>LKR ${Number(ev.revenue).toLocaleString()}</td>
                <td><span class="badge ${ev.status === "Confirmed" ? "success" : "warning"}">${ev.status}</span></td>
            `;
            eventsTableBody.appendChild(tr);
        });
    }
    renderEvents();

    // -------------------- EVENT FILTER --------------------
    const filterEvent = document.getElementById("filterEvent");
    filterEvent?.addEventListener("input", e => renderEvents(e.target.value));

    // -------------------- EXPORT CSV --------------------
    document.getElementById("exportEvents").addEventListener("click", () => {
        const rows = [["Event", "Date", "Venue", "TicketsSold", "Revenue", "Status"], ...eventsData.map(e => [e.name, e.date, e.venue, e.tickets, e.revenue, e.status])];
        const csv = rows.map(r => r.map(cell => `"${String(cell).replace(/"/g, '""')}"`).join(",")).join("\n");
        const blob = new Blob([csv], { type: "text/csv" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a"); a.href = url; a.download = "events_export.csv"; a.click();
        URL.revokeObjectURL(url);
    });

    // -------------------- ACTIVITY LIST --------------------
    const activityData = [
        { type: "booking", text: "Alice booked 2 tickets for Rock Night", time: "2m ago" },
        { type: "signup", text: "New user: michael@example.com", time: "10m ago" },
        { type: "payment", text: "Payment succeeded (BK002)", time: "40m ago" },
        { type: "alert", text: "Low ticket threshold for Drama Festival", time: "1h ago" }
    ];

    const activityList = document.getElementById("activityList");
    function renderActivity() {
        activityList.innerHTML = "";
        activityData.forEach(it => {
            const el = document.createElement("div");
            el.className = "item";
            let color = "#6c63ff";
            if (it.type === "signup") color = "#28a745";
            else if (it.type === "payment") color = "#3f3fff";
            else if (it.type === "alert") color = "#ffc107";
            el.innerHTML = `
                <div class="dot" style="background:${color}"></div>
                <div class="meta">
                    <strong>${it.text}</strong>
                    <div class="muted">${it.time}</div>
                </div>`;
            activityList.appendChild(el);
        });
    }
    renderActivity();

    // Rotate activity for live effect
    setInterval(() => {
        activityData.unshift(activityData.pop());
        renderActivity();
    }, 7000);

    // -------------------- SALES LINE CHART --------------------
    const salesCtx = document.getElementById("salesLine").getContext("2d");
    const salesChart = new Chart(salesCtx, {
        type: "line",
        data: {
            labels: ["May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec", "Jan", "Feb", "Mar", "Apr"],
            datasets: [{
                label: "Ticket Sales",
                data: [120, 160, 210, 300, 420, 500, 620, 700, 820, 900, 1020, 1180],
                borderColor: "#6c63ff",
                backgroundColor: "rgba(108,99,255,0.12)",
                fill: true,
                tension: 0.35,
                pointRadius: 4,
                pointHoverRadius: 6
            }]
        },
        options: {
            responsive: true,
            plugins: { legend: { display: false } },
            scales: { y: { beginAtZero: true } }
        }
    });

    // -------------------- USER DOUGHNUT --------------------
    const userCtx = document.getElementById("userDoughnut").getContext("2d");
    const userChart = new Chart(userCtx, {
        type: "doughnut",
        data: {
            labels: ["Customers", "Organizers", "Admins"],
            datasets: [{ data: [1100, 120, 25], backgroundColor: ["#6c63ff", "#3f3fff", "#28a745"] }]
        },
        options: { plugins: { legend: { display: false } } }
    });

    // Doughnut legend
    const legendWrap = document.getElementById("userLegend");
    ["Customers", "Organizers", "Admins"].forEach((l, i) => {
        const chip = document.createElement("div");
        chip.className = "chip";
        chip.innerHTML = `<span style="width:12px;height:12px;border-radius:3px;background:${["#6c63ff", "#3f3fff", "#28a745"][i]};display:inline-block;margin-right:8px"></span>${l}`;
        legendWrap.appendChild(chip);
    });

    // -------------------- KPI MODALS --------------------
    document.querySelectorAll(".kpi-card").forEach(card => {
        card.addEventListener("click", () => {
            const title = card.querySelector("p").textContent;
            const value = card.querySelector("h3").textContent;
            openModal(`${title} Details`, `Current value: ${value}`);
        });
    });

    function openModal(title, content) {
        let modalBackdrop = document.createElement("div");
        modalBackdrop.className = "modal-backdrop-blur active";
        let modal = document.createElement("div");
        modal.className = "modal active";
        modal.innerHTML = `
            <div class="modal-dialog">
                <h3>${title}</h3>
                <p>${content}</p>
                <div class="modal-actions">
                    <button class="btn" id="closeModal">Close</button>
                </div>
            </div>`;
        document.body.appendChild(modalBackdrop);
        document.body.appendChild(modal);
        document.body.style.overflow = "hidden"; // prevent scrolling

        modal.querySelector("#closeModal").addEventListener("click", () => {
            modal.remove();
            modalBackdrop.remove();
            document.body.style.overflow = "auto";
        });
    }

    // -------------------- GLOBAL SEARCH --------------------
    const searchBtn = document.getElementById("searchBtn");
    if (searchBtn) {
        searchBtn.addEventListener("click", () => {
            const val = document.getElementById("globalSearch").value;
            if (!val) { document.getElementById("globalSearch").focus(); return; }
            alert("Demo search query: " + val);
        });
    }

    // -------------------- RESPONSIVE SIDEBAR --------------------
    const sidebar = document.getElementById("sidebar");
    const toggleBtn = document.getElementById("toggleSidebar");
    toggleBtn?.addEventListener("click", () => {
        sidebar.classList.toggle("collapsed");
        const icon = toggleBtn.querySelector("i");
        icon.className = sidebar.classList.contains("collapsed") ? "bi bi-chevron-right" : "bi bi-chevron-left";
    });
});
// DEBUG FUNCTION - Check what's actually happening
function debugModals() {
    console.log('🔍 === MODAL DEBUG ===');

    // Check if modals exist
    const modals = ['bookingModal', 'deleteModal', 'modalBackdrop'];
    modals.forEach(id => {
        const element = document.getElementById(id);
        console.log(`${id}:`, element ? 'EXISTS' : 'NOT FOUND');
        if (element) {
            console.log('  - HTML:', element.outerHTML.substring(0, 200) + '...');
        }
    });

    // Test if our functions are being called
    console.log('✅ Functions are loaded');
}

// Call this immediately
setTimeout(debugModals, 1000);