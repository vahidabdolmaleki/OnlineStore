(() => {
    const title = document.querySelector('#category-title');
    const status = document.querySelector('#category-status');
    const grid = document.querySelector('#category-products');
    const id = new URLSearchParams(location.search).get('categoryId');
    const format = new Intl.NumberFormat('fa-IR');
    const rial = value => `${format.format(value)} ریال`;
    const node = (tag, classes, text) => {
        const item = document.createElement(tag);
        item.className = classes;
        item.textContent = text ?? '';
        return item;
    };
    async function load() {
        if (!id || !/^[1-9]\d*$/.test(id) || Number(id) > 2147483647) {
            status.textContent = 'یک دسته‌بندی از صفحهٔ اصلی انتخاب کنید.';
            const home = node('a', 'btn btn-outline-secondary mt-2', 'بازگشت به صفحهٔ اصلی');
            home.href = '/';
            grid.append(home);
            return;
        }
        const response = await fetch(`/storefront/categories/${id}/products`, { signal: AbortSignal.timeout(12000) });
        if (response.status === 404) {
            const problem = await response.json().catch(() => null);
            status.textContent = problem?.code === 'category_not_found'
                ? 'این دسته‌بندی پیدا نشد.'
                : 'مسیر دریافت محصولات روی سایت در دسترس نیست.';
            return;
        }
        if (!response.ok) throw new Error('Category unavailable');
        const { category, products } = await response.json();
        title.textContent = category.title;
        document.title = `${category.title} | ظروف‌لند`;
        status.textContent = products.length ? '' : 'هنوز محصول فعالی در این دسته ثبت نشده است.';
        for (const product of products) {
            const col = node('div', 'col-12 col-sm-6 col-lg-4');
            const card = node('article', 'product-box border-ui p-3 h-100');
            const title = node('h2', 'font-16 fw-bold mb-3');
            const href = Store.url(product.id);
            title.append(Store.link(product.name, href));
            const photo = Store.link('', href);
            photo.setAttribute('aria-label', product.name);
            card.append(photo, title);
            Store.get(product.id).then(({images, imageBase}) => {
                const main = (images || []).slice().sort((a,b) => Number(b.isMain)-Number(a.isMain) || a.sortOrder-b.sortOrder)[0];
                photo.append(Store.image(main, imageBase, product.name));
            }).catch(() => photo.append(Store.image(null, null, product.name)));
            const discounted = product.discountPrice > 0 && product.discountPrice < product.price;
            if (discounted) card.append(node('del', 'd-block text-muted mb-1', rial(product.price)));
            card.append(node('p', 'mb-0', rial(discounted ? product.discountPrice : product.price)));
            col.append(card);
            grid.append(col);
        }
    }
    load().catch(() => { status.textContent = 'دریافت محصولات ممکن نشد. صفحه را دوباره تازه کنید.'; });
})();
