// site.js - Main site-wide functions for Razor Pages

// Global database loading function
async function loadDB() {
    try {
        const response = await fetch("https://raw.githubusercontent.com/MoogsKotobuki/E-COMMERCE/refs/heads/main/json/product.Json");
        const db = await response.json();
        return db;
    } catch (error) {
        console.error("Error loading database:", error);
        return [];
    }
}

// Logout function
function logout() {
    if (confirm('Are you sure you want to logout?')) {
        // Clear any client-side data
        localStorage.removeItem('cart');
        localStorage.removeItem('wishlist');

        // Clear session by making a POST request to logout handler
        const form = document.createElement('form');
        form.method = 'POST';
        form.action = '/Login?handler=Logout';

        // Add anti-forgery token if available
        const token = document.querySelector('input[name="__RequestVerificationToken"]');
        if (token) {
            const tokenInput = document.createElement('input');
            tokenInput.type = 'hidden';
            tokenInput.name = '__RequestVerificationToken';
            tokenInput.value = token.value;
            form.appendChild(tokenInput);
        }

        document.body.appendChild(form);
        form.submit();
    }
}

// Update cart count across all pages
function updateCartCount() {
    const cart = JSON.parse(localStorage.getItem("cart")) || [];
    let totalCount = 0;
    cart.forEach(item => {
        totalCount += item.quantity;
    });
    const counter = document.getElementById("cartCount");
    if (counter) {
        counter.textContent = totalCount;
        // Show/hide badge
        counter.style.display = totalCount > 0 ? "inline-block" : "none";
        // Add pulse animation
        if (totalCount > 0) {
            counter.style.animation = 'pulse 0.3s ease-in-out';
            setTimeout(() => {
                counter.style.animation = '';
            }, 300);
        }
    }
}

// Scroll animations observer
const observerOptions = {
    threshold: 0.1,
    rootMargin: '0px 0px -50px 0px'
};

const scrollObserver = new IntersectionObserver(function (entries) {
    entries.forEach(entry => {
        if (entry.isIntersecting) {
            entry.target.classList.add('show');
        }
    });
}, observerOptions);

// Initialize on page load
document.addEventListener('DOMContentLoaded', () => {
    // Initialize cart count
    updateCartCount();

    // Attach logout event to logout links
    const logoutLinks = document.querySelectorAll('a[href*="Logout"], .logout-link');
    logoutLinks.forEach(link => {
        link.addEventListener('click', function (e) {
            e.preventDefault();
            logout();
        });
    });

    // Apply scroll animations to elements with .animate class
    document.querySelectorAll('.animate').forEach(el => scrollObserver.observe(el));

    // Smooth scroll for scroll indicator
    const scrollIndicator = document.querySelector('.scroll-indicator');
    if (scrollIndicator) {
        scrollIndicator.addEventListener('click', function () {
            const target = document.querySelector('.home-highlight');
            if (target) {
                target.scrollIntoView({ behavior: 'smooth' });
            }
        });
    }

    // Price range display (for products page)
    const priceRange = document.getElementById('priceRange');
    const priceValue = document.getElementById('priceValue');
    if (priceRange && priceValue) {
        priceRange.addEventListener('input', function () {
            priceValue.textContent = parseInt(this.value).toLocaleString();
        });
    }
});

// Listen for storage changes
window.addEventListener('storage', updateCartCount);

// Listen for custom cart update event
window.addEventListener('cartUpdated', updateCartCount);