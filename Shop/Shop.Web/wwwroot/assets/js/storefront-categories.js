(() => {
    const desktop = document.querySelector('#mega-menu-fire .custom-mega-categories');
    const panels = document.querySelector('#mega-menu-fire .custom-mega-main');
    const mobile = document.querySelector('#responsiveMenu .rm-item-menu');
    if (!desktop || !panels) return;

    function el(tag, classes, text) {
        const node = document.createElement(tag);
        if (classes) node.className = classes;
        if (text) node.textContent = text;
        return node;
    }
    function link(item, classes) {
        const anchor = el('a', classes, item.title);
        anchor.href = `category.html?categoryId=${encodeURIComponent(item.id)}`;
        return anchor;
    }

    async function init() {
        const response = await fetch('/storefront/categories', { signal: AbortSignal.timeout(6500) });
        if (!response.ok) return;
        const data = await response.json();
        if (!Array.isArray(data)) return;
        const items = data.filter(x => Number.isInteger(x?.id) && typeof x.title === 'string' && x.title.trim());
        items.sort((a, b) => a.sortOrder - b.sortOrder || a.id - b.id);
        const ids = new Set(items.map(x => x.id));
        const children = new Map();
        for (const item of items) {
            const key = ids.has(item.parentId) && item.parentId !== item.id ? item.parentId : null;
            if (!children.has(key)) children.set(key, []);
            children.get(key).push(item);
        }
        const roots = children.get(null) ?? [];
        if (!roots.length) return;

        const desktopNodes = [], panelNodes = [], mobileNodes = [];
        function mobileItem(item, root = false) {
            const li = el('li', root ? 'nav-item bg-ul-f7' : 'nav-item');
            li.append(link(item, 'nav-link'));
            const subItems = children.get(item.id);
            if (subItems?.length) {
                const toggle = el('button', 'showSubMenu border-0 bg-transparent');
                toggle.type = 'button';
                toggle.setAttribute('aria-label', `زیردسته‌های ${item.title}`);
                toggle.setAttribute('aria-expanded', 'false');
                toggle.append(el('i', 'bi bi-chevron-left'));
                const list = el('ul', 'navbar-nav h-0');
                list.append(...subItems.map(child => mobileItem(child)));
                toggle.onclick = () => {
                    const expanded = list.classList.toggle('show');
                    toggle.classList.toggle('open', expanded);
                    toggle.setAttribute('aria-expanded', String(expanded));
                };
                li.append(toggle, list);
            }
            return li;
        }
        function activate(i) {
            desktopNodes.forEach((node, index) => node.classList.toggle('active', index === i));
            panelNodes.forEach((node, index) => node.classList.toggle('active', index === i));
        }
        function appendDescendants(container, id) {
            for (const child of children.get(id) ?? []) {
                container.append(link(child, 'custom-mega-section-link'));
                appendDescendants(container, child.id);
            }
        }
        roots.forEach((root, i) => {
            const tab = el('li', 'custom-mega-category');
            const anchor = link(root, 'custom-mega-category-link');
            anchor.prepend(el('i', 'bi bi-grid'));
            anchor.append(el('i', 'bi bi-chevron-left'));
            tab.append(anchor);
            tab.addEventListener('mouseenter', () => activate(i));
            tab.addEventListener('focusin', () => activate(i));
            const panel = el('div', 'custom-mega-panel');
            const section = el('div', 'custom-mega-section');
            const heading = el('h3', 'custom-mega-section-title');
            heading.append(link(root, 'custom-mega-section-link'));
            section.append(heading);
            const links = el('div', 'custom-mega-section-links');
            links.append(link({ ...root, title: 'مشاهدهٔ دسته' }, 'custom-mega-section-link'));
            appendDescendants(links, root.id);
            section.append(links);
            panel.append(section);
            desktopNodes.push(tab);
            panelNodes.push(panel);
            mobileNodes.push(mobileItem(root, true));
        });
        activate(0);
        desktop.replaceChildren(...desktopNodes);
        panels.replaceChildren(...panelNodes);
        // Keep the home link and the separate shopping guide menu.
        if (mobile) {
            const staticMobile = Array.from(mobile.children);
            if (staticMobile.length >= 2) mobile.replaceChildren(staticMobile[0], ...mobileNodes, ...staticMobile.slice(1));
            else mobile.append(...mobileNodes);
        }
    }
    // Leave category slots empty if the API cannot return data.
    document.addEventListener('DOMContentLoaded', () => init().catch(() => {}));
})();
