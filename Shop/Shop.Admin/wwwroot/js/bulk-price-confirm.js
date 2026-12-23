(() => {
    const dialog = document.getElementById('bulk-confirm');
    const reopen = document.getElementById('bulk-confirm-open');
    if (!dialog || !reopen || typeof dialog.showModal !== 'function') return;
    reopen.hidden = false;
    reopen.addEventListener('click', () => dialog.showModal());
    dialog.addEventListener('close', () => reopen.focus());
    dialog.showModal();
})();
