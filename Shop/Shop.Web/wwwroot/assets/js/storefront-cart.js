(() => {
 const key = 'zorofland-cart-v1';
 const stylesheet = document.createElement('link');
 stylesheet.rel = 'stylesheet'; stylesheet.href = 'assets/css/storefront-cart-polish.css'; document.head.append(stylesheet);
 const productRequests = new Map();
 function cartProduct(id) {
   if (!productRequests.has(id)) productRequests.set(id, get(id).catch(error => { productRequests.delete(id); throw error; }));
   return productRequests.get(id);
 }
 function metadata(parent, label, value, className) {
   const field = el('span', '', className || 'cart-field');
   const text = el('bdi', value); field.append(el('strong', label + ': '), text); parent.append(field);
   return text;
 }
 const num = new Intl.NumberFormat('fa-IR');
 const money = n => `${num.format(n)} ریال`;
 const el = (tag, text, cls) => { const e = document.createElement(tag); e.textContent = text ?? ''; if (cls) e.className = cls; return e; };
 const link = (text, href) => { const a = el('a', text); a.href = href; return a; };
 const url = id => `product.html?id=${encodeURIComponent(id)}`;
 const image = (img, base, fallback) => {
   const box = el('div', '', 'mb-3 text-center');
   const empty = () => box.replaceChildren(el('span', 'تصویر در دسترس نیست', 'text-muted d-block py-4'));
   try {
     const path = new URL(img?.url, base);
     if (!img?.url || path.origin !== new URL(base).origin || !/^https?:$/.test(path.protocol)) throw Error();
     const photo = el('img', '', 'img-fluid rounded'); photo.alt = img.altText || fallback;
     photo.loading = 'lazy'; photo.style.maxHeight = '280px'; photo.addEventListener('error', empty, {once:true});
     box.append(photo); photo.src = path.href;
   } catch { empty(); }
   return box;
 };
 const get = async id => {
   const res = await fetch(`/storefront/products/${id}`, {signal:AbortSignal.timeout(12000)});
   if (!res.ok) throw Error(res.status === 404 ? 'محصول فعال پیدا نشد.' : 'دریافت اطلاعات محصول ممکن نشد.');
   return res.json();
 };
 function read() {
   let rows; try { rows = JSON.parse(localStorage.getItem(key)); } catch { return []; }
   return Array.isArray(rows) ? rows.filter(r => r && Number.isInteger(r.id) && Number.isInteger(r.qty) && r.qty > 0 && Number.isFinite(r.price) && r.price >= 0) : [];
 }
 function save(rows) { localStorage.setItem(key, JSON.stringify(rows)); render(); }
 function add(item, max) {
   const rows = read(); const i = rows.findIndex(r => r.id === item.id && r.variant === item.variant);
   const qty = (rows[i]?.qty || 0) + item.qty;
   if (qty > max) return false;
   if (i >= 0) rows[i] = {...item, qty}; else rows.push(item);
   save(rows); return true;
 }
 function render() {
   const rows = read();
   for (const target of document.querySelectorAll('[data-store-cart]')) {
     target.replaceChildren();
     if (!rows.length) { target.append(el('p', 'سبد خرید خالی است.')); continue; }
     rows.forEach(r => {
       const row = el('div', '', 'cart-item-polished');
       const thumb = el('div', '', 'cart-thumb'); thumb.append(el('span', 'در حال دریافت تصویر…'));
       const info = el('div', '', 'cart-info'); const title = link(r.name, url(r.id)); title.className = 'cart-product-name';
       const fields = el('div', '', 'cart-fields');
       const legacy = typeof r.option === 'string' ? r.option.split(' — ') : [];
       const color = metadata(fields, 'رنگ', r.color || (legacy.length > 1 ? legacy[0] : '—'));
       const model = metadata(fields, 'مدل', r.model || (legacy.length > 1 ? legacy.slice(1).join(' — ') : legacy[0]) || '—');
       metadata(fields, 'تعداد', num.format(r.qty), 'cart-field cart-quantity');
       metadata(fields, 'مبلغ', money(r.qty*r.price), 'cart-field cart-price');
       info.append(title, fields); row.append(thumb, info);
       cartProduct(r.id).then(({images, imageBase, colors, variants, product}) => {
         if (!row.isConnected) return;
         const variant = Array.isArray(variants) && variants.find(x => x.id === r.variant);
         color.textContent = (Array.isArray(colors) && colors.find(x => x.id === variant?.productColorId)?.colorName) || color.textContent;
         model.textContent = variant?.sku || (r.variant == null && product?.sku) || model.textContent;
         const photos = [...(Array.isArray(images) ? images : [])].filter(x => x?.url).sort((a,b) =>
           Number(r.variant != null && b.productVariantId === r.variant) - Number(r.variant != null && a.productVariantId === r.variant) ||
           Number(!b.productVariantId) - Number(!a.productVariantId) || Number(b.isMain) - Number(a.isMain) || (a.sortOrder || 0)-(b.sortOrder || 0));
         thumb.replaceChildren(image(photos[0], imageBase, r.name));
       }).catch(() => { if (row.isConnected) thumb.replaceChildren(el('span', 'بدون تصویر')); });
       const remove = el('button', 'حذف از سبد', 'btn btn-outline-danger btn-sm cart-remove'); remove.type = 'button';
       remove.onclick = () => { if (confirm('این مورد از سبد خرید حذف شود؟')) { try { save(read().filter(x => x.id !== r.id || x.variant !== r.variant)); } catch { alert('ذخیرهٔ سبد ممکن نشد.'); } } };
       info.append(remove); target.append(row);
     });
     target.append(el('p', `جمع سبد: ${money(rows.reduce((n,r) => n+r.qty*r.price,0))}`, 'cart-grand-total'));
   }
   for (const count of document.querySelectorAll('[data-store-count]')) count.textContent = num.format(rows.reduce((n,r)=>n+r.qty,0));
 }
 window.Store = {num,money,el,link,url,image,get,add};
 render(); window.addEventListener('storage', e => { if (e.key === key || e.key === null) render(); });
})();
