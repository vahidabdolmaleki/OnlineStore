(async () => {
  const grid = document.querySelector('[data-category-grid]');
  if (!grid) return;
  const status = document.querySelector('[data-category-status]');
  const form = document.querySelector('#category-filters');
  const search = form?.elements.namedItem('q');
  const parent = form?.elements.namedItem('parent');
  const limit = Number(grid.dataset.limit) || Infinity;
  const normalize = value => String(value ?? '').normalize('NFKC').toLowerCase()
    .replace(/ي|ى/g, 'ی').replace(/ك/g, 'ک').replace(/[\s\u200c\u200d]+/g, ' ').trim();
  try {
    const response = await fetch('/storefront/categories', {signal: AbortSignal.timeout(10000)});
    if (!response.ok) throw Error();
    const categories = await response.json();
    if (!Array.isArray(categories)) throw Error();
    categories.sort((a,b) => a.sortOrder - b.sortOrder || a.id - b.id);
    const names = new Map(categories.map(c => [c.id, c.title]));
    const parents = new Set(categories.map(c => c.parentId));
    if (parent) for (const c of categories) {
      if (parents.has(c.id)) parent.add(new Option(c.title, String(c.id)));
    }
    function render() {
      const query = normalize(search?.value);
      const group = parent?.value;
      const matches = categories.filter(c => (!group || (group === 'root' ? c.parentId == null : String(c.parentId) === group)) &&
        query.split(' ').every(word => normalize(`${c.title} ${c.slug ?? ''} ${names.get(c.parentId) ?? ''}`).includes(word)));
      grid.replaceChildren(...matches.slice(0, limit).map(c => {
        const column = document.createElement('div');
        column.className = 'col-lg-3 col-sm-6';
        const link = document.createElement('a');
        link.className = 'cat-item category-directory-card d-flex flex-column justify-content-center h-100 text-reset text-decoration-none';
        link.href = `category.html?categoryId=${encodeURIComponent(c.id)}`;
        const title = document.createElement('h2');
        title.className = 'h6 mb-0';
        title.textContent = c.title;
        link.append(title);
        if (names.has(c.parentId)) {
          const caption = document.createElement('small');
          caption.className = 'text-muted mt-2';
          caption.textContent = names.get(c.parentId);
          link.append(caption);
        }
        column.append(link);
        return column;
      }));
      status.hidden = !form && matches.length > 0;
      status.textContent = !categories.length ? 'هنوز دسته‌بندی‌ای ثبت نشده است.' : !matches.length ? 'دسته‌بندی مطابق فیلتر پیدا نشد.' : `${new Intl.NumberFormat('fa-IR').format(matches.length)} دسته‌بندی`;
    }
    if (form) {
      const params = new URLSearchParams(location.search);
      search.value = params.get('q') ?? '';
      const requestedParent = params.get('parent');
      if (parent && Array.from(parent.options).some(option => option.value === requestedParent)) parent.value = requestedParent;
      form.hidden = false;
      form.addEventListener('submit', e => { e.preventDefault(); render(); });
      form.addEventListener('input', render);
      parent.addEventListener('change', render);
      form.addEventListener('reset', () => setTimeout(render, 0));
    }
    render();
  } catch {
    status.textContent = 'دریافت دسته‌بندی‌ها ممکن نشد. لطفاً صفحه را دوباره بارگذاری کنید.';
  }
})();
