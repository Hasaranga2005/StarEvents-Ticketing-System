document.addEventListener("DOMContentLoaded", () => {
    const API_BASE = "/Admin";
    const eventsBody = document.getElementById("eventsBody");
    const eventModal = document.getElementById("eventModal");
    const deleteModal = document.getElementById("deleteModal");

    // Create overlay once for both modals
    const overlay = document.createElement("div");
    overlay.id = "overlay";
    document.body.appendChild(overlay);

    const eventForm = document.getElementById("eventForm");
    const btnAdd = document.getElementById("btnAddEvent");
    const closeModalBtn = document.getElementById("closeModal");
    const btnConfirmDelete = document.getElementById("confirmDelete");
    const btnCancelDelete = document.getElementById("cancelDelete");
    const closeDeleteX = document.getElementById("closeDeleteModal");
    const searchInput = document.getElementById("searchEvent");
    const filterCategory = document.getElementById("filterCategory");
    const filterStatus = document.getElementById("filterStatus");
    const filterFrom = document.getElementById("filterFrom");
    const filterTo = document.getElementById("filterTo");
    const btnApplyFilters = document.getElementById("btnApplyFilters");
    const btnExportCSV = document.getElementById("btnExportCSV");

    const ctxTickets = document.getElementById("ticketsChart");
    const ctxRevenue = document.getElementById("revenueChart");
    let chartTickets, chartRevenue;

    let allEvents = [];
    let editingEventId = null;
    let deletingEventId = null;

    // Utilities
    function toLocalDateTimeInput(iso) {
        const d = new Date(iso);
        if (isNaN(d.getTime())) return "";
        const pad = n => String(n).padStart(2, "0");
        const yyyy = d.getFullYear();
        const mm = pad(d.getMonth() + 1);
        const dd = pad(d.getDate());
        const hh = pad(d.getHours());
        const mi = pad(d.getMinutes());
        return `${yyyy}-${mm}-${dd}T${hh}:${mi}`;
    }

    function showEventModal() {
        eventModal.style.display = "flex";
        eventModal.classList.add("active");
        overlay.style.display = "block";
        overlay.classList.add("active");
    }
    function closeEventModal() {
        eventModal.style.display = "none";
        eventModal.classList.remove("active");
        overlay.style.display = "none";
        overlay.classList.remove("active");
    }
    function showDeleteModal() {
        deleteModal.style.display = "flex";
        deleteModal.classList.add("active");
        overlay.style.display = "block";
        overlay.classList.add("active");
    }
    function closeDeleteModal() {
        deleteModal.style.display = "none";
        deleteModal.classList.remove("active");
        overlay.style.display = "none";
        overlay.classList.remove("active");
    }

    // Load events from backend
    async function loadEvents(filters = {}) {
        const params = new URLSearchParams();
        if (filters.q) params.append("q", filters.q);
        if (filters.category) params.append("category", filters.category);
        if (filters.from) params.append("from", filters.from);
        if (filters.to) params.append("to", filters.to);

        const res = await fetch(`${API_BASE}/List?${params.toString()}`, { cache: "no-store" });
        if (!res.ok) {
            console.error("Failed to load events");
            return;
        }
        const serverEvents = await res.json();
        allEvents = serverEvents.map(ev => {
            const ticketsSold = (ev.totalSeats ?? 0) - (ev.availableSeats ?? 0);
            const revenue = Number(ev.ticketPrice ?? 0) * ticketsSold;
            return {
                eventId: ev.eventId,
                title: ev.title,
                description: ev.description,
                category: ev.category,
                date: ev.date,
                location: ev.location,
                ticketPrice: Number(ev.ticketPrice ?? 0),
                totalSeats: Number(ev.totalSeats ?? 0),
                availableSeats: Number(ev.availableSeats ?? 0),
                ticketsSold,
                revenue,
                status: (ev.availableSeats ?? 0) === 0 ? "Sold Out" : "Active"
            };
        });

        renderTable(allEvents);
        renderCharts(allEvents);
    }

    function renderTable(events) {
        eventsBody.innerHTML = "";
        if (!events.length) {
            eventsBody.innerHTML = `<tr><td colspan="9" class="text-center text-muted">No events found</td></tr>`;
            return;
        }

        events.forEach(e => {
            const row = document.createElement("tr");
            const displayDate = (() => {
                const d = new Date(e.date);
                if (isNaN(d.getTime())) return e.date ?? "";
                return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")} ${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(2, "0")}`;
            })();

            row.innerHTML = `
                <td>${e.eventId}</td>
                <td>${e.title}</td>
                <td>${e.category}</td>
                <td>${displayDate}</td>
                <td>${e.location}</td>
                <td>${e.ticketsSold}/${e.totalSeats}</td>
                <td>${Number(e.revenue).toLocaleString()}</td>
                <td>${e.status}</td>
                <td>
                    <button class="btn-sm btn-edit">Edit</button>
                    <button class="btn-sm btn-delete">Delete</button>
                </td>`;
            eventsBody.appendChild(row);
        });
    }

    function renderCharts(events) {
        const labels = events.map(e => e.title);
        const ticketsData = events.map(e => e.ticketsSold);
        const revenueData = events.map(e => e.revenue);

        if (chartTickets) chartTickets.destroy();
        if (chartRevenue) chartRevenue.destroy();

        chartTickets = new Chart(ctxTickets, {
            type: "bar",
            data: { labels, datasets: [{ label: "Tickets Sold", data: ticketsData, backgroundColor: "rgba(99, 91, 255, 0.6)" }] },
            options: { responsive: true, plugins: { legend: { display: false } } }
        });

        chartRevenue = new Chart(ctxRevenue, {
            type: "line",
            data: { labels, datasets: [{ label: "Revenue", data: revenueData, borderColor: "#28a745", tension: 0.3 }] },
            options: { responsive: true, plugins: { legend: { display: false } } }
        });
    }

    // Open Add modal
    btnAdd.addEventListener("click", () => {
        document.getElementById("modalTitle").innerText = "Add Event";
        editingEventId = null;
        eventForm.reset();
        showEventModal();
    });

    // Open Edit modal: fetch by id to ensure correct data
    async function openEventModalById(id) {
        document.getElementById("modalTitle").innerText = "Edit Event";
        eventForm.reset();
        editingEventId = id;

        const res = await fetch(`${API_BASE}/Get/${id}`, { cache: "no-store" });
        if (!res.ok) {
            alert("Failed to load event");
            return;
        }
        const ev = await res.json();

        eventForm.title.value = ev.title ?? "";
        eventForm.description.value = ev.description ?? "";
        eventForm.category.value = ev.category ?? "";
        eventForm.date.value = toLocalDateTimeInput(ev.date);
        eventForm.location.value = ev.location ?? "";
        eventForm.ticketPrice.value = Number(ev.ticketPrice ?? 0);
        eventForm.totalSeats.value = Number(ev.totalSeats ?? 0);

        showEventModal();
    }

    // Close modals
    closeModalBtn.addEventListener("click", closeEventModal);
    overlay.addEventListener("click", () => {
        closeEventModal();
        closeDeleteModal();
    });
    btnCancelDelete.addEventListener("click", closeDeleteModal);
    closeDeleteX?.addEventListener("click", closeDeleteModal);

    // Submit create/edit
    eventForm.addEventListener("submit", async e => {
        e.preventDefault();

        const payload = {
            title: eventForm.title.value,
            description: eventForm.description.value,
            category: eventForm.category.value,
            date: new Date(eventForm.date.value).toISOString(),
            location: eventForm.location.value,
            ticketPrice: Number(eventForm.ticketPrice.value),
            totalSeats: Number(eventForm.totalSeats.value)
        };

        let res;
        if (editingEventId) {
            // Preserve AvailableSeats unless explicitly changed through UI (not present here)
            const existing = await fetch(`${API_BASE}/Get/${editingEventId}`, { cache: "no-store" }).then(r => r.json());
            payload.availableSeats = Number(existing.availableSeats ?? payload.totalSeats);
            res = await fetch(`${API_BASE}/Edit/${editingEventId}`, {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });
        } else {
            payload.availableSeats = payload.totalSeats;
            res = await fetch(`${API_BASE}/Create`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });
        }

        if (!res.ok) {
            const msg = await res.text();
            alert(`Save failed: ${msg}`);
            return;
        }

        await loadEvents();
        closeEventModal();
    });

    // Row actions
    eventsBody.addEventListener("click", e => {
        const row = e.target.closest("tr");
        const id = row?.cells?.[0]?.textContent;
        if (!id) return;

        if (e.target.closest(".btn-delete")) {
            deletingEventId = id;
            showDeleteModal();
        } else if (e.target.closest(".btn-edit")) {
            openEventModalById(id);
        }
    });

    // Confirm delete
    btnConfirmDelete.addEventListener("click", async () => {
        if (!deletingEventId) return;
        const res = await fetch(`${API_BASE}/Delete/${deletingEventId}`, { method: "DELETE" });
        if (!res.ok) {
            alert("Delete failed");
            return;
        }
        await loadEvents();
        closeDeleteModal();
    });

    // Filters/search
    async function applyFilters() {
        const q = (searchInput.value || "").trim();
        const category = filterCategory.value;
        const from = filterFrom.value ? `${filterFrom.value}T00:00:00` : "";
        const to = filterTo.value ? `${filterTo.value}T23:59:59` : "";

        await loadEvents({ q, category, from, to });

        // Optional status filter is client-side since it's derived
        const status = filterStatus.value;
        const filtered = status ? allEvents.filter(ev => ev.status === status) : allEvents;
        renderTable(filtered);
        renderCharts(filtered);
    }
    btnApplyFilters.addEventListener("click", applyFilters);
    document.getElementById("btnSearch").addEventListener("click", applyFilters);

    // Export CSV (current view)
    btnExportCSV.addEventListener("click", () => {
        const rows = Array.from(document.querySelectorAll("#eventsTable tbody tr"));
        if (!rows.length) return;

        let csv = "EventID,Title,Category,Date,Location,Tickets,Revenue,Status\n";
        rows.forEach(r => {
            const cells = Array.from(r.cells).map(td => td.textContent);
            csv += `${cells[0]},${cells[1]},${cells[2]},${cells[3]},${cells[4]},${cells[5]},${cells[6]},${cells[7]}\n`;
        });
        const blob = new Blob([csv], { type: "text/csv;charset=utf-8" });
        const a = document.createElement("a");
        a.href = URL.createObjectURL(blob);
        a.download = "events.csv";
        a.click();
        URL.revokeObjectURL(a.href);
    });

    // Initial load
    loadEvents();
});