/* Binus Marketplace - shared client script.
   WebClient hanya berkomunikasi dengan Backend API lewat HTTP (fetch). */
(function () {
  'use strict';

  var TOKEN_KEY = 'bm_token';
  var cfg = window.APP || { apiBase: '', isPublic: false };

  var PLACEHOLDER_IMG = 'data:image/svg+xml;utf8,' + encodeURIComponent(
    '<svg xmlns="http://www.w3.org/2000/svg" width="400" height="300" viewBox="0 0 400 300">' +
    '<rect width="400" height="300" fill="#d9d9de"/><circle cx="150" cy="115" r="20" fill="#b4b4bd"/>' +
    '<path d="M70 240l80-85 50 55 40-40 90 70z" fill="#b4b4bd"/></svg>');
  var DEFAULT_AVATAR = 'data:image/svg+xml;utf8,' + encodeURIComponent(
    '<svg xmlns="http://www.w3.org/2000/svg" width="80" height="80" viewBox="0 0 80 80">' +
    '<rect width="80" height="80" fill="#fff"/><circle cx="40" cy="30" r="15" fill="#fff" stroke="#222" stroke-width="3"/>' +
    '<path d="M12 78c2-20 14-27 28-27s26 7 28 27z" fill="#fff" stroke="#222" stroke-width="3"/></svg>');

  // ---------- token ----------
  function getToken() { try { return localStorage.getItem(TOKEN_KEY); } catch (e) { return null; } }
  function setToken(t) { try { localStorage.setItem(TOKEN_KEY, t); } catch (e) { /* ignore */ } }
  function clearToken() { try { localStorage.removeItem(TOKEN_KEY); } catch (e) { /* ignore */ } }

  function logout() {
    clearToken();
    window.location.replace('/login');
  }

  function requireAuth() {
    if (!getToken()) { window.location.replace('/login'); return false; }
    return true;
  }

  // ---------- API ----------
  // opts: { method, body (JSON), form (FormData) }
  async function api(path, opts) {
    opts = opts || {};
    var headers = {};
    var token = getToken();
    if (token) headers['Authorization'] = 'Bearer ' + token;
    var body;
    if (opts.form) {
      body = opts.form;
    } else if (opts.body !== undefined) {
      headers['Content-Type'] = 'application/json';
      body = JSON.stringify(opts.body);
    }
    var res;
    try {
      res = await fetch(cfg.apiBase + path, { method: opts.method || 'GET', headers: headers, body: body });
    } catch (e) {
      return { ok: false, status: 0, data: { message: 'Tidak dapat terhubung ke server.' } };
    }
    var data = null;
    try { data = await res.json(); } catch (e) { /* body kosong (204) */ }
    if (res.status === 401 && token) { logout(); }
    return { ok: res.ok, status: res.status, data: data };
  }

  // ---------- format ----------
  function formatIdr(n) {
    return 'IDR ' + new Intl.NumberFormat('id-ID', { maximumFractionDigits: 0 }).format(Number(n) || 0);
  }

  function timeAgo(iso) {
    if (!iso) return '';
    var diff = Math.max(0, Math.floor((Date.now() - new Date(iso).getTime()) / 1000));
    if (diff < 60) return 'Just now';
    var m = Math.floor(diff / 60);
    if (m < 60) return m + (m === 1 ? ' min ago' : ' mins ago');
    var h = Math.floor(m / 60);
    if (h < 24) return h + ' hour ago';
    var d = Math.floor(h / 24);
    return d + ' day ago';
  }

  function escapeHtml(s) {
    return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) {
      return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
    });
  }

  // ---------- inline errors ----------
  // Markup: <div class="field"><input name="x"><div class="field-error" data-error-for="x"></div></div>
  function setError(form, name, msg) {
    var el = form.querySelector('[data-error-for="' + name + '"]');
    if (el) el.textContent = msg || '';
    var input = form.querySelector('[name="' + name + '"]');
    if (input) input.classList.toggle('invalid', !!msg);
  }
  function clearErrors(form, names) {
    var list = names || Array.prototype.map.call(form.querySelectorAll('[data-error-for]'), function (e) { return e.getAttribute('data-error-for'); });
    list.forEach(function (n) { setError(form, n, ''); });
  }
  // errors: { fieldName: message }  -> true jika tidak ada error
  function applyErrors(form, errors, names) {
    clearErrors(form, names);
    var keys = Object.keys(errors || {});
    keys.forEach(function (k) { setError(form, k, errors[k]); });
    if (keys.length) {
      var first = form.querySelector('[name="' + keys[0] + '"]');
      if (first && first.focus) first.focus();
    }
    return keys.length === 0;
  }

  // ---------- toast & modal (tanpa window.alert) ----------
  function toast(message, type) {
    var host = document.getElementById('toastHost');
    if (!host) return;
    var t = document.createElement('div');
    t.className = 'toast ' + (type || 'info');
    t.setAttribute('role', type === 'error' ? 'alert' : 'status');
    t.textContent = message;
    host.appendChild(t);
    setTimeout(function () { t.remove(); }, 4200);
  }

  function openModal(title, message, buttons) {
    return new Promise(function (resolve) {
      var overlay = document.createElement('div');
      overlay.className = 'modal-overlay';
      var box = document.createElement('div');
      box.className = 'modal';
      box.setAttribute('role', 'dialog');
      box.setAttribute('aria-modal', 'true');
      box.innerHTML = '<h3>' + escapeHtml(title) + '</h3><p>' + escapeHtml(message) + '</p><div class="modal-actions"></div>';
      var actions = box.querySelector('.modal-actions');
      buttons.forEach(function (b) {
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'btn ' + b.cls;
        btn.textContent = b.label;
        btn.addEventListener('click', function () { overlay.remove(); resolve(b.value); });
        actions.appendChild(btn);
      });
      overlay.appendChild(box);
      document.body.appendChild(overlay);
      var last = actions.lastChild;
      if (last) last.focus();
    });
  }
  function modal(title, message) {
    return openModal(title, message, [{ label: 'OK', cls: 'btn-primary', value: true }]);
  }
  function confirmDialog(title, message, okLabel, danger) {
    return openModal(title, message, [
      { label: 'Batal', cls: 'btn-outline', value: false },
      { label: okLabel || 'Ya', cls: danger ? 'btn-danger' : 'btn-primary', value: true }
    ]);
  }

  // ---------- gambar ----------
  // Fallback untuk semua <img> yang gagal dimuat (error tidak bubble, jadi pakai capture).
  document.addEventListener('error', function (e) {
    var t = e.target;
    if (t && t.tagName === 'IMG' && !t.dataset.fallback) {
      t.dataset.fallback = '1';
      t.src = t.classList.contains('is-avatar') || t.id === 'avatarImg' ? DEFAULT_AVATAR : PLACEHOLDER_IMG;
    }
  }, true);

  // ---------- header: avatar, lonceng, menu ----------
  var headerLoaded = false;

  function setAvatar(url) {
    var img = document.getElementById('avatarImg');
    if (img) { img.dataset.fallback = ''; img.src = url || DEFAULT_AVATAR; }
  }

  function closeDropdowns(except) {
    ['notifPanel', 'profileMenu'].forEach(function (id) {
      var el = document.getElementById(id);
      if (el && el !== except) el.hidden = true;
    });
  }

  function setBadge(count) {
    var b = document.getElementById('bellBadge');
    if (!b) return;
    b.textContent = count > 99 ? '99+' : String(count);
    b.hidden = !(count > 0);
  }

  function renderNotifications(list) {
    var panel = document.getElementById('notifPanel');
    var html = '<div class="notif-title">Notifications</div>';
    if (!list.items.length) {
      html += '<div class="notif-empty">Belum ada notifikasi.</div>';
    } else {
      list.items.forEach(function (n) {
        html += '<a class="notif-item' + (n.isRead ? '' : ' unread') + '" href="/product/' + n.productId + '">' +
          '<img class="is-avatar" alt="" src="' + escapeHtml(n.senderAvatarUrl || DEFAULT_AVATAR) + '">' +
          '<div class="notif-body"><div class="notif-row"><span class="notif-name">' + escapeHtml(n.senderName) +
          '</span><span class="notif-time">' + escapeHtml(timeAgo(n.createdAt)) + '</span></div>' +
          '<div class="notif-msg" title="' + escapeHtml(n.productName) + '">' + escapeHtml(n.message) + '</div></div></a>';
      });
    }
    panel.innerHTML = html;
  }

  async function loadNotifications(markRead) {
    var res = await api('/api/v1/notifications');
    if (!res.ok) return null;
    setBadge(res.data.unreadCount);
    if (markRead) {
      renderNotifications(res.data);
      if (res.data.unreadCount > 0) {
        api('/api/v1/notifications/read', { method: 'POST' }).then(function () { setBadge(0); });
      }
    }
    return res.data;
  }

  async function initHeader() {
    if (headerLoaded || cfg.isPublic || !getToken()) return;
    headerLoaded = true;

    var bell = document.getElementById('bellBtn');
    var avatarBtn = document.getElementById('avatarBtn');
    if (!bell || !avatarBtn) return;
    setAvatar(null);

    bell.addEventListener('click', function (e) {
      e.stopPropagation();
      var panel = document.getElementById('notifPanel');
      var willOpen = panel.hidden;
      closeDropdowns(panel);
      panel.hidden = !willOpen;
      if (willOpen) loadNotifications(true);
    });
    avatarBtn.addEventListener('click', function (e) {
      e.stopPropagation();
      var menu = document.getElementById('profileMenu');
      var willOpen = menu.hidden;
      closeDropdowns(menu);
      menu.hidden = !willOpen;
    });
    document.getElementById('logoutBtn').addEventListener('click', logout);
    document.addEventListener('click', function (e) {
      if (!e.target.closest('.dropdown-wrap')) closeDropdowns(null);
    });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') closeDropdowns(null); });

    var prof = await api('/api/v1/profile');
    if (prof.ok) setAvatar(prof.data.avatarUrl);
    loadNotifications(false);
  }

  // ---------- util ----------
  function isDigits(s) { return /^\d+$/.test(s); }
  function hasAllowedImageExt(name) { return /\.(jpe?g|png)$/i.test(name); }

  window.App = {
    api: api, getToken: getToken, setToken: setToken, logout: logout, requireAuth: requireAuth,
    formatIdr: formatIdr, timeAgo: timeAgo, escapeHtml: escapeHtml,
    setError: setError, clearErrors: clearErrors, applyErrors: applyErrors,
    toast: toast, modal: modal, confirm: confirmDialog,
    setAvatar: setAvatar, isDigits: isDigits, hasAllowedImageExt: hasAllowedImageExt,
    PLACEHOLDER_IMG: PLACEHOLDER_IMG, DEFAULT_AVATAR: DEFAULT_AVATAR
  };

  document.addEventListener('DOMContentLoaded', function () {
    if (!cfg.isPublic) {
      if (!requireAuth()) return;
      initHeader();
    }
  });
})();
