const productSearch = document.getElementById('product-search');
const productRows = [...document.querySelectorAll('[data-product-row]')];
const productNoMatch = document.getElementById('product-no-match');
const normalizeProductSearch = value => value.trim().toLowerCase().replace(/ي/g, 'ی').replace(/ك/g, 'ک');
productSearch?.addEventListener('input', () => {
    const query = normalizeProductSearch(productSearch.value);
    let matches = 0;
    for (const row of productRows) {
        row.hidden = !normalizeProductSearch(row.dataset.search).includes(query);
        if (!row.hidden) matches++;
    }
    if (productNoMatch) productNoMatch.hidden = matches > 0;
});
