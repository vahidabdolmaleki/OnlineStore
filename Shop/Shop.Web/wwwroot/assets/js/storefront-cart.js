(() => {
 const key = 'zorofland-cart-v1';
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
     rows.forEach((r, i) => {
       const row = el('div', '', 'border rounded p-3 mb-2');
       row.append(link(r.name, url(r.id)), el('p', `${r.option ? `${r.option} · ` : ''}تعداد: ${num.format(r.qty)} · ${money(r.qty*r.price)}`, 'my-2'));
       const remove = el('button', 'حذف از سبد', 'btn btn-outline-danger btn-sm'); remove.type = 'button';
       remove.onclick = () => { if (confirm('این مورد از سبد خرید حذف شود؟')) { try { save(read().filter(x => x.id !== r.id || x.variant !== r.variant)); } catch { alert('ذخیرهٔ سبد ممکن نشد.'); } } };
       row.append(remove); target.append(row);
     });
     target.append(el('p', `جمع سبد: ${money(rows.reduce((n,r) => n+r.qty*r.price,0))}`, 'fw-bold mt-3'));
   }
   for (const count of document.querySelectorAll('[data-store-count]')) count.textContent = num.format(rows.reduce((n,r)=>n+r.qty,0));
 }
 window.Store = {num,money,el,link,url,image,get,add};
 render(); window.addEventListener('storage', e => { if (e.key === key || e.key === null) render(); });
})();
