// OpenskyHRM - Interactive JavaScript

document.addEventListener('DOMContentLoaded', function() {
    // Intersection Observer for scroll animations
    const observerOptions = {
        threshold: 0.1,
        rootMargin: '0px 0px -50px 0px'
    };

    const observer = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('animate-visible');
                
                // Counter animation for stats
                if (entry.target.classList.contains('stat-number')) {
                    animateCounter(entry.target);
                }
            }
        });
    }, observerOptions);

    // Observe elements for scroll animations
    const animateElements = document.querySelectorAll('.feature-card, .testimonial-card, .stat-item, .stat-number');
    animateElements.forEach(el => {
        el.style.opacity = '0';
        el.style.transform = 'translateY(30px)';
        el.style.transition = 'opacity 0.6s ease, transform 0.6s ease';
        observer.observe(el);
    });

    // Add visible state styles
    document.head.insertAdjacentHTML('beforeend', `
        <style>
            .animate-visible {
                opacity: 1 !important;
                transform: translateY(0) !important;
            }
        </style>
    `);

    // Counter animation function
    function animateCounter(element) {
        const text = element.textContent;
        const hasK = text.includes('K');
        const hasPlus = text.includes('+');
        const hasPercent = text.includes('%');
        
        let target = parseInt(text.replace(/[^0-9]/g, ''));
        if (hasK) target = target; // Keep the number as is for display
        
        let current = 0;
        const increment = target / 50;
        const duration = 2000;
        const stepTime = duration / 50;
        
        const timer = setInterval(() => {
            current += increment;
            if (current >= target) {
                current = target;
                clearInterval(timer);
            }
            
            let displayValue = Math.floor(current).toLocaleString();
            if (hasK) displayValue = Math.floor(current) + 'K';
            if (hasPlus) displayValue += '+';
            if (hasPercent) displayValue = Math.floor(current) + '%';
            
            element.textContent = displayValue;
        }, stepTime);
    }

    // Smooth scroll for anchor links
    document.querySelectorAll('a[href^="#"]').forEach(anchor => {
        anchor.addEventListener('click', function(e) {
            const href = this.getAttribute('href');
            if (href !== '#') {
                e.preventDefault();
                const target = document.querySelector(href);
                if (target) {
                    target.scrollIntoView({
                        behavior: 'smooth',
                        block: 'start'
                    });
                }
            }
        });
    });

    // Navbar background on scroll
    const navbar = document.querySelector('.main-nav');
    let lastScroll = 0;

    window.addEventListener('scroll', () => {
        const currentScroll = window.pageYOffset;
        
        if (currentScroll > 100) {
            navbar.style.boxShadow = '0 4px 20px rgba(0, 0, 0, 0.1)';
        } else {
            navbar.style.boxShadow = '0 4px 6px -1px rgba(0, 0, 0, 0.1)';
        }
        
        lastScroll = currentScroll;
    });

    // Email form interaction
    const emailInput = document.querySelector('.email-input');
    const signupForm = document.querySelector('.signup-form');
    
    if (emailInput && signupForm) {
        emailInput.addEventListener('focus', () => {
            signupForm.style.transform = 'scale(1.02)';
        });
        
        emailInput.addEventListener('blur', () => {
            signupForm.style.transform = 'scale(1)';
        });
    }

    // Button ripple effect
    const buttons = document.querySelectorAll('.btn-trial, .btn-contact, .btn-cta-primary');
    
    buttons.forEach(button => {
        button.addEventListener('click', function(e) {
            const ripple = document.createElement('span');
            const rect = this.getBoundingClientRect();
            const size = Math.max(rect.width, rect.height);
            const x = e.clientX - rect.left - size / 2;
            const y = e.clientY - rect.top - size / 2;
            
            ripple.style.cssText = `
                position: absolute;
                width: ${size}px;
                height: ${size}px;
                left: ${x}px;
                top: ${y}px;
                background: rgba(255, 255, 255, 0.3);
                border-radius: 50%;
                transform: scale(0);
                animation: ripple 0.6s ease-out;
                pointer-events: none;
            `;
            
            this.style.position = 'relative';
            this.style.overflow = 'hidden';
            this.appendChild(ripple);
            
            setTimeout(() => ripple.remove(), 600);
        });
    });

    // Add ripple keyframes
    document.head.insertAdjacentHTML('beforeend', `
        <style>
            @keyframes ripple {
                to {
                    transform: scale(4);
                    opacity: 0;
                }
            }
        </style>
    `);

    // Parallax effect for hero shapes
    const heroShapes = document.querySelectorAll('.hero-shape');
    
    window.addEventListener('mousemove', (e) => {
        const x = (e.clientX / window.innerWidth - 0.5) * 20;
        const y = (e.clientY / window.innerHeight - 0.5) * 20;
        
        heroShapes.forEach((shape, index) => {
            const factor = (index + 1) * 0.5;
            shape.style.transform = `translate(${x * factor}px, ${y * factor}px)`;
        });
    });

    // Feature cards hover effect
    const featureCards = document.querySelectorAll('.feature-card');
    
    featureCards.forEach(card => {
        card.addEventListener('mouseenter', function() {
            this.querySelector('.feature-icon').style.transform = 'scale(1.1) rotate(-5deg)';
        });
        
        card.addEventListener('mouseleave', function() {
            this.querySelector('.feature-icon').style.transform = 'scale(1) rotate(0)';
        });
    });

    // Add transition to feature icons
    document.querySelectorAll('.feature-icon').forEach(icon => {
        icon.style.transition = 'transform 0.3s ease';
    });

    console.log('OpenskyHRM - UI Initialized');
});
