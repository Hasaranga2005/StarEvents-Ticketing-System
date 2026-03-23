// SIMPLE WORKING VERSION - NO POPUPS, REAL FUNCTIONALITY

// Global variable for delete
let currentDeleteId = null;

// Modal functions  
// Modal functions - USE openModal INSTEAD of direct style changes
function showAddBookingModal() {
    document.getElementById('bookingModalTitle').textContent = 'Add New Booking';
    document.getElementById('bookingForm').reset();
    document.getElementById('bookingId').value = '';
    openModal('bookingModal');
}

function editBooking(bookingId) {
    console.log('Edit booking:', bookingId);
    document.getElementById('bookingModalTitle').textContent = 'Edit Booking';
    document.getElementById('bookingId').value = bookingId;
    openModal('bookingModal');
}

function deleteBooking(bookingId) {
    currentDeleteId = bookingId;
    openModal('deleteModal');
}


document.addEventListener('DOMContentLoaded', function () {
    const backdrop = document.getElementById('modalBackdrop');
    if (backdrop) {
        backdrop.addEventListener('click', function () {
            closeAllModals();
        });
    }
});
function viewBookingDetails(bookingId) {
    console.log('View details for:', bookingId);

    // Create and show loading modal
    showBookingDetailsModal(bookingId);

    // Fetch booking details from backend
    fetch(`/Admin/GetBookingDetails?id=${bookingId}`)
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                // Populate modal with real data
                populateBookingDetailsModal(data);
            } else {
                // Show error
                document.getElementById('bookingDetailsContent').innerHTML = `
                    <div class="error-message">
                        <p>❌ Error loading booking details: ${data.message}</p>
                    </div>
                `;
            }
        })
        .catch(error => {
            console.error('Error fetching booking details:', error);
            // Show error in modal
            document.getElementById('bookingDetailsContent').innerHTML = `
                <div class="error-message">
                    <p>❌ Failed to load booking details. Please try again.</p>
                    <p><small>Error: ${error.message}</small></p>
                </div>
            `;
        });
}

function showBookingDetailsModal(bookingId) {
    const modalHtml = `
        <div class="modal" id="bookingDetailsModal">
            <div class="modal-dialog large">
                <div class="modal-header">
                    <h5>📋 Booking Details <span class="booking-id">#${bookingId}</span></h5>
                    <button type="button" class="btn-close" onclick="closeModal('bookingDetailsModal')">&times;</button>
                </div>
                <div class="modal-body">
                    <div id="bookingDetailsContent">
                        <div class="loading-state">
                            <div class="spinner"></div>
                            <p>Loading booking details...</p>
                        </div>
                    </div>
                </div>
                <div class="modal-actions">
                    <button type="button" class="btn btn-outline" onclick="closeModal('bookingDetailsModal')">Close</button>
                    <button type="button" class="btn btn-primary" onclick="editBooking(${bookingId})">Edit Booking</button>
                </div>
            </div>
        </div>
    `;

    // Remove existing modal if any
    const existingModal = document.getElementById('bookingDetailsModal');
    if (existingModal) {
        existingModal.remove();
    }

    // Add new modal to page
    document.body.insertAdjacentHTML('beforeend', modalHtml);
    openModal('bookingDetailsModal');
}

function populateBookingDetailsModal(booking) {
    const content = document.getElementById('bookingDetailsContent');

    const detailsHtml = `
        <div class="booking-details">
            <div class="details-grid">
                <!-- Booking Information -->
                <div class="details-section">
                    <h6>📊 Booking Information</h6>
                    <div class="detail-item">
                        <label>Booking ID</label>
                        <span>#${booking.bookingId}</span>
                    </div>
                    <div class="detail-item">
                        <label>Status</label>
                        <span class="status-badge ${getStatusClass(booking.status)}">${booking.status}</span>
                    </div>
                    <div class="detail-item">
                        <label>Booked Date</label>
                        <span>${new Date(booking.bookedAt).toLocaleDateString('en-US', {
        year: 'numeric',
        month: 'long',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit'
    })}</span>
                    </div>
                    <div class="detail-item">
                        <label>Total Amount</label>
                        <span class="amount">$${booking.amount?.toFixed(2) || '0.00'}</span>
                    </div>
                </div>

                <!-- Event Information -->
                <div class="details-section">
                    <h6>🎭 Event Information</h6>
                    <div class="detail-item">
                        <label>Event</label>
                        <span>${booking.Event?.title || 'Unknown Event'}</span>
                    </div>
                    <div class="detail-item">
                        <label>Location</label>
                        <span>${booking.Event?.location || 'Unknown Location'}</span>
                    </div>
                    <div class="detail-item">
                        <label>Date</label>
                        <span>${booking.Event?.date ? new Date(booking.Event.date).toLocaleDateString() : 'Unknown'}</span>
                    </div>
                    <div class="detail-item">
                        <label>Ticket Price</label>
                        <span>$${booking.Event?.ticketPrice?.toFixed(2) || '0.00'}</span>
                    </div>
                </div>

                <!-- Customer Information -->
                <div class="details-section">
                    <h6>👤 Customer Information</h6>
                    <div class="detail-item">
                        <label>Customer Name</label>
                        <span>${booking.User?.fullName || 'Unknown Customer'}</span>
                    </div>
                    <div class="detail-item">
                        <label>Email</label>
                        <span>${booking.User?.email || 'No email'}</span>
                    </div>
                    <div class="detail-item">
                        <label>Phone</label>
                        <span>${booking.User?.phone || 'No phone'}</span>
                    </div>
                </div>

                <!-- Ticket Information -->
                <div class="details-section">
                    <h6>🎫 Ticket Information</h6>
                    <div class="detail-item">
                        <label>Number of Tickets</label>
                        <span>${booking.tickets} tickets</span>
                    </div>
                    <div class="detail-item">
                        <label>Price per Ticket</label>
                        <span>$${booking.Event?.ticketPrice?.toFixed(2) || '0.00'}</span>
                    </div>
                    <div class="detail-item">
                        <label>Total Paid</label>
                        <span class="amount">$${booking.amount?.toFixed(2) || '0.00'}</span>
                    </div>
                </div>
            </div>
        </div>
    `;

    content.innerHTML = detailsHtml;
}

// Helper function for status badges
function getStatusClass(status) {
    return status?.toLowerCase() === 'confirmed' ? 'confirmed' :
        status?.toLowerCase() === 'pending' ? 'pending' :
            status?.toLowerCase() === 'cancelled' ? 'cancelled' : 'pending';
}

function confirmDelete() {
    if (!currentDeleteId) return;

    fetch('/Admin/DeleteBooking', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
        },
        body: JSON.stringify({ BookingId: currentDeleteId })
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                const row = document.querySelector(`tr[data-booking-id="${currentDeleteId}"]`);
                if (row) row.remove();
                updateBookingsCount();
            } else {
                alert('Error: ' + data.message);
            }
            closeModal('deleteModal');
        })
        .catch(error => {
            console.error('Delete error:', error);
            alert('Error deleting booking');
            closeModal('deleteModal');
        });
}

function handleSearch() {
    const searchTerm = document.getElementById('bookingSearch').value.toLowerCase();
    console.log('Searching for:', searchTerm);
    // Basic search - you can enhance this later
    const rows = document.querySelectorAll('#bookingsBody tr');
    rows.forEach(row => {
        const text = row.textContent.toLowerCase();
        row.style.display = text.includes(searchTerm) ? '' : 'none';
    });
    updateBookingsCount();
}

function applyFilters() {
    console.log('Filters applied');
    // You can implement this later
}

function clearFilters() {
    document.getElementById('filterEvent').value = '';
    document.getElementById('filterStatus').value = '';
    document.getElementById('filterDateRange').value = '';
    document.getElementById('bookingSearch').value = '';
    // Show all rows
    document.querySelectorAll('#bookingsBody tr').forEach(row => {
        row.style.display = '';
    });
    updateBookingsCount();
}

function exportBookings() {
    window.location.href = '/Admin/ExportBookings';
}
function openModal(modalId) {
    console.log(`Opening modal: ${modalId}`);
    const modal = document.getElementById(modalId);
    const backdrop = document.getElementById('modalBackdrop');

    if (modal) {
        modal.classList.add('show'); // Use class instead of inline style
        modal.style.display = 'flex'; // Double protection
    }
    if (backdrop) {
        backdrop.style.display = 'block';
    }
    document.body.style.overflow = 'hidden';
}

function closeModal(modalId) {
    console.log(`Closing modal: ${modalId}`);
    const modal = document.getElementById(modalId);
    const backdrop = document.getElementById('modalBackdrop');

    if (modal) {
        modal.classList.remove('show');
        modal.style.display = 'none';
    }
    if (backdrop) {
        backdrop.style.display = 'none';
    }
    document.body.style.overflow = 'auto';
    currentDeleteId = null;
}


function closeAllModals() {
    document.querySelectorAll('.modal').forEach(modal => {
        modal.classList.remove('show');
        modal.style.display = 'none';
    });
    const backdrop = document.getElementById('modalBackdrop');
    if (backdrop) {
        backdrop.style.display = 'none';
    }
    document.body.style.overflow = 'auto';
    currentDeleteId = null;
}

function handleBookingSubmit(event) {
    event.preventDefault();

    const bookingId = document.getElementById('bookingId').value;
    const eventId = document.getElementById('bookingEvent').value;
    const userId = document.getElementById('bookingCustomer').value;
    const numberOfTickets = document.getElementById('bookingQuantity').value;
    const status = document.getElementById('bookingStatus').value;

    const data = {
        EventId: parseInt(eventId),
        UserId: parseInt(userId),
        NumberOfTickets: parseInt(numberOfTickets),
        Status: status
    };

    if (bookingId) {
        data.BookingId = parseInt(bookingId);
    }

    const method = bookingId ? 'PUT' : 'POST';
    const url = bookingId ? '/Admin/UpdateBooking' : '/Admin/CreateBooking';

    fetch(url, {
        method: method,
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
        },
        body: JSON.stringify(data)
    })
        .then(response => response.json())
        .then(result => {
            if (result.success) {
                alert(result.message);
                closeModal('bookingModal');
                // Reload page to see changes
                setTimeout(() => { location.reload(); }, 1000);
            } else {
                alert('Error: ' + result.message);
            }
        })
        .catch(error => {
            console.error('Submit error:', error);
            alert('Error saving booking');
        });
}

function updateBookingsCount() {
    const visibleRows = document.querySelectorAll('#bookingsBody tr').length;
    const hiddenRows = document.querySelectorAll('#bookingsBody tr[style="none"]').length;
    const showing = visibleRows - hiddenRows;
    document.getElementById('showingCount').textContent = showing;
    document.getElementById('bookingsCount').textContent = showing;
}

// Make all functions global
window.showAddBookingModal = showAddBookingModal;
window.viewBookingDetails = viewBookingDetails;
window.editBooking = editBooking;
window.deleteBooking = deleteBooking;
window.confirmDelete = confirmDelete;
window.handleSearch = handleSearch;
window.applyFilters = applyFilters;
window.clearFilters = clearFilters;
window.exportBookings = exportBookings;
window.closeModal = closeModal;
window.closeAllModals = closeAllModals;
window.handleBookingSubmit = handleBookingSubmit;

console.log('All booking functions loaded and ready');