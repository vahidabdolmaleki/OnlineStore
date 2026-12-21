(function () {
  'use strict';
  var root = document.querySelector('.ol');
  if (!root) return;

  /* ───── نرمال‌سازی متن فارسی برای جستجو ───── */
  function norm(s) {
    return String(s || '')
      .toLowerCase()
      .replace(/ي/g, 'ی').replace(/ك/g, 'ک')
      .replace(/[۰-۹]/g, function (d) { return d.charCodeAt(0) - 1776; })
      .replace(/[٠-٩]/g, function (d) { return d.charCodeAt(0) - 1632; })
      .replace(/[\u200c\u200e\u200f]/g, ' ')
      .replace(/\s+/g, ' ').trim();
  }

  var rows = Array.prototype.slice.call(root.querySelectorAll('[data-row]'));
  rows.forEach(function (r, i) {
    r.dataset.n = norm(r.getAttribute('data-search'));
  });

  /* انیمیشن ورود پلکانی */
  var tableRows = root.querySelectorAll('.ol-table [data-row]');
  Array.prototype.forEach.call(tableRows, function (r, i) { r.style.animationDelay = Math.min(i, 14) * 28 + 'ms'; });
  Array.prototype.forEach.call(root.querySelectorAll('.ol-ocard'), function (r, i) { r.style.animationDelay = Math.min(i, 10) * 40 + 'ms'; });

  /* ───── جستجو ───── */
  var input = document.getElementById('olSearch');
  var shown = document.getElementById('olShown');
  var none = document.getElementById('olNoMatch');
  var tablewrap = root.querySelector('.ol-tablewrap');
  var cards = root.querySelector('.ol-cards');

  function applyFilter() {
    var q = norm(input.value);
    var parts = q ? q.split(' ') : [];
    var visibleTable = 0;
    rows.forEach(function (r) {
      var ok = parts.every(function (p) { return r.dataset.n.indexOf(p) !== -1; });
      r.hidden = !ok;
      if (ok && r.tagName === 'TR') visibleTable++;
    });
    if (shown) shown.textContent = visibleTable;
    if (none) none.hidden = visibleTable !== 0;
    if (tablewrap) tablewrap.classList.toggle('is-empty', visibleTable === 0);
    if (cards) cards.classList.toggle('is-empty', visibleTable === 0);
  }
  if (input) input.addEventListener('input', applyFilter);

  /* کلید / برای رفتن به جستجو */
  document.addEventListener('keydown', function (e) {
    var t = e.target, tag = t && t.tagName;
    if (e.key === '/' && input && tag !== 'INPUT' && tag !== 'TEXTAREA' && tag !== 'SELECT' && !e.ctrlKey && !e.metaKey) {
      e.preventDefault(); input.focus(); input.select();
    }
    if (e.key === 'Escape' && document.activeElement === input) { input.value = ''; applyFilter(); input.blur(); }
  });

  /* ───── فیلتر پرداخت: ارسال خودکار ───── */
  var auto = root.querySelector('select[data-autosubmit]');
  if (auto) auto.addEventListener('change', function () { auto.form.submit(); });

  /* ───── toast ───── */
  var toastEl, toastTimer;
  function toast(msg) {
    if (!toastEl) {
      toastEl = document.createElement('div');
      toastEl.className = 'ol-toast';
      toastEl.setAttribute('role', 'status');
      document.body.appendChild(toastEl);
    }
    toastEl.textContent = msg;
    toastEl.classList.add('on');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { toastEl.classList.remove('on'); }, 1800);
  }

  function copyText(text) {
    if (navigator.clipboard && window.isSecureContext) return navigator.clipboard.writeText(text);
    return new Promise(function (resolve, reject) {
      var ta = document.createElement('textarea');
      ta.value = text; ta.setAttribute('readonly', '');
      ta.style.position = 'fixed'; ta.style.opacity = '0';
      document.body.appendChild(ta); ta.select();
      try { document.execCommand('copy') ? resolve() : reject(); } catch (err) { reject(err); }
      document.body.removeChild(ta);
    });
  }

  /* ───── کپی شماره سفارش + کلیک روی ردیف ───── */
  root.addEventListener('click', function (e) {
    var btn = e.target.closest('.ol-copy');
    if (btn) {
      e.preventDefault(); e.stopPropagation();
      copyText(btn.getAttribute('data-copy')).then(
        function () { toast('شماره سفارش کپی شد'); },
        function () { toast('کپی انجام نشد'); });
      return;
    }
    if (e.target.closest('a,button,input,select,label')) return;
    var row = e.target.closest('[data-href]');
    if (!row) return;
    var href = row.getAttribute('data-href');
    if (!href) return;
    if (e.ctrlKey || e.metaKey) window.open(href, '_blank'); else window.location.href = href;
  });
})();
