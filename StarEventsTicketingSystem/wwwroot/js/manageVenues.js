(function () {
    const ENDPOINTS = {
        list: '/Admin/GetVenues',
        create: '/Admin/AddVenue',
        update: id => `/Admin/EditVenue/${id}`,
        get: id => `/Admin/GetVenue/${id}`,
        delete: id => `/Admin/DeleteVenue/${id}`,
        export: '/Admin/ExportVenues'
    };

    const antiToken = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

    const venuesBody = document.getElementById('venuesBody');
    const venuesCountEl = document.getElementById('venuesCount');
    const showingCountEl = document.getElementById('showingCount');
    const selectAll = document.getElementById('selectAll');
    const bulkBar = document.getElementById('bulkBar');
    const bulkCount = document.getElementById('bulkCount');

    const btnAddVenue = document.getElementById('btnAddVenue');
    const btnExportVenues = document.getElementById('btnExportVenues');
    const btnBulkDelete = document.getElementById('btnBulkDelete');
    const btnBulkExport = document.getElementById('btnBulkExport');

    const venueModal = document.getElementById('venueModal');
    const venueForm = document.getElementById('venueForm');
    const venueId = document.getElementById('venueId');
    const venueName = document.getElementById('venueName');
    const venueCity = document.getElementById('venueCity');
    const venueAddress = document.getElementById('venueAddress');
    const venueCapacity = document.getElementById('venueCapacity');
    const venueStatus = document.getElementById('venueStatus');
    const venueCancel = document.getElementById('venueCancel');
    const venueClose = document.getElementById('venueClose');

    const deleteModal = document.getElementById('venueDeleteModal');
    const deleteConfirm = document.getElementById('deleteConfirm');
    const deleteCancel = document.getElementById('deleteCancel');
    const deleteClose = document.getElementById('deleteClose');

    const capacityCtx = document.getElementById('capacityChart');
    const cityCtx = document.getElementById('cityChart');
    let capacityChart, cityChart;

    const searchInput = document.getElementById('venueSearch');
    const btnVenueSearch = document.getElementById('btnVenueSearch');
    const filterCity = document.getElementById('filterCity');
    const filterCapacity = document.getElementById('filterCapacity');
    const filterStatus = document.getElementById('filterStatus');
    const btnApplyFilters = document.getElementById('btnApplyFilters');

    let venues = [];

    // Backdrop
    let backdrop = document.querySelector('.modal-backdrop-blur');
    if (!backdrop) {
        backdrop = document.createElement('div');
        backdrop.className = 'modal-backdrop-blur';
        document.body.appendChild(backdrop);
    }

    function showModal(modal) {
        if (!modal) return;
        modal.classList.add('active'); // ✅ Add this line
        backdrop.classList.add('active');
        document.body.style.overflow = 'hidden';
    }

    function hideModal(modal) {
        if (!modal) return;
        modal.classList.remove('active'); // ✅ Add this line
        backdrop.classList.remove('active');
        document.body.style.overflow = '';
    }



    async function apiFetch(url, method = 'GET', body) {
        const opts = { method, headers: {} };
        if (method !== 'GET' && method !== 'HEAD') {
            opts.headers['RequestVerificationToken'] = antiToken;
            opts.headers['Content-Type'] = 'application/json';
        }
        if (body) opts.body = JSON.stringify(body);
        const res = await fetch(url, opts);
        if (!res.ok) {
            const text = await res.text();
            throw new Error(text || `HTTP ${res.status}`);
        }
        const contentType = res.headers.get('content-type') || '';
        if (contentType.includes('application/json')) return await res.json();
        return null;
    }

    async function loadVenues() {
        try {
            const data = await apiFetch(ENDPOINTS.list);
            if (Array.isArray(data)) {
                venues = data.map(v => mapServerVenue(v));
                renderTable(venues);
                populateCityFilter(venues);
                renderCharts(venues);
                return;
            }
        } catch (err) {
            parseInitialRows();
            renderCharts(venues);
        }
    }

    function mapServerVenue(v) {
        return {
            venueId: v.venueId ?? v.VenueId ?? v.Id ?? v.id,
            name: v.name ?? v.Name ?? '',
            city: v.city ?? v.City ?? '',
            address: v.address ?? v.Address ?? '',
            capacity: parseInt(v.capacity ?? v.Capacity ?? 0),
            isActive: (v.isActive ?? v.IsActive ?? true) === true,
            createdAt: v.createdAt ?? v.CreatedAt
        };
    }

    function parseInitialRows() {
        const rows = Array.from(document.querySelectorAll('#venuesBody tr[data-id]'));
        venues = rows.map(r => {
            const cells = r.cells;
            return {
                venueId: cells[1].textContent.trim(),
                name: cells[2].textContent.trim(),
                city: cells[3].textContent.trim(),
                address: cells[4].textContent.trim(),
                capacity: parseInt(cells[5].textContent.trim()) || 0,
                isActive: cells[6].textContent.trim().toLowerCase() === 'active',
                createdAt: cells[7].textContent.trim()
            };
        });
        renderTable(venues);
    }

    function renderTable(list) {
        venuesBody.innerHTML = '';
        if (!list || list.length === 0) {
            venuesBody.innerHTML = `<tr><td colspan="9" class="text-center muted">No venues found.</td></tr>`;
            document.getElementById('showingCount').textContent = '0';
            document.getElementById('venuesCount').textContent = list.length || 0;
            return;
        }

        list.forEach(v => {
            const tr = document.createElement('tr');
            tr.dataset.id = v.venueId;
            tr.innerHTML = `
                <td><input type="checkbox" class="row-select select-row"></td>
                <td>${escapeHtml(v.venueId)}</td>
                <td>${escapeHtml(v.name)}</td>
                <td>${escapeHtml(v.city)}</td>
                <td>${escapeHtml(v.address)}</td>
                <td>${v.capacity}</td>
                <td>${v.isActive ? 'Active' : 'Inactive'}</td>
                <td>${v.createdAt ? new Date(v.createdAt).toLocaleDateString() : ''}</td>
                <td class="table-actions">
                    <button class="btn-sm btn-edit" title="Edit"><i class="bi bi-pencil"></i></button>
                    <button class="btn-sm btn-delete" title="Delete"><i class="bi bi-trash"></i></button>
                </td>`;
            venuesBody.appendChild(tr);
        });

        document.getElementById('showingCount').textContent = list.length;
        document.getElementById('venuesCount').textContent = venues.length;
        attachRowHandlers();
        updateBulkUI();
    }

    function attachRowHandlers() {
        document.querySelectorAll('#venuesBody .btn-edit').forEach(btn => {
            btn.onclick = (e) => {
                const id = e.target.closest('tr').dataset.id;
                const venue = venues.find(v => String(v.venueId) === String(id));
                openEditModal(venue);
            };
        });

        document.querySelectorAll('#venuesBody .btn-delete').forEach(btn => {
            btn.onclick = (e) => {
                const id = e.target.closest('tr').dataset.id;
                openDeleteModal(id);
            };
        });

        document.querySelectorAll('#venuesBody .row-select').forEach(chk => {
            chk.onchange = updateBulkUI;
        });
    }

    function updateBulkUI() {
        const selectedCount = document.querySelectorAll('#venuesBody .row-select:checked').length;
        bulkCount.textContent = selectedCount;
        bulkBar.style.display = selectedCount > 0 ? 'flex' : 'none';
        selectAll.checked = (selectedCount === document.querySelectorAll('#venuesBody .row-select').length && selectedCount > 0);
    }

    function escapeHtml(s) {
        if (s === null || s === undefined) return '';
        return String(s).replace(/[&<>"']/g, function (m) { return ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[m]; });
    }

    function populateCityFilter(list) {
        const cities = Array.from(new Set(list.map(v => (v.city || '').trim()).filter(Boolean))).sort();
        filterCity.innerHTML = '<option value="">All Cities</option>' + cities.map(c => `<option value="${escapeHtml(c)}">${escapeHtml(c)}</option>`).join('');
    }

    function renderCharts(list) {
        const capacities = list.map(v => v.capacity);
        const total = list.length;
        const avgCapacity = total ? Math.round(capacities.reduce((a, b) => a + b, 0) / total) : 0;

        if (capacityChart) capacityChart.destroy();
        capacityChart = new Chart(capacityCtx, {
            type: 'doughnut',
            data: {
                labels: ['Venues', 'Average Capacity'],
                datasets: [{
                    data: [total, avgCapacity],
                    backgroundColor: ['#6366f1', '#10b981']
                }]
            },
            options: { plugins: { legend: { position: 'bottom' } } }
        });

        const byCity = list.reduce((acc, v) => {
            const k = (v.city || 'Unknown');
            acc[k] = (acc[k] || 0) + 1;
            return acc;
        }, {});
        const cityLabels = Object.keys(byCity);
        const cityValues = cityLabels.map(k => byCity[k]);

        if (cityChart) cityChart.destroy();
        cityChart = new Chart(cityCtx, {
            type: 'bar',
            data: {
                labels: cityLabels,
                datasets: [{ label: 'Venues', data: cityValues }]
            },
            options: { responsive: true, plugins: { legend: { display: false } } }
        });
    }

    btnAddVenue.onclick = () => {
        venueForm.reset();
        venueId.value = '';
        document.getElementById('venueModalTitle').textContent = 'Add Venue';
        showModal(venueModal);
    };

    venueCancel.onclick = () => hideModal(venueModal);
    venueClose.onclick = () => hideModal(venueModal);

    deleteCancel.onclick = () => hideModal(deleteModal);
    deleteClose.onclick = () => hideModal(deleteModal);

    selectAll.onchange = function () {
        document.querySelectorAll('#venuesBody .row-select').forEach(chk => chk.checked = selectAll.checked);
        updateBulkUI();
    };

    venueForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        const payload = {
            Name: venueName.value.trim(),
            City: venueCity.value.trim(),
            Address: venueAddress.value.trim(),
            Capacity: parseInt(venueCapacity.value) || 0,
            IsActive: venueStatus.value === 'true'
        };

        try {
            if (venueId.value) {
                const id = venueId.value;
                await apiFetch(ENDPOINTS.update(id), 'PUT', { ...payload, VenueId: id });
                const idx = venues.findIndex(v => String(v.venueId) === String(id));
                if (idx >= 0) venues[idx] = mapServerVenue({ venueId: id, ...payload });
                renderTable(venues);
                renderCharts(venues);
                hideModal(venueModal);
                notify('Venue updated', 'success');
            } else {
                const created = await apiFetch(ENDPOINTS.create, 'POST', payload);
                if (created && (created.venueId || created.VenueId)) {
                    venues.push(mapServerVenue(created));
                } else {
                    const tempId = Date.now();
                    venues.push({ venueId: tempId, ...payload });
                }
                renderTable(venues);
                renderCharts(venues);
                hideModal(venueModal);
                notify('Venue created', 'success');
            }
        } catch (err) {
            notify('Error saving venue: ' + err.message, 'error');
        }
    });

    function openEditModal(venue) {
        if (!venue) return;
        venueId.value = venue.venueId;
        venueName.value = venue.name;
        venueCity.value = venue.city;
        venueAddress.value = venue.address;
        venueCapacity.value = venue.capacity;
        venueStatus.value = venue.isActive ? 'true' : 'false';
        document.getElementById('venueModalTitle').textContent = 'Edit Venue';
        showModal(venueModal);
    }

    let deleteTargetId = null;
    function openDeleteModal(id) {
        deleteTargetId = id;
        showModal(deleteModal);
    }

    deleteConfirm.onclick = async () => {
        if (!deleteTargetId) return;
        try {
            await apiFetch(ENDPOINTS.delete(deleteTargetId), 'DELETE');
            venues = venues.filter(v => String(v.venueId) !== String(deleteTargetId));
            renderTable(venues);
            renderCharts(venues);
            hideModal(deleteModal);
            notify('Venue deleted', 'success');
        } catch (err) {
            notify('Error deleting: ' + err.message, 'error');
        }
    };

    btnBulkDelete.onclick = async () => {
        const selectedRows = Array.from(document.querySelectorAll('#venuesBody .row-select:checked')).map(chk => chk.closest('tr').dataset.id);
        if (!selectedRows.length) return;
        if (!confirm(`Delete ${selectedRows.length} selected venues? This cannot be undone.`)) return;
        try {
            for (const id of selectedRows) {
                await apiFetch(ENDPOINTS.delete(id), 'DELETE');
            }
            venues = venues.filter(v => !selectedRows.includes(String(v.venueId)));
            renderTable(venues);
            renderCharts(venues);
            notify(`${selectedRows.length} venues deleted`, 'success');
        } catch (err) {
            notify('Bulk delete error: ' + err.message, 'error');
        }
    };

    btnBulkExport.onclick = () => {
        const selectedRows = Array.from(document.querySelectorAll('#venuesBody .row-select:checked')).map(chk => chk.closest('tr').dataset.id);
        if (!selectedRows.length) return notify('No venues selected', 'info');
        const selected = venues.filter(v => selectedRows.includes(String(v.venueId)));
        exportToCSV(selected, 'venues_selected.csv');
    };

    btnExportVenues.onclick = () => {
        window.location = ENDPOINTS.export;
    };

    function exportToCSV(list, filename = 'venues_export.csv') {
        const header = ['VenueId', 'Name', 'City', 'Address', 'Capacity', 'IsActive'];
        const rows = list.map(v => [v.venueId, v.name, v.city, v.address, v.capacity, v.isActive]);
        let csv = header.join(',') + '\n' + rows.map(r => r.map(cell => `"${String(cell).replace(/"/g, '""')}"`).join(',')).join('\n');
        const blob = new Blob([csv], { type: 'text/csv' });
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = filename;
        a.click();
        URL.revokeObjectURL(a.href);
    }

    function notify(message, type = 'info') {
        const toast = document.createElement('div');
        toast.className = `toast ${type}`;
        toast.style.position = 'fixed';
        toast.style.bottom = '24px';
        toast.style.left = '50%';
        toast.style.transform = 'translateX(-50%)';
        toast.style.padding = '10px 16px';
        toast.style.borderRadius = '8px';
        toast.style.color = '#fff';
        toast.style.zIndex = 12000;
        toast.style.background = type === 'success' ? '#10b981' : type === 'error' ? '#ef4444' : '#374151';
        toast.textContent = message;
        document.body.appendChild(toast);
        setTimeout(() => toast.style.opacity = '1', 50);
        setTimeout(() => {
            toast.style.opacity = '0';
            setTimeout(() => toast.remove(), 400);
        }, 3200);
    }

    btnVenueSearch.onclick = () => applyFilters();
    btnApplyFilters.onclick = () => applyFilters();
    searchInput.addEventListener('keyup', (e) => {
        if (e.key === 'Enter') applyFilters();
    });
    filterCity.onchange = applyFilters;
    filterCapacity.onchange = applyFilters;
    filterStatus.onchange = applyFilters;

    function applyFilters() {
        const q = (searchInput.value || '').trim().toLowerCase();
        const city = (filterCity.value || '').trim();
        const capRange = (filterCapacity.value || '').trim();
        const status = (filterStatus.value || '').trim();
        const filtered = venues.filter(v => {
            let ok = true;
            if (q) ok = ok && (String(v.name || '').toLowerCase().includes(q) || String(v.city || '').toLowerCase().includes(q) || String(v.address || '').toLowerCase().includes(q));
            if (city) ok = ok && (String(v.city || '') === city);
            if (capRange) {
                if (capRange.endsWith('+')) {
                    const min = parseInt(capRange.replace('+', '')) || 0;
                    ok = ok && (v.capacity >= min);
                } else {
                    const [min, max] = capRange.split('-').map(x => parseInt(x));
                    ok = ok && (v.capacity >= min && v.capacity <= max);
                }
            }
            if (status) ok = ok && (String(v.isActive) === status);
            return ok;
        });
        renderTable(filtered);
        renderCharts(filtered);
    }

    loadVenues();
})();