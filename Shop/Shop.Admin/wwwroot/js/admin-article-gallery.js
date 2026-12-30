document.querySelectorAll('[data-article-gallery]').forEach(gallery => {
    const rows = gallery.querySelector('[data-gallery-rows]');
    const template = gallery.querySelector('[data-gallery-template]');
    const add = gallery.querySelector('[data-add-image]');
    const featured = gallery.querySelector('[data-featured]');
    const field = (row, key) => row.querySelector(`[data-field="${key}"]`);
    const key = (row, i) => row.querySelector('[data-gallery-file]').files.length ? `new:${i}` : field(row, 'Url').value;
    function sync(selected = featured.selectedOptions[0]?.galleryRow || featured.value) {
        Array.from(featured.options).filter(o => o.value && o.value !== 'keep').forEach(o => o.remove());
        Array.from(rows.children).forEach((row, i) => {
            row.querySelectorAll('[data-field]').forEach(input => input.name = `Images[${i}].${input.dataset.field}`);
            const input = row.querySelector('[data-gallery-file]');
            input.name = `Photos[${i}]`;
            const url = key(row, i);
            if (url) {
                const option = new Option(`عکس ${i + 1} — ${field(row, 'AltText').value.trim() || input.files[0]?.name || field(row, 'FileName').value}`, url);
                option.galleryRow = row;
                featured.add(option);
            }
            const preview = row.querySelector('[data-image-preview]');
            if (preview.objectUrl) URL.revokeObjectURL(preview.objectUrl);
            preview.objectUrl = input.files.length ? URL.createObjectURL(input.files[0]) : null;
            preview.removeAttribute('src');
            preview.hidden = true;
            try {
                const src = preview.objectUrl || (url && new URL(url, gallery.dataset.imageBase || location.href).href);
                if (src && /^(blob:|https?:)/.test(src)) { preview.src = src; preview.hidden = false; }
            } catch { /* Invalid stored image URL. */ }
        });
        const option = Array.from(featured.options).find(o => o.galleryRow === selected || o.value === selected);
        if (option) option.selected = true;
        else featured.value = '';
        add.disabled = rows.children.length >= 100;
    }
    add.addEventListener('click', () => {
        if (rows.children.length >= 100) return;
        rows.append(template.content.cloneNode(true));
        sync();
        rows.lastElementChild.querySelector('[data-gallery-file]').focus();
    });
    rows.addEventListener('click', event => {
        const remove = event.target.closest('[data-remove-image]');
        if (!remove) return;
        const row = remove.closest('[data-image-row]');
        const localUrl = row.querySelector('[data-image-preview]').objectUrl;
        if (localUrl) URL.revokeObjectURL(localUrl);
        row.remove();
        sync();
        add.focus();
    });
    rows.addEventListener('input', event => {
        if (event.target.matches('[data-field="AltText"]')) sync();
    });
    rows.addEventListener('change', event => {
        const input = event.target;
        if (!input.matches('[data-gallery-file]')) return;
        const row = input.closest('[data-image-row]');
        const status = row.querySelector('[data-upload-status]');
        const file = input.files[0];
        if (file && (file.size > 500 * 1024 || file.size < 12)) {
            input.value = '';
            status.textContent = 'حجم عکس معتبر نیست؛ سقف ۵۰۰ کیلوبایت است.';
        } else {
            status.textContent = file ? `انتخاب شد: ${file.name} — با ذخیرهٔ مقاله ارسال می‌شود.` : field(row, 'FileName').value;
        }
        sync();
    });
    gallery.closest('form').addEventListener('submit', event => {
        const empty = Array.from(rows.children).find((row, i) => !key(row, i));
        if (!empty) return;
        event.preventDefault();
        gallery.querySelector('[data-gallery-message]').textContent = 'برای ردیف خالی عکس انتخاب کنید یا ردیف را بردارید.';
        empty.querySelector('[data-gallery-file]').focus();
    });
    sync();
});
