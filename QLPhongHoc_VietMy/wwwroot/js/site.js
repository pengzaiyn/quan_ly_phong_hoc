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
    var root = document.querySelector('[data-u415]');
    if (!root) return;
    var ol = root.querySelector('.u415-ol');
    var moreLi = root.querySelector('[data-more]');
    var more = moreLi ? moreLi.querySelector('button') : null;
    var lis = Array.prototype.slice.call(root.querySelectorAll('li[data-step]'));
    if (!ol || !moreLi || !more || lis.length < 2) return;

    var rm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var cur = lis.length - 1;
    var open = false;

    function shut(li, v) {
        li.classList.toggle('is-shut', v);
        li.inert = v;
    }

    function isHiddenMid(i, compact) {
        if (i <= 0 || i >= cur) return false;
        if (compact) return cur >= 2 && i <= cur - 1;
        return cur >= 3 && i <= cur - 2;
    }

    function draw() {
        var compact = window.innerWidth < 576;
        var hiddenCount = 0;
        lis.forEach(function (li, i) {
            var midFold = !open && isHiddenMid(i, compact);
            if (midFold) hiddenCount++;
            var hide = i > cur || midFold;
            shut(li, hide);
            if (i > 0) {
                var a = li.querySelector('a');
                var c = li.querySelector('.u415-cur');
                if (a) a.hidden = i === cur;
                if (c) c.hidden = i !== cur;
            }
        });
        shut(moreLi, open || hiddenCount === 0);
        more.setAttribute('aria-expanded', String(open));
        if (hiddenCount > 0) {
            more.setAttribute('aria-label', 'Mở ' + hiddenCount + ' mục ẩn');
        }
    }

    more.addEventListener('click', function () {
        open = true;
        draw();
        var firstMid = lis[1] ? lis[1].querySelector('a') : null;
        if (firstMid) firstMid.focus({ preventScroll: true });
    });

    lis.forEach(function (li, i) {
        var link = li.querySelector('a');
        if (!link) return;
        link.addEventListener('click', function (e) {
            if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
            var href = link.getAttribute('href');
            if (!href || href === '#') {
                e.preventDefault();
                if (i === cur) return;
                cur = i;
                draw();
                return;
            }
            if (i < cur && !rm) {
                e.preventDefault();
                cur = i;
                draw();
                setTimeout(function () {
                    window.location.href = href;
                }, 220);
            }
        });
    });

    lis.forEach(function (li) { li.style.transition = 'none'; });
    moreLi.style.transition = 'none';
    draw();
    void ol.offsetWidth;
    lis.forEach(function (li) { li.style.transition = ''; });
    moreLi.style.transition = '';

    var wasCompact = window.innerWidth < 576;
    window.addEventListener('resize', function () {
        var nowCompact = window.innerWidth < 576;
        if (nowCompact !== wasCompact) {
            wasCompact = nowCompact;
            draw();
        }
    });
})();
