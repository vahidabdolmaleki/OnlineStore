(async () => {
  const grid = document.querySelector('#fresh-grid');
  if (!grid) return;
  const status = document.querySelector('#fresh-status');
  const dialog = document.querySelector('#store-favorites');
  const list = dialog.querySelector('[data-favorites-list]');
  const key = 'zorofland-favorites-v1';
  const { el, link, url, money, num, get, add } = window.Store;
  function read() {
    try {
      const items = JSON.parse(localStorage.getItem(key));
      return Array.isArray(items) ? items.filter(p => Number.isSafeInteger(p?.id) && p.id > 0 && typeof p.name === 'string') : [];
    } catch { return []; }
  }
  function refresh() {
    const favorites = read();
    for (const badge of document.querySelectorAll('[data-favorites-count]')) badge.textContent = num.format(favorites.length);
    for (const button of grid.querySelectorAll('[data-favorite-id]')) {
      const saved = favorites.some(p => p.id === Number(button.dataset.favoriteId));
      button.setAttribute('aria-pressed', String(saved));
      button.textContent = saved ? '♥ علاقه‌مندی' : '♡ علاقه‌مندی';
    }
    list.replaceChildren();
    if (!favorites.length) list.append(el('p', 'هنوز محصولی به علاقه‌مندی‌ها اضافه نشده است.'));
    for (const p of favorites) {
      const row = el('div', '', 'd-flex justify-content-between align-items-center gap-3 py-2 border-bottom');
      const remove = el('button', 'حذف', 'btn btn-sm btn-outline-danger');
      remove.type = 'button';
      remove.onclick = () => { try { toggle(p); } catch { list.prepend(el('p', 'ذخیرهٔ تغییر ممکن نشد.')); } };
      row.append(link(p.name, url(p.id)), remove);
      list.append(row);
    }
  }
  function toggle(p) {
    const items = read();
    const saved = items.some(item => item.id === p.id);
    localStorage.setItem(key, JSON.stringify(saved ? items.filter(item => item.id !== p.id) : [...items, {id:p.id, name:p.name}]));
    refresh();
    return !saved;
  }
  for (const trigger of document.querySelectorAll('[data-open-favorites]')) trigger.addEventListener('click', e => {
    e.preventDefault(); refresh(); if (!dialog.open) dialog.showModal();
  });
  window.addEventListener('storage', e => { if (e.key === key || e.key === null) refresh(); });
  function card(p) {
    const col = el('div', '', 'col-12 col-sm-6 col-xl-3');
    const article = el('article', '', 'fresh-card h-100');
    const cover = link('', url(p.id)); cover.className = 'fresh-cover';
    const photo = el('img'); photo.alt = p.name; photo.loading = 'lazy';
    const photos = Array.isArray(p.photos) ? p.photos.filter(s => typeof s === 'string' && /^https?:\/\//i.test(s)) : [];
    const nextPhoto = () => {
      if (photos.length) photo.src = photos.shift();
      else cover.replaceChildren(el('span', 'تصویر در دسترس نیست', 'text-muted small'));
    };
    cover.append(photo); photo.onerror = nextPhoto; nextPhoto();
    const title = el('h3', '', 'h6 mb-1'); title.append(link(p.name, url(p.id)));
    const effective = x => x.discountPrice > 0 && x.discountPrice < x.price ? x.discountPrice : x.price;
    const actions = el('div', '', 'd-flex flex-wrap gap-2 mt-auto');
    const favorite = el('button', '♡ علاقه‌مندی', 'btn btn-sm btn-outline-secondary');
    favorite.type = 'button'; favorite.dataset.favoriteId = p.id;
    const buy = el('button', 'افزودن به سبد', 'btn btn-sm main-color-one-bg'); buy.type = 'button';
    const notice = el('p', '', 'small mb-0'); notice.setAttribute('role', 'status');
    favorite.onclick = () => { try { notice.textContent = toggle(p) ? 'به علاقه‌مندی‌ها اضافه شد.' : 'از علاقه‌مندی‌ها حذف شد.'; } catch { notice.textContent = 'ذخیرهٔ علاقه‌مندی ممکن نشد.'; } };
    buy.onclick = async () => {
      buy.disabled = true;
      notice.textContent = 'در حال بررسی محصول…';
      try {
        const { product, variants } = await get(p.id);
        if (product.hasVariants || (Array.isArray(variants) && variants.length)) { location.assign(url(p.id)); return; }
        const price = effective(product);
        if (!Number.isFinite(price) || price < 0) throw new Error('قیمت محصول در دسترس نیست.');
        const stock = product.stockQuantity;
        if (!add({id:p.id, variant:null, qty:1, name:product.name, option:'', price}, Number.isFinite(stock) ? stock : Number.MAX_SAFE_INTEGER)) {
          notice.textContent = 'موجودی برای افزودن یک عدد دیگر کافی نیست.'; return;
        }
        notice.replaceChildren('به سبد اضافه شد. ', link('مشاهدهٔ سبد', 'cart.html'));
      } catch (e) { notice.textContent = e.message?.endsWith('.') ? e.message : 'افزودن به سبد خرید ممکن نشد.'; }
      finally { buy.disabled = false; }
    };
    actions.append(favorite, buy);
    article.append(cover, el('small', p.categoryName || '', 'text-muted'), title, el('p', money(effective(p)), 'fw-bold mb-2'), actions, notice);
    col.append(article);
    return col;
  }
  refresh();
  try {
    const response = await fetch('/storefront/latest', {signal:AbortSignal.timeout(20000)});
    if (!response.ok) throw new Error(response.status === 404 ? 'مسیر تازه‌واردها در نسخهٔ در حال اجرا فعال نیست.' : 'دریافت تازه‌واردها ممکن نشد.');
    const products = await response.json();
    if (!Array.isArray(products)) throw new Error();
    const items = products.filter(p => Number.isSafeInteger(p?.id) && p.id > 0 && typeof p.name === 'string' && Number.isFinite(p.price)).slice(0, 4);
    grid.replaceChildren(...items.map(card));
    refresh();
    status.hidden = items.length > 0;
    status.textContent = items.length ? '' : 'هنوز محصول تازه‌واردی برای نمایش وجود ندارد.';
  } catch (e) { status.textContent = e.message?.endsWith('.') ? e.message : 'دریافت تازه‌واردها ممکن نشد.'; }
})();
