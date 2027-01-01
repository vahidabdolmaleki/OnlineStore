(() => {
    const results = document.querySelector('#store-search-results');
    if (!results) return;
    const status = document.querySelector('#store-search-status');
    const query = (new URLSearchParams(location.search).get('q') || '').trim();
    for (const input of document.querySelectorAll('form[action="/search.html"] input[name="q"]')) input.value = query.slice(0, 120);
    if (!query) return;
    if (query.length > 120) { status.textContent = 'عبارت جست‌وجو باید حداکثر ۱۲۰ نویسه باشد.'; return; }
    const number = new Intl.NumberFormat('fa-IR');
    const element = (tag, text, className) => {
        const node = document.createElement(tag);
        node.textContent = text;
        if (className) node.className = className;
        return node;
    };
    async function load() {
        status.textContent = 'در حال جست‌وجو…';
        const response = await fetch(`/storefront/search?${new URLSearchParams({q: query})}`, {signal: AbortSignal.timeout(12000)});
        if (response.status === 400) { status.textContent = 'عبارت جست‌وجو را وارد کنید.'; return; }
        if (!response.ok) throw new Error();
        const products = await response.json();
        status.textContent = products.length ? `${number.format(products.length)} محصول برای «${query}» پیدا شد.` : `محصولی برای «${query}» پیدا نشد.`;
        for (const product of products) {
            const card = element('article', '', 'store-search-card');
            const title = element('h2', '', 'font-16');
            const link = element('a', product.name);
            link.href = `/product.html?id=${encodeURIComponent(product.id)}`;
            title.append(link);
            card.append(title);
            if (product.categoryName) card.append(element('p', product.categoryName, 'text-muted'));
            const discounted = product.discountPrice > 0 && product.discountPrice < product.price;
            if (discounted) card.append(element('del', `${number.format(product.price)} ریال`, 'text-muted'));
            card.append(element('p', `${number.format(discounted ? product.discountPrice : product.price)} ریال`, 'fw-bold mb-0'));
            results.append(card);
        }
    }
    load().catch(() => {
        status.textContent = 'دریافت نتایج ممکن نشد.';
        const retry = element('button', 'تلاش دوباره', 'store-search-retry');
        retry.type = 'button';
        retry.addEventListener('click', () => location.reload());
        status.append(' ', retry);
    });
})();
