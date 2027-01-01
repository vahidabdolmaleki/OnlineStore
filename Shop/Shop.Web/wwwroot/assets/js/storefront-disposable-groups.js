(async () => {
  const grid = document.getElementById('disposable-groups-grid');
  const status = document.getElementById('disposable-groups-status');
  if (!grid || !status) return;
  const node = (tag, className, text = '') => {
    const el = document.createElement(tag);
    el.className = className;
    el.textContent = text;
    return el;
  };
  const link = (title, href, classes) => {
    const el = node('a', classes, title);
    el.href = href;
    return el;
  };
  const categoryUrl = id => `category.html?categoryId=${encodeURIComponent(id)}`;
  try {
    const response = await fetch('/storefront/categories', { signal: AbortSignal.timeout(10000) });
    if (!response.ok) throw new Error('Categories unavailable');
    const data = await response.json();
    if (!Array.isArray(data)) throw new Error('Invalid category response');
    const categories = data.filter(c => Number.isSafeInteger(c?.id) && c.id > 0 && typeof c.title === 'string' && c.title.trim())
      .sort((a, b) => (a.sortOrder ?? 0) - (b.sortOrder ?? 0) || a.id - b.id);
    const roots = categories.filter(c => c.parentId == null).slice(0, 4);
    if (!roots.length) {
      status.textContent = 'هنوز دسته‌بندی اصلی برای نمایش ثبت نشده است.';
      return;
    }
    for (const root of roots) {
      const children = categories.filter(c => c.parentId === root.id && c.id !== root.id);
      const col = node('div', 'col-12 col-sm-6 col-lg-3');
      const card = node('div', 'disposable-groups-card h-100');
      const heading = node('h3', 'h6 fw-bold mb-3');
      heading.append(link(root.title, categoryUrl(root.id), 'with-highlight text-reset'));
      card.append(heading);
      const tiles = node('div', 'disposable-groups-tiles');
      for (const child of children.slice(0, 4)) {
        tiles.append(link(child.title, categoryUrl(child.id), 'disposable-groups-tile text-reset'));
      }
      if (children.length) card.append(tiles);
      card.append(children.length
        ? link('همهٔ زیردسته‌ها', `categories.html?parent=${encodeURIComponent(root.id)}`, 'disposable-groups-more main-color-one-color')
        : link('مشاهدهٔ محصولات', categoryUrl(root.id), 'disposable-groups-more main-color-one-color'));
      col.append(card);
      grid.append(col);
    }
    status.hidden = true;
  } catch {
    status.textContent = 'دریافت دسته‌بندی‌ها ممکن نشد. لطفاً دوباره تلاش کنید.';
  }
})();
