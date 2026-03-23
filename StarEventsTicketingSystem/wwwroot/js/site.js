// ===========================
// Active Navigation Link Highlighting on Scroll
// ===========================

// Select all sections with class 'section'
const sections = document.querySelectorAll('section.section');

// Select all navigation links with class 'nav-link'
const navLinks = document.querySelectorAll('.nav-link');

// Listen for scroll events on the window
window.addEventListener('scroll', () => {
    let currentSectionId = '';

    // Get current vertical scroll position
    const scrollY = window.pageYOffset;

    // Loop through each section to find which one is currently in view
    sections.forEach(section => {
        // Get the vertical position of the section relative to the document top
        const sectionTop = section.offsetTop - 80; // 80px offset for navbar height + margin

        // If the page has scrolled past this section's top, mark it as current
        if (scrollY >= sectionTop) {
            currentSectionId = section.getAttribute('id');
        }
    });

    // Loop through nav links and update 'active' class based on current section
    navLinks.forEach(link => {
        link.classList.remove('active');
        if (link.getAttribute('href') === '#' + currentSectionId) {
            link.classList.add('active');
        }
    });

});