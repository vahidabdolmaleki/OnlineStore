(() => {
    const menu = document.querySelector('.store-categories');
    const trigger = menu?.querySelector('summary');
    const overlay = document.getElementById('contactOverlay');
    const contact = document.getElementById('btncollapzion');
    // Place the contact layers outside any stacking context created by the template.
    if (overlay && contact) document.body.append(overlay, contact);
    const mobileMenu = document.getElementById('responsiveMenu');
    if (mobileMenu) {
        document.body.append(mobileMenu);
        mobileMenu.addEventListener('show.bs.offcanvas', () => {
            if (menu) menu.open = false;
        });
    }
    const favoritesLink = document.querySelector('.store-nav-favorites[data-open-favorites]');
    if (favoritesLink) {
        const openFavorites = () => {
            if (location.hash === '#store-favorites') favoritesLink.click();
        };
        document.addEventListener('DOMContentLoaded', openFavorites, { once: true });
        window.addEventListener('hashchange', openFavorites);
    }
    document.addEventListener('click', event => {
        if (menu?.open && !menu.contains(event.target)) menu.open = false;
    });
    document.addEventListener('keydown', event => {
        if (event.key !== 'Escape') return;
        if (overlay?.classList.contains('overlay')) {
            overlay.click();
            contact?.querySelector('.contactFire')?.focus();
        } else if (menu?.open) {
            menu.open = false;
            trigger?.focus();
        }
    });
})();
