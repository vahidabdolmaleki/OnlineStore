(async () => {
  const root = document.querySelector('#featured-products');
  if (!root) return;
  const find = name => root.querySelector(`[data-featured-${name}]`);
  const status = find('status'), panel = find('panel'), list = find('list');
  const {el, money, url, image, num} = Store;
  async function get(id) {
    const response = await fetch(`/storefront/product-photos/${encodeURIComponent(id)}`, {signal: AbortSignal.timeout(8000)});
    if (!response.ok) throw Error();
    return response.json();
  }
  try {
    const response = await fetch('/storefront/featured', {signal: AbortSignal.timeout(12000)});
    if (!response.ok) throw Error();
    const products = await response.json();
    if (!Array.isArray(products)) throw Error();
    if (!products.length) { status.textContent = 'فعلاً محصول ویژه‌ای ثبت نشده است.'; return; }
    const cache = new Map();
    let selected = null;
    const buttons = products.map(p => {
      const btn = el('button', p.name, 'list-group-item list-group-item-action text-start');
      btn.type = 'button';
      btn.onclick = () => render(p);
      list.append(btn);
      return btn;
    });
    function render(p) {
      selected = p.id;
      buttons.forEach((btn, i) => {
        const active = products[i].id === p.id;
        btn.classList.toggle('active', active);
        btn.setAttribute('aria-pressed', String(active));
      });
      find('name').textContent = p.name;
      find('description').textContent = p.description ?? '';
      find('link').href = url(p.id);
      const discount = p.discountPrice > 0 && p.discountPrice < p.price;
      const badge = find('discount');
      badge.hidden = !discount;
      badge.textContent = discount ? `${num.format(Math.round((1 - p.discountPrice / p.price) * 1000) / 10)}٪ تخفیف` : '';
      const price = find('price');
      price.replaceChildren(el('strong', money(discount ? p.discountPrice : p.price), 'text-success'));
      if (discount) price.append(el('del', money(p.price), 'text-muted'));
      const photo = find('photo');
      photo.textContent = 'در حال دریافت تصویر…';
      if (!cache.has(p.id)) cache.set(p.id, get(p.id).catch(() => { cache.delete(p.id); return null; }));
      cache.get(p.id).then(data => {
        if (selected !== p.id) return;
        const main = data?.images?.slice().sort((a,b) => Number(b.isMain) - Number(a.isMain) || a.sortOrder - b.sortOrder)[0];
        photo.replaceChildren(image(main, data?.imageBase, p.name));
        const img = photo.querySelector('img');
        if (img) { img.style.height = 'min(260px, 60vw)'; img.style.objectFit = 'contain'; }
      });
    }
    status.hidden = true;
    panel.hidden = false;
    render(products[0]);
  } catch {
    status.hidden = false;
    status.textContent = 'دریافت محصولات ویژه ممکن نشد.';
  } finally {
    status.classList.remove('storefront-loading');
  }
})();
