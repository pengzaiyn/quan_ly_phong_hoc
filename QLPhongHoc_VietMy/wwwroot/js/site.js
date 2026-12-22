document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-theme-toggle]');
    if (!btn) return;
    var root = document.documentElement;
    var next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
    root.setAttribute('data-bs-theme', next);
    localStorage.setItem('qlph-theme', next);
    document.dispatchEvent(new CustomEvent('themechange', { detail: next }));
});

(function () {
    var pendingForm = null;
    var modalEl = null;
    var msgEl = null;
    var titleEl = null;
    var okBtn = null;

    function initModal() {
        modalEl = document.getElementById('confirmModal');
        if (!modalEl) return false;
        msgEl = modalEl.querySelector('[data-confirm-message]');
        titleEl = modalEl.querySelector('[data-confirm-title]');
        okBtn = modalEl.querySelector('[data-confirm-ok]');
        if (okBtn && !okBtn.dataset.bound) {
            okBtn.dataset.bound = '1';
            okBtn.addEventListener('click', function () {
                if (!pendingForm) return;
                var target = pendingForm;
                pendingForm = null;
                var instance = bootstrap.Modal.getInstance(modalEl);
                if (instance) instance.hide();
                target.dataset.confirmed = '1';
                target.requestSubmit();
            });
            modalEl.addEventListener('hidden.bs.modal', function () {
                pendingForm = null;
            });
        }
        return true;
    }

    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || !form.matches || !form.matches('form[data-confirm]')) return;
        if (form.dataset.confirmed === '1') {
            delete form.dataset.confirmed;
            return;
        }
        if (!initModal()) return;
        e.preventDefault();
        pendingForm = form;
        if (titleEl) titleEl.textContent = form.dataset.confirmTitle || 'Xác nhận thao tác';
        if (msgEl) msgEl.textContent = form.dataset.confirm || 'Bạn chắc chắn muốn thực hiện thao tác này?';
        if (okBtn) {
            okBtn.textContent = form.dataset.confirmOk || 'Đồng ý';
            okBtn.className = 'btn btn-sm ' + (form.dataset.confirmClass || 'btn-danger');
        }
        bootstrap.Modal.getOrCreateInstance(modalEl).show();
    });
})();
