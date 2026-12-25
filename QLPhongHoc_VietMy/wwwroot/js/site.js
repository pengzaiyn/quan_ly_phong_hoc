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

(function () {
    var grid = document.querySelector('[data-paged-grid]');
    var pager = document.querySelector('[data-u449]');
    if (!grid || !pager) return;

    var items = Array.prototype.slice.call(grid.querySelectorAll('[data-paged-item]'));
    var pageSize = parseInt(grid.getAttribute('data-page-size') || '6', 10);
    var totalItems = items.length;
    var totalPages = Math.ceil(totalItems / pageSize);
    if (totalPages <= 1) {
        pager.hidden = true;
        return;
    }

    var sl = pager.querySelector('[data-u449-slots]');
    var pill = pager.querySelector('.u449-pill');
    var pv = pager.querySelector('.u449-pv');
    var nx = pager.querySelector('.u449-nx');
    var meta = pager.querySelector('[data-u449-meta]');
    var live = pager.querySelector('.u449-live');
    var slotCount = Math.min(7, totalPages);
    var cur = 1;
    var slots = [];

    for (var k = 0; k < slotCount; k++) {
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'u449-n';
        btn.innerHTML = '<span></span>';
        sl.appendChild(btn);
        slots.push(btn);
    }

    function win(c) {
        if (totalPages <= 7) {
            var arr = [];
            for (var i = 1; i <= totalPages; i++) arr.push(i);
            return arr;
        }
        if (c <= 4) return [1, 2, 3, 4, 5, '', totalPages];
        if (c >= totalPages - 3) return [1, '', totalPages - 4, totalPages - 3, totalPages - 2, totalPages - 1, totalPages];
        return [1, '', c - 1, c, c + 1, '', totalPages];
    }

    function applyPageItems() {
        var start = (cur - 1) * pageSize;
        var end = start + pageSize;
        items.forEach(function (el, idx) {
            el.classList.toggle('d-none', idx < start || idx >= end);
        });
        if (meta) {
            var showFrom = start + 1;
            var showTo = Math.min(end, totalItems);
            meta.textContent = 'Hiển thị ' + showFrom + '–' + showTo + ' / ' + totalItems + ' phòng trống';
        }
    }

    function render(back) {
        var nums = win(cur);
        nums.forEach(function (v, idx) {
            var b = slots[idx];
            var old = b.getAttribute('data-v');
            b.classList.toggle('is-dots', v === '');
            if (v === '') {
                b.setAttribute('aria-hidden', 'true');
                b.tabIndex = -1;
                b.removeAttribute('aria-label');
            } else {
                b.removeAttribute('aria-hidden');
                b.tabIndex = 0;
                b.setAttribute('aria-label', 'Trang ' + v);
            }
            if (v === cur) b.setAttribute('aria-current', 'page');
            else b.removeAttribute('aria-current');

            if (old === String(v)) return;
            b.setAttribute('data-v', v);
            var txt = v === '' ? '…' : String(v);
            if (old === null) {
                b.firstChild.textContent = txt;
                return;
            }
            b.querySelectorAll('.is-out').forEach(function (s) { s.remove(); });
            var o = b.querySelector('span');
            var s = document.createElement('span');
            s.textContent = txt;
            s.className = 'is-in';
            b.classList.toggle('is-back', !!back);
            o.className = 'is-out';
            b.appendChild(s);
            setTimeout(function () {
                if (o.isConnected) o.remove();
            }, 320);
        });

        var at = nums.indexOf(cur);
        pill.style.setProperty('--x', (at * 34) + 'px');
        pv.disabled = cur === 1;
        nx.disabled = cur === totalPages;
        applyPageItems();
    }

    function go(n) {
        n = Math.max(1, Math.min(totalPages, n));
        if (n === cur) return;
        var back = n < cur;
        cur = n;
        pill.classList.remove('is-sq');
        void pill.offsetWidth;
        pill.classList.add('is-sq');
        render(back);
        if (live) live.textContent = 'Trang ' + cur;
    }

    slots.forEach(function (b) {
        b.addEventListener('click', function () {
            var v = b.getAttribute('data-v');
            if (v) go(Number(v));
        });
    });
    pv.addEventListener('click', function () { go(cur - 1); });
    nx.addEventListener('click', function () { go(cur + 1); });

    pager.hidden = false;
    render(false);
})();
