document.querySelectorAll('form').forEach(form => {
    const fields = Array.from(form.querySelectorAll(
        'input[data-required-text], textarea[data-required-text], textarea[data-undo-reason]'
    )).filter(field =>
        field instanceof HTMLInputElement ||
        field instanceof HTMLTextAreaElement
    );

    if (fields.length === 0) return;

    fields.forEach(field => {
        field.addEventListener('input', () => {
            if (field.value.trim()) {
                field.classList.remove('is-invalid');
                field.removeAttribute('aria-invalid');
            }
        });
    });

    form.addEventListener('submit', event => {
        let firstInvalid = null;

        for (const field of fields) {
            if (field.matches(':disabled') || field.readOnly || field.value.trim()) {
                continue;
            }

            field.classList.add('is-invalid');
            field.setAttribute('aria-invalid', 'true');
            firstInvalid ??= field;
        }

        if (firstInvalid) {
            event.preventDefault();
            firstInvalid.focus();
        }
    });
});

const dialog = document.getElementById('order-confirm-dialog');
const message = document.getElementById('order-confirm-message');
const cancel = document.getElementById('order-confirm-cancel');
const accept = document.getElementById('order-confirm-accept');

if (dialog instanceof HTMLDialogElement &&
    message instanceof HTMLElement &&
    cancel instanceof HTMLButtonElement &&
    accept instanceof HTMLButtonElement) {

    cancel.addEventListener('click', () => dialog.close());

    document.querySelectorAll('form[data-confirm]').forEach(form => {
        if (!(form instanceof HTMLFormElement)) return;

        // const reason = form.querySelector('textarea[data-undo-reason]');
        // let confirmed = false;

        // if (reason instanceof HTMLTextAreaElement) {
        //     reason.addEventListener('input', () => {
        //         if (reason.value.trim()) {
        //             reason.classList.remove('is-invalid');
        //             reason.removeAttribute('aria-invalid');
        //         }
        //     });
        // }

        // form.addEventListener('submit', event => {
        //     if (event.defaultPrevented) return;

        //     if (reason instanceof HTMLTextAreaElement &&
        //         !reason.value.trim()) {
        //         event.preventDefault();
        //         reason.classList.add('is-invalid');
        //         reason.setAttribute('aria-invalid', 'true');
        //         reason.focus();
        //         return;
        //     }
        let confirmed = false;

        form.addEventListener('submit', event => {
            if (event.defaultPrevented) return;

            if (confirmed) return;
            event.preventDefault();

            message.textContent = form.dataset.confirm ?? '';
            accept.textContent = form.dataset.confirmAction ?? 'تأیید';
            accept.className = form.dataset.confirmDanger === 'true'
                ? 'btn btn-danger'
                : 'btn btn-primary';

            accept.onclick = () => {
                dialog.close();
                confirmed = true;
                try {
                    form.requestSubmit();
                } finally {
                    confirmed = false;
                }
            };

            dialog.showModal();
        });
    });
}

const toast = document.getElementById('shipping-toast');
const bootstrapApi = Reflect.get(window, 'bootstrap');

if (toast && bootstrapApi?.Toast) {
    bootstrapApi.Toast.getOrCreateInstance(toast).show();
}


(() => {
    const toast = document.getElementById('admin-success-toast');
    const bootstrapApi = Reflect.get(window, 'bootstrap');

    if (toast && bootstrapApi?.Toast) {
        bootstrapApi.Toast.getOrCreateInstance(toast).show();
    }
})();
