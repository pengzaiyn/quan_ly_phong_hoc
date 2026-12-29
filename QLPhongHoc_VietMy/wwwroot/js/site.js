document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-theme-toggle]');
    if (!btn) return;
    if (window.matchMedia('(min-width: 992px)').matches) {
        e.preventDefault();
        return;
    }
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

(function () {
    var mq = window.matchMedia('(min-width: 992px)');
    var rm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var pop = null;
    var root = null;
    var bd = null;
    var pc = null;
    var lamp = null;
    var live = null;
    var cap = null;
    var activeBtn = null;
    var hideTimer = null;

    var PX = 150, PY = -40, AX = 176, AY = 126, RX = 176, RY = 206, PULL = 26;
    function S() { return { v: 0, t: 0, s: 0 }; }
    var by = S(), bx = S(), lm = S();
    var on = false, drag = null, raf = 0, ticked = false, skip = false;

    function isDark() {
        return document.documentElement.getAttribute('data-bs-theme') === 'dark';
    }

    function syncFromTheme() {
        on = !isDark();
        if (root) root.classList.toggle('is-on', on);
        if (bd) bd.setAttribute('aria-checked', String(on));
        if (cap) cap.textContent = on ? 'Kéo dây để tắt đèn' : 'Kéo dây để bật đèn';
    }

    function paint() {
        if (!pc || !lamp || !bd) return;
        var th = lm.v * Math.PI / 180, c = Math.cos(th), s = Math.sin(th);
        var ax = PX + (AX - PX) * c - (AY - PY) * s, ay = PY + (AX - PX) * s + (AY - PY) * c;
        var ex = RX + bx.v, ey = RY + by.v;
        var mx = (ax + ex) / 2 - bx.s * 0.012, my = (ay + ey) / 2;
        pc.setAttribute('d', 'M' + ax.toFixed(2) + ' ' + ay.toFixed(2) + 'Q' + mx.toFixed(2) + ' ' + my.toFixed(2) + ' ' + ex.toFixed(2) + ' ' + ey.toFixed(2));
        lamp.setAttribute('transform', 'rotate(' + lm.v.toFixed(3) + ' ' + PX + ' ' + PY + ')');
        bd.style.setProperty('--u465-bx', bx.v.toFixed(2) + 'px');
        bd.style.setProperty('--u465-by', by.v.toFixed(2) + 'px');
        bd.style.setProperty('--u465-br', (-Math.atan2(ex - mx, ey - my) * 180 / Math.PI).toFixed(2) + 'deg');
    }

    function step(p, k, c, dt) {
        var a = k * (p.t - p.v) - c * p.s;
        p.s += a * dt;
        p.v += p.s * dt;
    }

    function frame() {
        raf = 0;
        if (!root || !root.isConnected) return;
        for (var i = 0; i < 4; i++) {
            if (!drag) {
                step(by, 210, 6.5, 1 / 240);
                step(bx, 34, 1.6, 1 / 240);
            }
            step(lm, 26, 2.2, 1 / 240);
        }
        paint();
        var calm = [by, bx, lm].every(function (p) { return Math.abs(p.v - p.t) < 0.02 && Math.abs(p.s) < 0.05; });
        if (drag || !calm) raf = requestAnimationFrame(frame);
        else {
            by.v = bx.v = lm.v = 0;
            paint();
        }
    }

    function run() {
        if (!raf) raf = requestAnimationFrame(frame);
    }

    function toggle() {
        var next = isDark() ? 'light' : 'dark';
        document.documentElement.setAttribute('data-bs-theme', next);
        localStorage.setItem('qlph-theme', next);
        document.dispatchEvent(new CustomEvent('themechange', { detail: next }));
        syncFromTheme();
        if (live) live.textContent = on ? 'Light on' : 'Light off';
    }

    function release(fromY, sway) {
        if (rm) {
            by.v = bx.v = lm.v = 0;
            by.s = bx.s = lm.s = 0;
            paint();
            return;
        }
        by.v = fromY;
        by.s = -fromY * 6;
        bx.s += sway;
        lm.s += sway * 0.05 + (fromY > 0 ? 3 : 0);
        run();
    }

    function ensurePopover() {
        if (pop) return pop;
        pop = document.createElement('div');
        pop.className = 'u465-pop';
        pop.innerHTML =
            '<div class="u465-stage">' +
            '<div class="u465">' +
            '<svg class="u465-sv" viewBox="0 0 340 300" aria-hidden="true">' +
            '<defs>' +
            '<linearGradient id="u465-cone" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFD58A" stop-opacity=".62"/><stop offset=".55" stop-color="#FFC56E" stop-opacity=".2"/><stop offset="1" stop-color="#FFB85C" stop-opacity="0"/></linearGradient>' +
            '<radialGradient id="u465-glow" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#FFE3A0" stop-opacity=".75"/><stop offset=".4" stop-color="#FFC977" stop-opacity=".28"/><stop offset="1" stop-color="#FFB45C" stop-opacity="0"/></radialGradient>' +
            '<radialGradient id="u465-pool" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#FFCF80" stop-opacity=".42"/><stop offset="1" stop-color="#FFCF80" stop-opacity="0"/></radialGradient>' +
            '<linearGradient id="u465-sh" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#F6C861"/><stop offset=".6" stop-color="#E4A436"/><stop offset="1" stop-color="#C98722"/></linearGradient>' +
            '<linearGradient id="u465-br" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#9C7432"/><stop offset=".4" stop-color="#E8C77F"/><stop offset="1" stop-color="#8E672A"/></linearGradient>' +
            '</defs>' +
            '<g transform="translate(20 0)">' +
            '<g class="u465-lamp">' +
            '<g class="u465-ln">' +
            '<path d="M98 130h104l92 176H6z" fill="url(#u465-cone)"/>' +
            '<ellipse cx="150" cy="282" rx="128" ry="18" fill="url(#u465-pool)"/>' +
            '<circle cx="150" cy="132" r="92" fill="url(#u465-glow)"/>' +
            '</g>' +
            '<path class="u465-cd" d="M150 -40V58"/>' +
            '<rect x="141" y="54" width="18" height="16" rx="3" fill="url(#u465-br)"/>' +
            '<path d="M86 128c0-34 26-60 64-60s64 26 64 60z" fill="url(#u465-sh)"/>' +
            '<path d="M141 70.5c3 1.6 15 1.6 18 0" fill="none" stroke="#9C6E22" stroke-opacity=".45" stroke-width="2" stroke-linecap="round"/>' +
            '<path d="M100 112c4-20 20-34 40-38" fill="none" stroke="#FFF2C8" stroke-opacity=".55" stroke-width="4" stroke-linecap="round"/>' +
            '<ellipse class="u465-in" cx="150" cy="128" rx="64" ry="7" fill="#7E5A22"/>' +
            '<circle class="u465-bu" cx="150" cy="132" r="12" fill="#EEE8DA"/>' +
            '<path d="M145 130c2-3 8-3 10 0" fill="none" stroke="#C9A35F" stroke-width="1.2" stroke-linecap="round" opacity=".8"/>' +
            '</g>' +
            '<path class="u465-pc" d="M176 126V206"/>' +
            '</g>' +
            '</svg>' +
            '<button type="button" class="u465-bd" role="switch" aria-checked="false" aria-label="Đèn Sáng Tối">' +
            '<svg viewBox="0 0 18 28" aria-hidden="true"><path d="M9 1.5c1.2 0 2 .9 2 2.2v1.6c3.6 1.6 5.6 5.6 5.6 10.4 0 6-3.4 10.3-7.6 10.3S1.4 21.7 1.4 15.7c0-4.8 2-8.8 5.6-10.4V3.7c0-1.3.8-2.2 2-2.2z" fill="#B97A42"/><path d="M5.2 11.5c-1 1.6-1.4 3.4-1.3 5.4" fill="none" stroke="#E8B884" stroke-width="1.6" stroke-linecap="round"/><path d="M12.6 9.6c1.4 1.4 2.2 3.4 2.4 5.6M3.4 19.4c1.6.8 3.4 1.2 5.6 1.2" fill="none" stroke="#8E5A2C" stroke-width=".9" stroke-linecap="round" opacity=".6"/></svg>' +
            '</button>' +
            '<p class="u465-live" role="status"></p>' +
            '</div>' +
            '</div>' +
            '<div class="u465-cap"></div>';

        document.body.appendChild(pop);

        root = pop.querySelector('.u465');
        bd = root.querySelector('.u465-bd');
        pc = root.querySelector('.u465-pc');
        lamp = root.querySelector('.u465-lamp');
        live = root.querySelector('.u465-live');
        cap = pop.querySelector('.u465-cap');

        var uid = 'u465' + Math.random().toString(36).slice(2, 7);
        root.querySelectorAll('svg [id]').forEach(function (n) {
            var o = n.id;
            n.id = uid + o;
            root.querySelectorAll('[fill="url(#' + o + ')"]').forEach(function (m) {
                m.setAttribute('fill', 'url(#' + uid + o + ')');
            });
        });

        pop.addEventListener('mouseenter', function () {
            clearTimeout(hideTimer);
        });
        pop.addEventListener('mouseleave', function () {
            if (!drag) scheduleHide();
        });

        bd.addEventListener('pointerdown', function (e) {
            if (e.button !== 0) return;
            e.preventDefault();
            e.stopPropagation();
            clearTimeout(hideTimer);
            var r = root.getBoundingClientRect();
            drag = { x: e.clientX, y: e.clientY, k: root.offsetWidth / (r.width || 1), bx: bx.v, moved: false };
            ticked = false;
            by.s = bx.s = 0;
            try { bd.setPointerCapture(e.pointerId); } catch (er) { }
            run();
        });

        bd.addEventListener('pointermove', function (e) {
            if (!drag) return;
            var dx = (e.clientX - drag.x) * drag.k, dy = (e.clientY - drag.y) * drag.k;
            if (Math.abs(dx) + Math.abs(dy) > 3) drag.moved = true;
            by.v = dy > 0 ? 64 * (1 - Math.exp(-dy / 64)) : dy * 0.12;
            bx.v = Math.max(-26, Math.min(26, drag.bx + dx * 0.45));
            if (!ticked && by.v > PULL) {
                ticked = true;
                bd.classList.remove('is-tick');
                void bd.offsetWidth;
                bd.classList.add('is-tick');
            }
            paint();
        });

        function up() {
            if (!drag) return;
            var d = drag;
            drag = null;
            if (!d.moved) return;
            skip = true;
            setTimeout(function () { skip = false; }, 0);
            if (by.v > PULL) toggle();
            release(by.v, bx.v * -2 + (by.v > PULL ? 40 : 0));
        }

        bd.addEventListener('pointerup', up);
        bd.addEventListener('pointercancel', up);
        bd.addEventListener('click', function () {
            if (skip) {
                skip = false;
                return;
            }
            toggle();
            release(40, 46);
        });

        syncFromTheme();
        paint();
        return pop;
    }

    function positionPopover(btn) {
        var el = ensurePopover();
        var rect = btn.getBoundingClientRect();
        var popWidth = 210;
        var left = rect.left + rect.width / 2 - popWidth / 2;
        left = Math.max(8, Math.min(window.innerWidth - popWidth - 8, left));
        el.style.top = (rect.bottom + 8) + 'px';
        el.style.left = left + 'px';
    }

    function showFor(btn) {
        if (!mq.matches) return;
        clearTimeout(hideTimer);
        activeBtn = btn;
        ensurePopover();
        syncFromTheme();
        positionPopover(btn);
        pop.classList.add('is-open');
    }

    function scheduleHide() {
        clearTimeout(hideTimer);
        hideTimer = setTimeout(function () {
            if (pop && !drag) pop.classList.remove('is-open');
            activeBtn = null;
        }, 180);
    }

    document.addEventListener('mouseover', function (e) {
        var btn = e.target.closest('[data-theme-toggle]');
        if (btn) showFor(btn);
    });

    document.addEventListener('mouseout', function (e) {
        var btn = e.target.closest('[data-theme-toggle]');
        if (btn && !btn.contains(e.relatedTarget)) scheduleHide();
    });

    document.addEventListener('themechange', syncFromTheme);
    window.addEventListener('resize', function () {
        if (!mq.matches && pop) pop.classList.remove('is-open');
        else if (activeBtn && pop && pop.classList.contains('is-open')) positionPopover(activeBtn);
    });
    window.addEventListener('scroll', function () {
        if (activeBtn && pop && pop.classList.contains('is-open')) positionPopover(activeBtn);
    }, { passive: true });
})();

(function () {
    var timer = null;
    var overlay = null;

    function detectKind(targetPath) {
        var p = (targetPath || window.location.pathname || '').toLowerCase();
        if (p === '/' || p.indexOf('/home') === 0 || p.indexOf('/timetable') === 0) return 'cards';
        return 'table';
    }

    function buildCardsHtml() {
        var card =
            '<div class="skel-card">' +
            '<div class="d-flex justify-content-between align-items-center gap-2">' +
            '<div class="skel-block" style="height:20px;width:42%;border-radius:999px"></div>' +
            '<div class="skel-block" style="height:22px;width:68px;border-radius:999px"></div>' +
            '</div>' +
            '<div class="skel-block" style="height:18px;width:66%"></div>' +
            '<div class="skel-block" style="height:14px;width:90%"></div>' +
            '<div class="skel-block" style="height:14px;width:54%"></div>' +
            '</div>';
        return '<div class="skel-cards">' + card + card + card + card + card + card + '</div>';
    }

    function buildTableHtml() {
        var row =
            '<div class="skel-row">' +
            '<div class="skel-block" style="height:15px"></div>' +
            '<div class="skel-block" style="height:15px"></div>' +
            '<div class="skel-block" style="height:15px"></div>' +
            '<div class="skel-block" style="height:15px"></div>' +
            '<div class="skel-block" style="height:15px"></div>' +
            '</div>';
        return '<div class="skel-table">' + row + row + row + row + row + row + row + row + '</div>';
    }

    function showSkeleton(targetPath) {
        var host = document.querySelector('.app-content');
        if (!host) return;
        clearTimeout(timer);
        timer = setTimeout(function () {
            if (!overlay) {
                overlay = document.createElement('div');
                overlay.className = 'skel-overlay';
                overlay.setAttribute('aria-hidden', 'true');
            }
            var body = detectKind(targetPath) === 'cards' ? buildCardsHtml() : buildTableHtml();
            overlay.innerHTML =
                '<div class="skel-head">' +
                '<div style="flex:1;max-width:340px">' +
                '<div class="skel-block mb-2" style="height:26px;width:72%"></div>' +
                '<div class="skel-block" style="height:14px;width:95%"></div>' +
                '</div>' +
                '<div class="skel-block" style="height:32px;width:140px;border-radius:8px"></div>' +
                '</div>' +
                '<div class="skel-filter">' +
                '<div class="skel-block" style="height:34px"></div>' +
                '<div class="skel-block" style="height:34px"></div>' +
                '<div class="skel-block" style="height:34px"></div>' +
                '<div class="skel-block" style="height:34px"></div>' +
                '</div>' +
                body;
            if (!overlay.isConnected) host.appendChild(overlay);
            void overlay.offsetWidth;
            overlay.classList.add('is-visible');
        }, 150);
    }

    function hideSkeleton() {
        clearTimeout(timer);
        if (overlay) overlay.classList.remove('is-visible');
    }

    document.addEventListener('click', function (e) {
        if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        var a = e.target.closest('a[href]');
        if (!a) return;
        if (a.hasAttribute('download') || a.getAttribute('target') === '_blank' || a.hasAttribute('data-bs-toggle')) return;
        var raw = a.getAttribute('href') || '';
        if (!raw || raw.charAt(0) === '#' || raw.indexOf('javascript:') === 0 || raw.indexOf('mailto:') === 0 || raw.indexOf('tel:') === 0) return;
        try {
            var url = new URL(a.href, window.location.href);
            if (url.origin !== window.location.origin) return;
            if (url.pathname === window.location.pathname && url.search === window.location.search && url.hash) return;
            showSkeleton(url.pathname);
        } catch (er) { }
    });

    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || e.defaultPrevented) return;
        if (form.matches && form.matches('form[data-confirm]') && form.dataset.confirmed !== '1') return;
        if (form.getAttribute('target') === '_blank') return;
        var actionAttr = form.getAttribute('action') || window.location.pathname;
        if (actionAttr.toLowerCase().indexOf('exportcsv') !== -1 || actionAttr.toLowerCase().indexOf('download') !== -1) return;
        try {
            var url = new URL(actionAttr, window.location.href);
            showSkeleton(url.pathname);
        } catch (er) {
            showSkeleton(window.location.pathname);
        }
    });

    window.addEventListener('pageshow', hideSkeleton);
    window.addEventListener('pagehide', hideSkeleton);
})();

(function () {
    var rm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (rm || !('IntersectionObserver' in window)) return;

    var host = document.querySelector('.app-content');
    if (!host) return;

    var selector = '.filter-bar, .day-picker, .kpi-card, .card-clean, .form-section, .tt-card, .room-card';
    var targets = Array.prototype.slice.call(host.querySelectorAll(selector));
    if (!targets.length) return;

    var revealBatch = 0;
    var batchTimer = null;

    var io = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) return;
            var el = entry.target;
            var delay = Math.min(revealBatch, 6) * 35;
            revealBatch++;
            clearTimeout(batchTimer);
            batchTimer = setTimeout(function () { revealBatch = 0; }, 120);
            el.style.setProperty('--reveal-delay', delay + 'ms');
            el.classList.add('is-revealed');
            io.unobserve(el);
        });
    }, { threshold: 0.04, rootMargin: '0px 0px -24px 0px' });

    targets.forEach(function (el) {
        if (el.closest('.modal')) return;
        el.classList.add('reveal-item');
        io.observe(el);
    });

    host.addEventListener('click', function (e) {
        if (!e.target.closest('[data-u449]')) return;
        setTimeout(function () {
            var hiddenItems = host.querySelectorAll('.reveal-item:not(.is-revealed)');
            hiddenItems.forEach(function (el) {
                var rect = el.getBoundingClientRect();
                if (rect.width > 0 && rect.height > 0 && rect.top < window.innerHeight + 60) {
                    el.style.setProperty('--reveal-delay', '0ms');
                    el.classList.add('is-revealed');
                    io.unobserve(el);
                }
            });
        }, 30);
    });
})();
