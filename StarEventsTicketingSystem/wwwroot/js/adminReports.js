class ReportsDashboard {
    constructor() {
        this.currentFilters = {
            eventTypes: ['all'],
            paymentMethods: ['all'],
            statuses: ['all'],
            startDate: null,
            endDate: null,
            customerType: 'all',
            period: '30d'
        };

        this.charts = {};
        this.currentPage = 1;
        this.pageSize = 10;
        this.sortBy = 'id';

        this.init();
    }

    init() {
        this.setupEventListeners();
        this.setupDateRange();
        this.loadTableData();
    }

    setupEventListeners() {
        document.getElementById('apply-filters')?.addEventListener('click', () => this.applyFilters());
        document.getElementById('reset-filters')?.addEventListener('click', () => this.resetFilters());

        document.querySelectorAll('.period-btn').forEach(btn => {
            btn.addEventListener('click', (e) => this.handlePeriodChange(e.target));
        });

        document.getElementById('refresh-data')?.addEventListener('click', () => this.loadTableData());
        document.getElementById('page-size')?.addEventListener('change', (e) => this.changePageSize(parseInt(e.target.value)));
        document.getElementById('prev-page')?.addEventListener('click', () => this.previousPage());
        document.getElementById('next-page')?.addEventListener('click', () => this.nextPage());

        document.querySelectorAll('#reports-table th[data-sort]').forEach(th => {
            th.addEventListener('click', () => this.handleSort(th.dataset.sort));
        });

        this.setupMultiSelect('event-filter', 'eventTypes');
        this.setupMultiSelect('payment-filter', 'paymentMethods');
        this.setupMultiSelect('status-filter', 'statuses');

        document.getElementById('customer-filter')?.addEventListener('change', (e) => {
            this.currentFilters.customerType = e.target.value;
        });

        document.getElementById('start-date')?.addEventListener('change', (e) => {
            this.currentFilters.startDate = e.target.value ? new Date(e.target.value) : null;
        });

        document.getElementById('end-date')?.addEventListener('change', (e) => {
            this.currentFilters.endDate = e.target.value ? new Date(e.target.value) : null;
        });
    }

    setupMultiSelect(selectId, filterKey) {
        const select = document.getElementById(selectId);
        if (!select) return;

        select.addEventListener('change', () => {
            const selected = Array.from(select.selectedOptions).map(opt => opt.value);
            this.currentFilters[filterKey] = selected.length > 0 ? selected : ['all'];
        });
    }

    setupDateRange() {
        const endDate = new Date();
        const startDate = new Date();
        startDate.setDate(startDate.getDate() - 30);

        const startDateInput = document.getElementById('start-date');
        const endDateInput = document.getElementById('end-date');

        if (startDateInput && endDateInput) {
            startDateInput.value = startDate.toISOString().split('T')[0];
            endDateInput.value = endDate.toISOString().split('T')[0];
        }

        this.currentFilters.startDate = startDate;
        this.currentFilters.endDate = endDate;
    }
    async loadTableData() {
        try {
            this.showLoadingState(true);

            // Call the endpoint that actually exists
            const response = await fetch('/Admin/BookingsData');

            if (!response.ok) throw new Error('API failed');

            const bookings = await response.json();

            // Transform the data to match what your table expects
            const tableData = {
                data: bookings.map(b => ({
                    id: b.ticketId,
                    eventName: b.event?.title || 'Unknown Event',
                    date: b.purchaseDate,
                    customer: {
                        name: b.user?.fullName || 'Unknown Customer',
                        email: b.user?.email || 'No email'
                    },
                    tickets: b.quantity,
                    amount: (b.event?.ticketPrice || 0) * b.quantity,
                    payment: {
                        method: 'Credit Card',
                        status: 'Completed'
                    },
                    status: 'Confirmed'
                })),
                totalCount: bookings.length,
                page: 1,
                pageSize: 10,
                totalPages: Math.ceil(bookings.length / 10)
            };

            this.renderBookingsTable(tableData);
            this.updateQuickStats(bookings);

        } catch (error) {
            console.error('Error:', error);
            this.showTableError('No booking data available. Check if database has tickets.');
        } finally {
            this.showLoadingState(false);
        }
    }

    renderBookingsTable(response) {
        const tbody = document.querySelector('#reports-table tbody');
        if (!tbody) return;

        if (!response.data || response.data.length === 0) {
            tbody.innerHTML = `
                <tr>
                    <td colspan="9" class="no-data">
                        <i class="fas fa-database"></i>
                        <p>No bookings found in database</p>
                        <p class="text-muted">Your Tickets table might be empty</p>
                    </td>
                </tr>
            `;
            return;
        }

        tbody.innerHTML = response.data.map(booking => `
            <tr>
                <td>#${booking.id}</td>
                <td>${this.escapeHtml(booking.eventName)}</td>
                <td>${new Date(booking.date).toLocaleDateString()}</td>
                <td>
                    <div class="customer-info">
                        <div class="customer-name">${this.escapeHtml(booking.customer.name)}</div>
                        <div class="customer-email">${this.escapeHtml(booking.customer.email)}</div>
                    </div>
                </td>
                <td>${booking.tickets}</td>
                <td>$${booking.amount.toFixed(2)}</td>
                <td>
                    <div class="payment-info">
                        <span class="payment-method">${this.escapeHtml(booking.payment.method)}</span>
                        <span class="payment-badge completed">${booking.payment.status}</span>
                    </div>
                </td>
                <td><span class="status-badge confirmed">${booking.status}</span></td>
                <td>
                    <div class="action-buttons">
                        <button class="btn-icon" title="View Details">
                            <i class="fas fa-eye"></i>
                        </button>
                    </div>
                </td>
            </tr>
        `).join('');

        this.updatePagination(response);
    }

    updateQuickStats(bookings) {
        const totalBookings = bookings.length;
        const totalRevenue = bookings.reduce((sum, b) => sum + ((b.event?.ticketPrice || 0) * b.quantity), 0);
        const avgTicketPrice = totalBookings > 0 ? totalRevenue / totalBookings : 0;

        this.updateElementText('total-bookings', totalBookings.toLocaleString());
        this.updateElementText('total-revenue', `$${totalRevenue.toLocaleString()}`);
        this.updateElementText('avg-ticket-price', `$${avgTicketPrice.toFixed(2)}`);
        this.updateElementText('cancelled-bookings', '0');
    }

    updatePagination(response) {
        this.updateElementText('current-page', this.currentPage);
        this.updateElementText('total-pages', response.totalPages);

        const start = ((this.currentPage - 1) * this.pageSize) + 1;
        const end = Math.min(this.currentPage * this.pageSize, response.totalCount);
        this.updateElementText('page-info', `Showing ${start}-${end} of ${response.totalCount} bookings`);

        const prevBtn = document.getElementById('prev-page');
        const nextBtn = document.getElementById('next-page');
        if (prevBtn) prevBtn.disabled = this.currentPage <= 1;
        if (nextBtn) nextBtn.disabled = this.currentPage >= response.totalPages;
    }

    changePageSize(newSize) {
        this.pageSize = newSize;
        this.currentPage = 1;
        this.loadTableData();
    }

    previousPage() {
        if (this.currentPage > 1) {
            this.currentPage--;
            this.loadTableData();
        }
    }

    nextPage() {
        this.currentPage++;
        this.loadTableData();
    }

    showLoadingState(show) {
        const tbody = document.querySelector('#reports-table tbody');
        if (show) {
            tbody.innerHTML = `
                <tr>
                    <td colspan="9" class="no-data">
                        <div class="loading-spinner">
                            <i class="fas fa-spinner fa-spin"></i>
                            <p>Loading bookings...</p>
                        </div>
                    </td>
                </tr>
            `;
        }
    }

    showTableError(message) {
        const tbody = document.querySelector('#reports-table tbody');
        if (tbody) {
            tbody.innerHTML = `
                <tr>
                    <td colspan="9" class="no-data">
                        <i class="fas fa-exclamation-triangle"></i>
                        <p>${message}</p>
                        <button class="btn btn-outline btn-sm" onclick="reportsDashboard.loadTableData()">
                            <i class="fas fa-redo"></i> Try Again
                        </button>
                    </td>
                </tr>
            `;
        }
    }

    updateElementText(elementId, text) {
        const element = document.getElementById(elementId);
        if (element) element.textContent = text;
    }

    escapeHtml(unsafe) {
        if (!unsafe) return '';
        return unsafe
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#039;");
    }
}

let reportsDashboard;
document.addEventListener('DOMContentLoaded', function () {
    reportsDashboard = new ReportsDashboard();
});

    async loadPerformanceChart() {
        try {
            const data = await this.apiCall('/Admin/GetPerformanceChart', this.currentFilters);
            this.renderPerformanceChart(data);
        } catch (error) {
            console.error('Error loading performance chart:', error);
            this.showChartError('performanceChart', 'Failed to load performance data');
        }
    }

    async loadAcquisitionChart() {
        try {
            const data = await this.apiCall('/Admin/GetAcquisitionChart', this.currentFilters);
            this.renderAcquisitionChart(data);
        } catch (error) {
            console.error('Error loading acquisition chart:', error);
            this.showChartError('acquisitionChart', 'Failed to load acquisition data');
        }
    }

    async loadSummaryCards() {
        try {
            const data = await this.apiCall('/Admin/GetSummaryCards', this.currentFilters);
            this.renderSummaryCards(data);
        } catch (error) {
            console.error('Error loading summary cards:', error);
        }
    }

    // Add these to loadAllData method:
    async loadAllData() {
        try {
            this.showLoadingState(true);

            await Promise.all([
                this.loadQuickStats(),
                this.loadBookingsOverTime(),
                this.loadRevenueByEvent(),
                this.loadPaymentMethods(),
                this.loadBookingStatus(),
                this.loadDetailedBookings(),
                this.loadPerformanceChart(),      // ADD THIS
                this.loadAcquisitionChart(),      // ADD THIS
                this.loadSummaryCards()           // ADD THIS
            ]);

            this.showLoadingState(false);
        } catch (error) {
            console.error('Error loading data:', error);
            this.showError('Failed to load data. Please try again.');
            this.showLoadingState(false);
        }
    }
    updatePagination(response) {
        this.updateElementText('current-page', response.page || 1);
        this.updateElementText('total-pages', response.totalPages || 1);

        const start = ((response.page - 1) * response.pageSize) + 1;
        const end = Math.min(response.page * response.pageSize, response.totalCount);
        this.updateElementText('page-info',
            `Showing ${start}-${end} of ${response.totalCount?.toLocaleString() || 0} bookings`);

        const prevBtn = document.getElementById('prev-page');
        const nextBtn = document.getElementById('next-page');
        if (prevBtn) prevBtn.disabled = response.page <= 1;
        if (nextBtn) nextBtn.disabled = response.page >= response.totalPages;
    }

    applyFilters() {
        this.currentPage = 1;
        this.loadAllData();
    }

    resetFilters() {
        this.currentFilters = {
            eventTypes: ['all'],
            paymentMethods: ['all'],
            statuses: ['all'],
            startDate: null,
            endDate: null,
            customerType: 'all',
            period: '30d'
        };

        document.querySelectorAll('select[multiple]').forEach(select => {
            Array.from(select.options).forEach(option => {
                option.selected = option.value === 'all';
            });
        });

        document.getElementById('customer-filter').value = 'all';
        this.setupDateRange();
        document.querySelectorAll('.period-btn').forEach(btn => {
            btn.classList.toggle('active', btn.dataset.period === '30d');
        });

        this.applyFilters();
    }

    handlePeriodChange(button) {
        document.querySelectorAll('.period-btn').forEach(btn => btn.classList.remove('active'));
        button.classList.add('active');

        const period = button.dataset.period;
        this.currentFilters.period = period;

        const endDate = new Date();
        const startDate = new Date();

        switch (period) {
            case '7d': startDate.setDate(startDate.getDate() - 7); break;
            case '30d': startDate.setDate(startDate.getDate() - 30); break;
            case '90d': startDate.setDate(startDate.getDate() - 90); break;
            case 'ytd': startDate.setFullYear(startDate.getFullYear(), 0, 1); break;
            case 'custom': return;
        }

        document.getElementById('start-date').value = startDate.toISOString().split('T')[0];
        document.getElementById('end-date').value = endDate.toISOString().split('T')[0];

        this.currentFilters.startDate = startDate;
        this.currentFilters.endDate = endDate;

        this.applyFilters();
    }

    handleSort(column) {
        if (this.sortBy === column) {
            this.sortOrder = this.sortOrder === 'asc' ? 'desc' : 'asc';
        } else {
            this.sortBy = column;
            this.sortOrder = 'asc';
        }

        document.querySelectorAll('#reports-table th').forEach(th => {
            const icon = th.querySelector('.sort-icon');
            if (th.dataset.sort === column) {
                icon.textContent = this.sortOrder === 'asc' ? '↑' : '↓';
            } else {
                icon.textContent = '↕';
            }
        });

        this.loadDetailedBookings();
    }

    changePageSize(newSize) {
        this.pageSize = newSize;
        this.currentPage = 1;
        this.loadDetailedBookings();
    }

    previousPage() {
        if (this.currentPage > 1) {
            this.currentPage--;
            this.loadDetailedBookings();
        }
    }

    nextPage() {
        this.currentPage++;
        this.loadDetailedBookings();
    }

    updateBookingsChart() {
        this.loadBookingsOverTime();
    }

    refreshData() {
        this.loadAllData();
    }

    async apiCall(url, params = {}) {
        const queryString = new URLSearchParams();

        Object.keys(params).forEach(key => {
            const value = params[key];
            if (Array.isArray(value)) {
                value.forEach(v => queryString.append(key, v));
            } else if (value instanceof Date) {
                queryString.append(key, value.toISOString());
            } else if (value !== null && value !== undefined) {
                queryString.append(key, value.toString());
            }
        });

        const response = await fetch(`${url}?${queryString}`);

        if (!response.ok) {
            throw new Error(`API call failed: ${response.statusText}`);
        }

        return await response.json();
    }

    updateElementText(elementId, text) {
        const element = document.getElementById(elementId);
        if (element) element.textContent = text;
    }

    showChartError(canvasId) {
        const canvas = document.getElementById(canvasId);
        if (canvas) {
            const ctx = canvas.getContext('2d');
            ctx.fillStyle = '#666';
            ctx.textAlign = 'center';
            ctx.fillText('No data available', canvas.width / 2, canvas.height / 2);
        }
    }

    showTableError(message) {
        const tbody = document.querySelector('#reports-table tbody');
        if (tbody) tbody.innerHTML = `<tr><td colspan="9" class="no-data">${message}</td></tr>`;
    }

    showError(message) {
        alert(message);
    }

    showLoadingState(show) {
        const elements = document.querySelectorAll('.stat-tile, .chart-card, .table-container');
        elements.forEach(el => show ? el.classList.add('loading') : el.classList.remove('loading'));
    }a

    escapeHtml(unsafe) {
        return unsafe
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#039;");
    }

    mapStatus(status) {
        const statusMap = { 'Confirmed': 'confirmed', 'Pending': 'pending', 'Refunded': 'refunded' };
        return statusMap[status] || 'pending';
    }
}

let reportsDashboard;
document.addEventListener('DOMContentLoaded', function () {
    reportsDashboard = new ReportsDashboard();
});