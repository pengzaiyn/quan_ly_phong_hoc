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
    var pageLabel = grid.getAttribute('data-page-label') || 'phòng trống';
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
            meta.textContent = 'Hiển thị ' + showFrom + '–' + showTo + ' / ' + totalItems + ' ' + pageLabel;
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

(function () {
    var sessionRanges = {
        'Sáng': { start: '07:30', end: '11:30' },
        'Chiều': { start: '13:00', end: '17:00' },
        'Tối': { start: '18:30', end: '21:30' }
    };

    function inferSession(timeVal) {
        if (!timeVal || timeVal.indexOf(':') === -1) return null;
        var parts = timeVal.split(':');
        var hours = parseInt(parts[0], 10) + (parseInt(parts[1], 10) || 0) / 60;
        if (isNaN(hours)) return null;
        if (hours < 12) return 'Sáng';
        if (hours < 17.5) return 'Chiều';
        return 'Tối';
    }

    document.addEventListener('change', function (e) {
        var target = e.target;
        if (!target || !target.form) return;
        var form = target.form;

        if (target.matches('select[name="buoi"], select[name="Buoi"]')) {
            var range = sessionRanges[target.value];
            if (!range) return;
            var startInput = form.querySelector('input[name="gioBatDau"], input[name="GioBatDau"]');
            var endInput = form.querySelector('input[name="gioKetThuc"], input[name="GioKetThuc"]');
            if (startInput) startInput.value = range.start;
            if (endInput) endInput.value = range.end;
            return;
        }

        if (target.matches('input[name="gioBatDau"], input[name="GioBatDau"]')) {
            var buoiSelect = form.querySelector('select[name="buoi"], select[name="Buoi"]');
            var matched = inferSession(target.value);
            if (buoiSelect && matched && buoiSelect.value !== matched) {
                var hasOption = Array.prototype.some.call(buoiSelect.options, function (o) { return o.value === matched; });
                if (hasOption) buoiSelect.value = matched;
            }
        }
    });
})();

(function () {
    var contacts = {
        'dien-lanh': {
            name: 'Trần Văn Hùng',
            phone: '0988123456',
            specialty: 'Chuyên sửa điều hòa, điện chiếu sáng, quạt và cơ sở vật chất phòng học.'
        },
        'cntt-am-thanh': {
            name: 'Nguyễn Minh Quân',
            phone: '0912345678',
            specialty: 'Chuyên sửa máy chiếu, máy tính phòng Lab, hệ thống loa trợ giảng và micro.'
        },
        'tong-hop': {
            name: 'Tổ Trực Kỹ thuật CSVC',
            phone: '0903456789',
            specialty: 'Tiếp nhận bảo trì tổng hợp cho các cơ sở Phúc diễn, Đinh lê và Cầu Giấy.'
        }
    };

    var currentData = null;

    function detectTechKey(equipName) {
        var lower = (equipName || '').toLowerCase();
        if (/điều hòa|dieu hoa|quạt|đèn|điện|nước|bàn|ghế|cửa/.test(lower)) {
            return 'dien-lanh';
        }
        if (/máy chiếu|máy tính|pc|loa|micro|âm thanh|mạng|wifi|màn hình|bút/.test(lower)) {
            return 'cntt-am-thanh';
        }
        return 'tong-hop';
    }

    function applyPreset(key) {
        var nameEl = document.getElementById('repairTechName');
        var phoneEl = document.getElementById('repairPhoneInput');
        var specEl = document.getElementById('repairTechSpecialty');
        var errEl = document.getElementById('repairPhoneError');
        if (errEl) errEl.classList.add('d-none');

        var preset = contacts[key];
        if (preset) {
            if (nameEl) nameEl.value = preset.name;
            if (phoneEl) phoneEl.value = preset.phone;
            if (specEl) specEl.textContent = preset.specialty;
        } else {
            if (nameEl) nameEl.value = '';
            if (phoneEl) {
                phoneEl.value = '';
                phoneEl.focus();
            }
            if (specEl) specEl.textContent = 'Nhập trực tiếp tên và số điện thoại hoặc Zalo của thợ bên ngoài.';
        }
    }

    document.addEventListener('click', function (e) {
        var trigger = e.target.closest('[data-repair-trigger]');
        if (trigger) {
            var modalEl = document.getElementById('repairContactModal');
            if (!modalEl) return;

            currentData = {
                id: trigger.getAttribute('data-equip-id') || '',
                name: trigger.getAttribute('data-equip-name') || '',
                qty: trigger.getAttribute('data-equip-qty') || '1',
                status: trigger.getAttribute('data-equip-status') || 'Hong',
                note: trigger.getAttribute('data-equip-note') || '',
                room: trigger.getAttribute('data-room-code') || '',
                campus: trigger.getAttribute('data-room-campus') || ''
            };

            var titleEl = document.getElementById('repairEquipTitle');
            var metaEl = document.getElementById('repairRoomMeta');
            var badgeEl = document.getElementById('repairStatusBadge');
            var selectEl = document.getElementById('repairTechSelect');
            var noteEl = document.getElementById('repairNoteInput');
            var syncEl = document.getElementById('repairSyncDb');

            if (titleEl) titleEl.textContent = currentData.name + ' (Số lượng: ' + currentData.qty + ')';
            if (metaEl) {
                metaEl.textContent = 'Phòng ' + currentData.room + (currentData.campus ? ' · Cơ sở ' + currentData.campus : '');
            }
            if (badgeEl) {
                if (currentData.status === 'DangSuaChua') {
                    badgeEl.className = 'status-badge status-badge--warning';
                    badgeEl.textContent = 'Đang sửa chữa';
                } else {
                    badgeEl.className = 'status-badge status-badge--danger';
                    badgeEl.textContent = 'Hỏng';
                }
            }

            var techKey = detectTechKey(currentData.name);
            if (selectEl) selectEl.value = techKey;
            applyPreset(techKey);

            if (noteEl) noteEl.value = currentData.note;
            if (syncEl) syncEl.checked = currentData.status === 'Hong';

            bootstrap.Modal.getOrCreateInstance(modalEl).show();
            return;
        }

        var actionBtn = e.target.closest('[data-repair-action]');
        if (!actionBtn || !currentData) return;

        var phoneEl = document.getElementById('repairPhoneInput');
        var errEl = document.getElementById('repairPhoneError');
        var noteEl = document.getElementById('repairNoteInput');
        var syncEl = document.getElementById('repairSyncDb');
        var rawPhone = phoneEl ? phoneEl.value.trim() : '';
        var cleanPhone = rawPhone.replace(/[^\d+]/g, '');
        var digitCount = cleanPhone.replace(/\D/g, '').length;

        if (digitCount < 8) {
            if (errEl) errEl.classList.remove('d-none');
            if (phoneEl) phoneEl.focus();
            return;
        }
        if (errEl) errEl.classList.add('d-none');

        var action = actionBtn.getAttribute('data-repair-action');
        var detail = noteEl ? noteEl.value.trim() : '';

        if (action === 'zalo') {
            var zaloPhone = cleanPhone.replace(/^\+84/, '0').replace(/\D/g, '');
            window.open('https://zalo.me/' + zaloPhone, '_blank', 'noopener');
        } else if (action === 'sms') {
            var smsBody = '[CĐ Việt Mỹ] Báo sửa thiết bị: ' + currentData.name +
                ' (SL: ' + currentData.qty + ') tại phòng ' + currentData.room +
                (currentData.campus ? ' - ' + currentData.campus : '') +
                '. Tình trạng: ' + (detail || 'Cần kiểm tra sửa chữa.');
            var sep = /iPad|iPhone|iPod/i.test(navigator.userAgent) ? '&' : '?';
            var smsLink = document.createElement('a');
            smsLink.href = 'sms:' + cleanPhone + sep + 'body=' + encodeURIComponent(smsBody);
            document.body.appendChild(smsLink);
            smsLink.click();
            smsLink.remove();
        } else if (action === 'call') {
            var telLink = document.createElement('a');
            telLink.href = 'tel:' + cleanPhone;
            document.body.appendChild(telLink);
            telLink.click();
            telLink.remove();
        }

        if (syncEl && syncEl.checked) {
            var formId = document.getElementById('repairFormId');
            var formNote = document.getElementById('repairFormNote');
            var form = document.getElementById('repairDispatchForm');
            if (formId) formId.value = currentData.id;
            if (formNote) formNote.value = detail;
            if (form) {
                form.submit();
                return;
            }
        }

        var modalEl2 = document.getElementById('repairContactModal');
        if (modalEl2) {
            var inst = bootstrap.Modal.getInstance(modalEl2);
            if (inst) inst.hide();
        }
    });

    document.addEventListener('change', function (e) {
        if (e.target && e.target.id === 'repairTechSelect') {
            applyPreset(e.target.value);
        }
    });
})();
