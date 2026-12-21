(() => {
    'use strict';
    const dialog = document.getElementById('persian-date-picker');
    if (typeof dialog?.showModal !== 'function') return;
    const calendar = new Intl.DateTimeFormat('en-u-ca-persian-nu-latn', {
        year: 'numeric', month: 'numeric', day: 'numeric', timeZone: 'UTC'
    });
    if (calendar.resolvedOptions().calendar !== 'persian') return;
    const get = id => document.getElementById(`persian-picker-${id}`);
    const year = get('year'), month = get('month'), day = get('day'), apply = get('apply');
    const names = ['فروردین', 'اردیبهشت', 'خرداد', 'تیر', 'مرداد', 'شهریور', 'مهر', 'آبان', 'آذر', 'دی', 'بهمن', 'اسفند'];
    const digits = text => text.replace(/[۰-۹٠-٩]/g, c => String(c.charCodeAt(0) - (c >= '۰' ? 0x06f0 : 0x0660)));
    const today = new Date();
    const dayMs = 86400000;
    const todayUtc = Date.UTC(today.getFullYear(), today.getMonth(), today.getDate());
    let target;

    function parts(date) {
        const values = Object.fromEntries(calendar.formatToParts(date).map(p => [p.type, p.value]));
        return [Number(values.year), Number(values.month), Number(values.day)];
    }

    // Esfand has 29 or 30 days; the final supported year can also be partial.
    const lengths = new Map();
    function monthLength(y, m) {
        if (y < 9378 && m < 12) return m <= 6 ? 31 : 30;
        const key = y * 100 + m;
        if (lengths.has(key)) return lengths.get(key);
        let lo = Date.UTC(y + 621, 0, 1) / dayMs;
        let hi = (y === 9378 ? Date.UTC(9999, 11, 31) : Date.UTC(y + 622, 5, 1)) / dayMs;
        while (lo < hi) {
            const mid = Math.ceil((lo + hi) / 2);
            const [my, mm] = parts(mid * dayMs);
            if (my * 100 + mm <= key) lo = mid;
            else hi = mid - 1;
        }
        const [my, mm, md] = parts(lo * dayMs);
        const length = my === y && mm === m ? md : 0;
        lengths.set(key, length);
        return length;
    }

    names.forEach((name, i) => month.add(new Option(name, String(i + 1))));
    function refreshDays(wanted) {
        const raw = digits(year.value.trim());
        const y = /^\d{1,4}$/.test(raw) ? Number(raw) : 0;
        const count = y >= 1 && y <= 9378 ? monthLength(y, Number(month.value)) : 0;
        day.replaceChildren();
        for (let i = 1; i <= count; i++) day.add(new Option(i.toLocaleString('fa-IR'), String(i)));
        day.disabled = apply.disabled = !count;
        if (count) day.value = String(Math.min(Math.max(wanted || 1, 1), count));
    }

    function close(value) {
        if (value !== undefined) {
            target.value = value;
            target.dispatchEvent(new Event('input', { bubbles: true }));
            target.dispatchEvent(new Event('change', { bubbles: true }));
        }
        dialog.close();
    }

    function applyDate() {
        if (apply.disabled) return;
        const pad = (value, length) => String(Number(value)).padStart(length, '0');
        close(`${pad(digits(year.value.trim()), 4)}/${pad(month.value, 2)}/${pad(day.value, 2)}`);
    }

    year.addEventListener('input', () => refreshDays(Number(day.value)));
    month.addEventListener('change', () => refreshDays(Number(day.value)));
    apply.addEventListener('click', applyDate);
    get('clear').addEventListener('click', () => close(''));
    get('cancel').addEventListener('click', () => close());
    year.addEventListener('keydown', event => {
        if (event.key === 'Enter') {
            event.preventDefault();
            applyDate();
        }
    });

    document.querySelectorAll('[data-persian-date]').forEach(button => {
        const input = document.getElementById(button.dataset.persianDate);
        if (!input) return;
        button.hidden = false;
        button.addEventListener('click', () => {
            target = input;
            document.getElementById('persian-date-title').textContent = button.getAttribute('aria-label');
            const match = /^(\d{4})\/(\d{1,2})\/(\d{1,2})$/.exec(digits(input.value.trim()));
            const selected = match?.slice(1).map(Number);
            const [y, m, d] = selected && selected[0] >= 1 && selected[0] <= 9378 && selected[1] >= 1 && selected[1] <= 12 && selected[2] >= 1 && selected[2] <= monthLength(selected[0], selected[1])
                ? selected : parts(todayUtc);
            year.value = String(y);
            month.value = String(m);
            refreshDays(d);
            dialog.showModal();
            year.select();
        });
    });
})();
