// The Town: a small top-down game. Each house is a course; the Town Hall is "About me".
// The data (window.TOWN_DATA) comes from the database through TownController.
(function () {
    var D = window.TOWN_DATA;
    var cv = document.getElementById('town'), ctx = cv.getContext('2d');
    var panel = document.getElementById('panel'), hint = document.getElementById('hint');
    var VW = 960, VH = 540, SPEED = 170;      // the visible window, and the walking speed (pixels per second)
    cv.width = VW; cv.height = VH;

    // ---------- 1. Build the world: the Town Hall on top, one house per course below ----------
    var COLS = 4, CW = 240, CH = 250, HW = 130, HH = 110;
    var rows = Math.max(1, Math.ceil(D.courses.length / COLS));
    var WW = COLS * CW + 160, WH = Math.max(VH, 260 + rows * CH + 20);
    var WALLS = ['#f4a6a0', '#f7d08a', '#a8d8b9', '#a9c8f0', '#d4b5e8', '#f5b8d0', '#b8e0e0', '#f2c9a0'];
    var ROOFS = ['#c0524a', '#c9962f', '#4f9a70', '#4a78b8', '#8a5fb0', '#c25a86', '#4f9a9a', '#b97a45'];
    var houses = [{ hall: true, x: WW / 2 - 100, y: 40, w: 200, h: 120, wall: '#d5dcec', roof: '#5b6b94', code: 'ABOUT ME', title: 'Town Hall' }];
    var admin = null;                                   // the Admin house: where the owner types the password
    if (D.admin) {
        admin = { admin: true, x: WW / 2 + 220, y: 50, w: 130, h: 110, wall: '#7d8bab', roof: '#2d3a55', code: 'ADMIN', title: 'Admin House' };
        houses.push(admin);
    }
    D.courses.forEach(function (c, i) {
        var row = Math.floor(i / COLS), inRow = Math.min(COLS, D.courses.length - row * COLS);
        houses.push({
            course: c, x: 80 + (COLS - inRow) * CW / 2 + (i % COLS) * CW + (CW - HW) / 2, y: 260 + row * CH, w: HW, h: HH,
            wall: WALLS[i % WALLS.length], roof: ROOFS[i % ROOFS.length], code: c.code, title: c.title
        });
    });

    // The paths: one under every row of houses, and one down from the Town Hall.
    var paths = [{ x: WW / 2 - 30, y: 160, w: 60, h: 260 + (rows - 1) * CH + HH - 160 + 64 }];
    for (var r = 0; r < rows; r++) paths.push({ x: 50, y: 260 + r * CH + HH + 6, w: WW - 100, h: 58 });
    if (admin) paths.push({ x: admin.x + admin.w / 2 - 30, y: admin.y + admin.h, w: 60, h: 50 });   // a doormat of path
    var pond = { x: 170, y: 120, rx: 95, ry: 52 };      // a little pond, top left
    var T = 0;                                          // the clock of the animation, in seconds

    // Trees and flowers at random (but always the same) places that are not on a house or a path.
    var seed = 7;
    function rnd() { seed = (seed * 16807) % 2147483647; return seed / 2147483647; }
    function clearOf(x, y, m) {
        var i, h, p;
        if (Math.pow((x - pond.x) / (pond.rx + m), 2) + Math.pow((y - pond.y) / (pond.ry + m), 2) < 1) return false;
        for (i = 0; i < houses.length; i++) { h = houses[i]; if (x > h.x - m && x < h.x + h.w + m && y > h.y - m - 40 && y < h.y + h.h + m) return false; }
        for (i = 0; i < paths.length; i++) { p = paths[i]; if (x > p.x - m && x < p.x + p.w + m && y > p.y - m && y < p.y + p.h + m) return false; }
        return true;
    }
    var trees = [], flowers = [], n, fx, fy;
    for (n = 0; n < 80; n++) { fx = 30 + rnd() * (WW - 60); fy = 70 + rnd() * (WH - 100); if (clearOf(fx, fy, 40)) trees.push({ x: fx, y: fy, s: 0.8 + rnd() * 0.5 }); }
    for (n = 0; n < 120; n++) { fx = 20 + rnd() * (WW - 40); fy = 40 + rnd() * (WH - 60); if (clearOf(fx, fy, 6)) flowers.push({ x: fx, y: fy, c: ['#ffffff', '#ffd54f', '#ff8a80', '#ce93d8'][n % 4] }); }

    // ---------- 2. The player, walking and bumping into houses ----------
    var me = { x: WW / 2, y: 215, face: 1, walk: 0 }, moving = false, near = null, open = false, cam = { x: 0, y: 0 };

    // ---------- Villagers: every project is a resident of its course's house ----------
    var SPECIES = ['cat', 'bear', 'bunny', 'dog'], FUR = { cat: '#f2c27b', bear: '#a9795a', bunny: '#f4f0f0', dog: '#e8d5b5' };
    var SHIRTS = ['#e4572e', '#4a78b8', '#8a5fb0', '#2f8f55', '#c9962f', '#c25a86'];
    var villagers = [], nearV = null, talking = null, lines = [], li = 0, shown = 0, actx = null, muted = false;
    houses.forEach(function (h) {
        if (!h.course) return;
        h.course.projects.forEach(function (p, k) {
            var sx = h.x - 20 + ((k + 1) * (h.w + 40)) / (h.course.projects.length + 1), sy = h.y + h.h + 36;
            villagers.push({
                p: p, h: h, x: sx, y: sy, tx: sx, ty: sy, wait: Math.random() * 2, face: 1, walk: 0, moving: false,
                species: SPECIES[p.id % 4], shirt: SHIRTS[p.id % SHIRTS.length]
            });
        });
    });

    function blocked(px, py) {
        if (px < 14 || px > WW - 14 || py < 40 || py > WH - 8) return true;
        if (Math.pow((px - pond.x) / (pond.rx + 6), 2) + Math.pow((py - pond.y) / (pond.ry + 6), 2) < 1) return true;
        for (var i = 0; i < houses.length; i++) {
            var h = houses[i];
            if (px + 9 > h.x && px - 9 < h.x + h.w && py > h.y + 30 && py - 8 < h.y + h.h) return true;
        }
        return false;
    }
    function step(dx, dy) { if (!blocked(me.x + dx, me.y + dy)) { me.x += dx; me.y += dy; } }

    var keys = {}, ptr = null;
    addEventListener('keydown', function (e) {
        var k = e.key.toLowerCase();
        if (e.target && /^(INPUT|TEXTAREA)$/.test(e.target.tagName)) { if (k === 'escape') closePanel(); return; }   // typing in a box
        if (k.indexOf('arrow') === 0 || k === ' ') e.preventDefault();
        keys[k] = true;
        if (k === 'm') muted = !muted;
        if (k === 'escape') closePanel();
        else if (k === 'e' || k === 'enter' || k === ' ') { if (talking) advance(); else if (!open) interact(); }
    });
    addEventListener('keyup', function (e) { keys[e.key.toLowerCase()] = false; });
    addEventListener('blur', function () { keys = {}; ptr = null; });
    function pt(e) { var b = cv.getBoundingClientRect(); return { x: (e.clientX - b.left) * VW / b.width + cam.x, y: (e.clientY - b.top) * VH / b.height + cam.y }; }
    cv.addEventListener('pointerdown', function (e) { ptr = pt(e); cv.setPointerCapture(e.pointerId); });
    cv.addEventListener('pointermove', function (e) { if (ptr) ptr = pt(e); });
    cv.addEventListener('pointerup', function () { ptr = null; });
    cv.addEventListener('pointercancel', function () { ptr = null; });
    hint.addEventListener('click', interact);

    function update(dt) {
        var dx = 0, dy = 0;
        if (!open) {
            if (keys.arrowleft || keys.a) dx -= 1;
            if (keys.arrowright || keys.d) dx += 1;
            if (keys.arrowup || keys.w) dy -= 1;
            if (keys.arrowdown || keys.s) dy += 1;
            if (ptr && !dx && !dy) {                       // walk toward where the mouse or finger is
                var ax = ptr.x - me.x, ay = ptr.y - me.y, d = Math.hypot(ax, ay);
                if (d > 8) { dx = ax / d; dy = ay / d; }
            }
        }
        var len = Math.hypot(dx, dy);
        moving = len > 0;
        if (moving) {
            dx /= len; dy /= len;
            if (dx !== 0) me.face = dx < 0 ? -1 : 1;
            step(dx * SPEED * dt, 0); step(0, dy * SPEED * dt);   // one axis at a time, so we slide along walls
            me.walk += dt * 11;
        }
        // Standing in front of a door?
        near = null;
        houses.forEach(function (h) {
            if (me.x > h.x + h.w / 2 - 38 && me.x < h.x + h.w / 2 + 38 && me.y >= h.y + h.h && me.y < h.y + h.h + 48) near = h;
        });
        nearV = null;
        var best = 46;
        villagers.forEach(function (v) {
            var d = Math.hypot(v.x - me.x, v.y - me.y);
            if (d < best) { best = d; nearV = v; }
            if (v === talking) { v.moving = false; v.face = me.x < v.x ? -1 : 1; return; }
            if (v.wait > 0) { v.wait -= dt; v.moving = false; return; }
            var vx = v.tx - v.x, vy = v.ty - v.y, vd = Math.hypot(vx, vy);
            if (vd < 3) { v.wait = 1.5 + Math.random() * 3; v.tx = v.h.x - 30 + Math.random() * (v.h.w + 60); v.ty = v.h.y + v.h.h + 24 + Math.random() * 30; v.moving = false; return; }
            v.moving = true; v.x += vx / vd * 38 * dt; v.y += vy / vd * 38 * dt; v.face = vx < 0 ? -1 : 1; v.walk += dt * 9;
        });
        hint.hidden = open || !(nearV || near);
        if (nearV) hint.textContent = 'Press E to talk to ' + nearV.p.title;
        else if (near) hint.textContent = near.admin ? 'Press E to knock on the Admin house' : 'Press E (or tap here) to visit ' + near.code;
        if (talking && shown < lines[li].length) {                   // the typewriter
            var before = Math.floor(shown);
            shown = Math.min(lines[li].length, shown + dt * 34);
            if (Math.floor(shown) !== before) {
                txt.textContent = lines[li].slice(0, Math.floor(shown));
                blip(talking, lines[li].charAt(Math.floor(shown) - 1));
                if (shown >= lines[li].length) showMore();
            }
        }
        cam.x = Math.max(0, Math.min(WW - VW, me.x - VW / 2));
        cam.y = Math.max(0, Math.min(WH - VH, me.y - VH / 2));
    }

    // ---------- 3. The panel that opens at a door ----------
    function el(tag, cls, text) { var e = document.createElement(tag); if (cls) e.className = cls; if (text !== undefined) e.textContent = text; return e; }
    function link(text, href, cls) { var a = el('a', cls, text); a.href = href; return a; }
    function interact() { if (open) return; if (nearV) talkTo(nearV); else if (near) openPanel(near); }
    // The Admin house: the password is checked by the server (AccountController), never in JavaScript.
    function adminPanel(card, msg) {
        var tok = document.querySelector('input[name="__RequestVerificationToken"]');
        function hidden(form, name, value) { var i = el('input'); i.type = 'hidden'; i.name = name; i.value = value; form.appendChild(i); }
        card.appendChild(el('h3', '', 'Admin house'));
        if (D.admin.signedIn) {
            card.appendChild(el('p', '', 'Welcome back! You are signed in.'));
            card.appendChild(link('Open the editor', D.admin.editor, 'btn btn-primary'));
            var out = el('form'); out.method = 'post'; out.action = D.admin.logout; out.style.display = 'inline';
            if (tok) hidden(out, '__RequestVerificationToken', tok.value);
            var ob = el('button', 'btn btn-outline-secondary ms-2', 'Sign out'); ob.type = 'submit'; out.appendChild(ob); card.appendChild(out);
            return;
        }
        card.appendChild(el('p', '', 'Only the owner has the key. Enter the password to add, edit or delete courses, projects and images.'));
        var f = el('form'); f.method = 'post'; f.action = D.admin.login;
        if (tok) hidden(f, '__RequestVerificationToken', tok.value);
        hidden(f, 'returnUrl', D.admin.editor); hidden(f, 'failUrl', D.urls.town + '?wrong=1');
        var pw = el('input', 'form-control mb-2'); pw.type = 'password'; pw.name = 'password'; pw.placeholder = 'Password'; pw.autocomplete = 'current-password';
        f.appendChild(pw);
        if (msg) f.appendChild(el('p', 'text-danger', msg));
        var go = el('button', 'btn btn-primary', 'Unlock'); go.type = 'submit'; f.appendChild(go); card.appendChild(f);
        setTimeout(function () { pw.focus(); }, 50);
    }
    function openPanel(h, msg) {
        var card = el('div', 'town-card');
        if (h.admin) { adminPanel(card, msg); }
        else if (h.hall) {
            card.appendChild(el('h3', '', 'About me'));
            card.appendChild(el('p', '', (D.owner || 'Welcome') + '. This is my portfolio: the courses I have taken, and the projects I made in them. Every house in this town is one of my courses. Walk up to a door and press E to see what I built there.'));
            card.appendChild(link('Go to the home page', D.urls.home, 'btn btn-primary'));
        } else {
            var c = h.course;
            card.appendChild(el('span', 'badge text-bg-primary', c.code));
            card.appendChild(el('h3', 'mt-2', c.title));
            if (c.description) card.appendChild(el('p', 'text-muted', c.description));
            card.appendChild(el('p', 'small text-muted', c.units + ' unit(s) · ' + c.projects.length + ' project(s)'));
            if (c.projects.length === 0) card.appendChild(el('p', '', 'Nobody has moved in yet: no projects in this course.'));
            var ul = el('ul', 'list-unstyled');
            c.projects.forEach(function (p) { var li = el('li', 'mb-1'); li.appendChild(link('▸ ' + p.title, D.urls.project + p.id)); ul.appendChild(li); });
            card.appendChild(ul);
            card.appendChild(link('Open the course page', D.urls.course + c.id, 'btn btn-primary'));
        }
        var close = el('button', 'btn btn-link', 'Close'); close.type = 'button'; close.addEventListener('click', closePanel);
        card.appendChild(close);
        panel.innerHTML = ''; panel.appendChild(card); panel.hidden = false; open = true;
    }
    function closePanel() { panel.hidden = true; open = false; endTalk(); }
    panel.addEventListener('click', function (e) { if (e.target === panel) closePanel(); });

    // ---------- Speech box (like Animal Crossing): a name tag, typewriter text, a little voice blip ----------
    var talk = el('div'), tag = el('div'), txt = el('div'), more = el('div');
    talk.style.cssText = 'position:absolute;left:4%;right:4%;bottom:14px;background:#fffdf3;border:4px solid #8a5a33;border-radius:22px;padding:22px 20px 10px;box-shadow:0 6px 0 rgba(107,66,38,.4);font:600 17px/1.4 Fredoka,system-ui,sans-serif;color:#6b4226;cursor:pointer;min-height:96px';
    tag.style.cssText = 'position:absolute;left:18px;top:-18px;padding:2px 16px;border:4px solid #8a5a33;border-radius:999px;color:#fff;font-weight:700';
    more.style.cssText = 'text-align:right;min-height:30px';
    talk.hidden = true; talk.appendChild(tag); talk.appendChild(txt); talk.appendChild(more); cv.parentNode.appendChild(talk);
    talk.addEventListener('click', advance);
    function talkTo(v) {
        var p = v.p, c = v.h.course;
        talking = v; open = true; li = 0; shown = 0; hint.hidden = true;
        lines = ["Hi, hi! I'm " + p.title + "!", 'I live in ' + c.code + ', ' + c.title + '.',
        p.summary ? p.summary.slice(0, 150) : "I'm still working on my summary, y'know?",
        "I'm a " + p.difficulty + ' out of 5 kind of project. Come visit my page!'];
        tag.textContent = p.title.length > 22 ? p.title.slice(0, 21) + '…' : p.title; tag.style.background = v.shirt;
        txt.textContent = ''; more.innerHTML = '';
        var low = me.y - cam.y > 270;                                // keep the box off the characters
        talk.style.top = low ? '34px' : 'auto'; talk.style.bottom = low ? 'auto' : '14px';
        talk.hidden = false;
    }
    function showMore() {
        more.innerHTML = '';
        if (li < lines.length - 1) { more.textContent = '▼'; return; }
        more.appendChild(link('See my page', D.urls.project + talking.p.id, 'btn btn-primary btn-sm'));
        var b = el('button', 'btn btn-link btn-sm', 'Bye!'); b.type = 'button';
        b.addEventListener('click', function (e) { e.stopPropagation(); endTalk(); });
        more.appendChild(b);
    }
    function advance() {
        if (!talking) return;
        if (shown < lines[li].length) { shown = lines[li].length; txt.textContent = lines[li]; showMore(); }
        else if (li < lines.length - 1) { li++; shown = 0; txt.textContent = ''; more.innerHTML = ''; }
        else endTalk();
    }
    function endTalk() { talking = null; talk.hidden = true; if (panel.hidden) open = false; }
    function blip(v, ch) {                                          // a tiny "animalese" blip for each letter
        if (muted || !/[a-z]/i.test(ch)) return;
        try {
            actx = actx || new (window.AudioContext || window.webkitAudioContext)();
            var o = actx.createOscillator(), g = actx.createGain(), n = ch.toLowerCase().charCodeAt(0) - 97;
            o.type = 'triangle'; o.frequency.value = (220 + (v.p.id % 5) * 55) * (1 + (n % 8) / 10);
            g.gain.setValueAtTime(0.06, actx.currentTime); g.gain.exponentialRampToValueAtTime(0.001, actx.currentTime + 0.07);
            o.connect(g); g.connect(actx.destination); o.start(); o.stop(actx.currentTime + 0.08);
        } catch (e) { }
    }

    // ---------- 4. Drawing ----------
    function rr(x, y, w, h, r) { ctx.beginPath(); ctx.moveTo(x + r, y); ctx.arcTo(x + w, y, x + w, y + h, r); ctx.arcTo(x + w, y + h, x, y + h, r); ctx.arcTo(x, y + h, x, y, r); ctx.arcTo(x, y, x + w, y, r); ctx.closePath(); }
    function ell(x, y, rx, ry, color) { ctx.fillStyle = color; ctx.beginPath(); ctx.ellipse(x, y, rx, ry, 0, 0, 6.2832); ctx.fill(); }
    function circ(x, y, r, color) { ctx.fillStyle = color; ctx.beginPath(); ctx.arc(x, y, r, 0, 6.2832); ctx.fill(); }

    function drawHouse(h) {
        var x = h.x, y = h.y, w = h.w, ht = h.h;
        ell(x + w / 2, y + ht + 3, w / 2 + 10, 8, 'rgba(0,0,0,.15)');
        ctx.fillStyle = h.wall; rr(x, y + 34, w, ht - 34, 6); ctx.fill(); ctx.strokeStyle = 'rgba(0,0,0,.25)'; ctx.lineWidth = 2; ctx.stroke();
        ctx.fillStyle = '#8a6f5a'; ctx.fillRect(x + w * 0.72, y + 2, 16, 34);                                  // chimney
        ctx.fillStyle = h.roof; ctx.beginPath(); ctx.moveTo(x - 12, y + 42); ctx.lineTo(x + w / 2, y - 14); ctx.lineTo(x + w + 12, y + 42); ctx.closePath(); ctx.fill();
        for (var k = 0; k < 3; k++) {                                                                               // chimney smoke
            var ph = (T * 0.45 + k / 3) % 1;
            ctx.fillStyle = 'rgba(255,255,255,' + (0.55 * (1 - ph)) + ')'; ctx.beginPath();
            ctx.arc(x + w * 0.72 + 8 + Math.sin(ph * 7 + k) * 4, y - 2 - ph * 36, 4 + ph * 7, 0, 6.2832); ctx.fill();
        }
        ctx.fillStyle = '#7a4b2a'; rr(x + w / 2 - 15, y + ht - 44, 30, 44, 4); ctx.fill(); circ(x + w / 2 + 8, y + ht - 22, 2.5, '#f5d76e');   // door
        [x + 14, x + w - 40].forEach(function (wx) {                                                                // windows
            ctx.fillStyle = '#dff3ff'; ctx.fillRect(wx, y + ht - 52, 26, 26); ctx.strokeStyle = 'rgba(0,0,0,.35)'; ctx.lineWidth = 2; ctx.strokeRect(wx, y + ht - 52, 26, 26);
            ctx.beginPath(); ctx.moveTo(wx + 13, y + ht - 52); ctx.lineTo(wx + 13, y + ht - 26); ctx.moveTo(wx, y + ht - 39); ctx.lineTo(wx + 26, y + ht - 39); ctx.stroke();
        });
        ctx.fillStyle = '#fffaf0'; rr(x + w / 2 - 42, y + 44, 84, 18, 5); ctx.fill(); ctx.strokeStyle = 'rgba(0,0,0,.3)'; ctx.lineWidth = 1.5; ctx.stroke();   // the code plate
        ctx.fillStyle = '#333'; ctx.font = 'bold 11px system-ui, sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(h.code, x + w / 2, y + 54);
        if (h.admin) circ(x + w / 2 + 30, y + 53, 4, D.admin.signedIn ? '#4fae6a' : '#f5d76e');
        if (h.hall) { ctx.strokeStyle = '#555'; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(x + w / 2, y - 14); ctx.lineTo(x + w / 2, y - 46); ctx.stroke(); ctx.fillStyle = '#e4572e'; ctx.fillRect(x + w / 2, y - 46, 22, 13); }
        var t = h.title.length > 24 ? h.title.slice(0, 23) + '…' : h.title;                                       // the name above the roof
        ctx.font = 'bold 13px system-ui, sans-serif'; ctx.lineJoin = 'round'; ctx.lineWidth = 4; ctx.strokeStyle = 'rgba(0,0,0,.55)'; ctx.strokeText(t, x + w / 2, y - (h.hall ? 56 : 24)); ctx.fillStyle = '#fff'; ctx.fillText(t, x + w / 2, y - (h.hall ? 56 : 24));
    }
    function drawTree(t) {
        ell(t.x, t.y + 2, 16 * t.s, 6 * t.s, 'rgba(0,0,0,.15)');
        ctx.fillStyle = '#8a5a33'; ctx.fillRect(t.x - 4 * t.s, t.y - 16 * t.s, 8 * t.s, 16 * t.s);
        var sw = Math.sin(T * 1.4 + t.x) * 1.6;
        circ(t.x + sw, t.y - 28 * t.s, 19 * t.s, '#4fae6a'); circ(t.x - 10 * t.s + sw, t.y - 19 * t.s, 12 * t.s, '#4fae6a'); circ(t.x + 10 * t.s + sw, t.y - 19 * t.s, 12 * t.s, '#5cbf78'); circ(t.x - 4 * t.s + sw * 1.3, t.y - 33 * t.s, 8 * t.s, '#6fcf88');
    }
    function drawPerson(o, fur, shirt, sp) {
        var bob = o.moving ? Math.abs(Math.sin(o.walk)) * 3 : 0, sw = o.moving ? Math.sin(o.walk) : 0, x = o.x, y = o.y, hy = y - 33 - bob;
        ell(x, y + 1, 10, 4, 'rgba(0,0,0,.2)');
        ctx.fillStyle = '#3b3b5c'; ctx.fillRect(x - 6, y - 10 - (sw > 0 ? 2 : 0), 5, 10); ctx.fillRect(x + 1, y - 10 - (sw < 0 ? 2 : 0), 5, 10);
        ctx.fillStyle = shirt; rr(x - 8, y - 26 - bob, 16, 17, 5); ctx.fill();
        if (sp === 'bunny') { ell(x - 5, hy - 15, 3.5, 10, fur); ell(x + 5, hy - 15, 3.5, 10, fur); }
        if (sp === 'cat') [-1, 1].forEach(function (d) { ctx.fillStyle = fur; ctx.beginPath(); ctx.moveTo(x + d * 3, hy - 7); ctx.lineTo(x + d * 9, hy - 16); ctx.lineTo(x + d * 9.5, hy - 3); ctx.fill(); });
        if (sp === 'bear') { circ(x - 8, hy - 6, 4, fur); circ(x + 8, hy - 6, 4, fur); }
        if (sp === 'dog') { ell(x - 10, hy, 3.5, 7, '#7a5a3a'); ell(x + 10, hy, 3.5, 7, '#7a5a3a'); }
        circ(x, hy, 9, fur);
        if (!sp) { ctx.fillStyle = '#3a2a22'; ctx.beginPath(); ctx.arc(x, hy - 2, 9.5, Math.PI, 0); ctx.fill(); }
        circ(x + o.face * 2 - 3, hy + 1, 1.3, '#222'); circ(x + o.face * 2 + 3, hy + 1, 1.3, '#222');
        if (sp) circ(x + o.face * 2, hy + 4, 1.8, '#c0524a');
    }
    function drawMe() { drawPerson(me, '#f6d3b3', '#e4572e', null); }

    function draw(time) {
        T = time;
        ctx.save();
        ctx.translate(-Math.round(cam.x), -Math.round(cam.y));
        ctx.fillStyle = '#8fd694'; ctx.fillRect(cam.x - 2, cam.y - 2, VW + 4, VH + 4);
        var gx, gy;
        for (gx = Math.floor(cam.x / 48) * 48; gx < cam.x + VW; gx += 48) for (gy = Math.floor(cam.y / 48) * 48; gy < cam.y + VH; gy += 48)
            if ((Math.round(gx / 48) + Math.round(gy / 48)) % 2 === 0) { ctx.fillStyle = '#97dc9c'; ctx.fillRect(gx, gy, 48, 48); }
        ctx.fillStyle = '#ecd9a8'; paths.forEach(function (p) { rr(p.x, p.y, p.w, p.h, 20); ctx.fill(); });
        ell(pond.x, pond.y, pond.rx + 8, pond.ry + 8, '#e3d3a8'); ell(pond.x, pond.y, pond.rx, pond.ry, '#7ec8e3'); ell(pond.x, pond.y + 4, pond.rx - 14, pond.ry - 13, '#92d6ee');
        for (var q = 0; q < 3; q++) {                                                                                 // ripples
            var rp = (T * 0.35 + q / 3) % 1;
            ctx.strokeStyle = 'rgba(255,255,255,' + (0.7 * (1 - rp)) + ')'; ctx.lineWidth = 2; ctx.beginPath();
            ctx.ellipse(pond.x + 25 - q * 24, pond.y - 4 + q * 8, 8 + rp * 30, 4 + rp * 14, 0, 0, 6.2832); ctx.stroke();
        }
        ell(pond.x - 45, pond.y + 12, 13, 6, '#4fae6a'); circ(pond.x - 45, pond.y + 10, 3, '#f5b8d0');              // a lily pad
        for (var cl = 0; cl < 4; cl++) ell(((T * 14 + cl * 420) % (WW + 500)) - 250, 140 + cl * 260, 130, 48, 'rgba(0,0,0,.07)');   // drifting cloud shadows
        flowers.forEach(function (f) { circ(f.x, f.y, 2.5, f.c); });
        if (near) { ctx.fillStyle = 'rgba(255,255,255,.45)'; rr(near.x + near.w / 2 - 38, near.y + near.h + 2, 76, 46, 14); ctx.fill(); }

        var things = [{ y: me.y, f: drawMe }];                       // draw back-to-front, so things lower on the screen cover those behind
        houses.forEach(function (h) { things.push({ y: h.y + h.h, f: function () { drawHouse(h); } }); });
        villagers.forEach(function (v) { things.push({ y: v.y, f: function () { drawPerson(v, FUR[v.species], v.shirt, v.species); } }); });
        trees.forEach(function (t) { things.push({ y: t.y, f: function () { drawTree(t); } }); });
        things.sort(function (a, b) { return a.y - b.y; });
        things.forEach(function (o) { o.f(); });

        if (nearV && !open) {                                         // the name tag of the villager you are next to
            var tt = nearV.p.title, tw;
            ctx.font = 'bold 12px system-ui, sans-serif'; tw = ctx.measureText(tt).width + 18;
            ctx.fillStyle = nearV.shirt; rr(nearV.x - tw / 2, nearV.y - 68, tw, 20, 10); ctx.fill();
            ctx.fillStyle = '#fff'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(tt, nearV.x, nearV.y - 58);
        }
        if ((near || nearV) && !open) {                               // a bouncing "E" above the player
            var by = me.y - 62 - Math.abs(Math.sin(time * 4)) * 4;
            ctx.fillStyle = '#fff'; rr(me.x - 13, by - 13, 26, 26, 8); ctx.fill(); ctx.strokeStyle = 'rgba(0,0,0,.3)'; ctx.lineWidth = 2; ctx.stroke();
            ctx.fillStyle = '#333'; ctx.font = 'bold 15px system-ui, sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('E', me.x, by + 1);
        }
        ctx.restore();

        // ----- day and night, from the real clock (or window.TOWN_HOUR) -----
        var hr = typeof window.TOWN_HOUR === 'number' ? window.TOWN_HOUR : new Date().getHours() + new Date().getMinutes() / 60;
        var night = (hr >= 7 && hr < 18) ? 0 : (hr >= 20 || hr < 5) ? 1 : hr >= 18 ? (hr - 18) / 2 : (7 - hr) / 2;
        ctx.fillStyle = 'rgba(15,25,70,' + (night * 0.5) + ')'; ctx.fillRect(0, 0, VW, VH);
        ctx.fillStyle = 'rgba(255,150,70,' + (0.16 * Math.sin(Math.PI * night)) + ')'; ctx.fillRect(0, 0, VW, VH);   // the orange of dusk and dawn
        if (night > 0.15) {                                                                                          // lit windows and door lamps
            ctx.save(); ctx.translate(-Math.round(cam.x), -Math.round(cam.y));
            houses.forEach(function (h) {
                var gx = h.x + h.w / 2, gy = h.y + h.h - 8, g = ctx.createRadialGradient(gx, gy, 4, gx, gy, 85);
                g.addColorStop(0, 'rgba(255,224,140,' + (0.55 * night) + ')'); g.addColorStop(1, 'rgba(255,224,140,0)');
                ctx.fillStyle = g; ctx.fillRect(gx - 90, gy - 90, 180, 180);
                ctx.fillStyle = 'rgba(255,230,150,' + (0.95 * night) + ')';
                [h.x + 14, h.x + h.w - 40].forEach(function (wx) { ctx.fillRect(wx, h.y + h.h - 52, 26, 26); });
            });
            ctx.restore();
        }
        var hh = Math.floor(hr), mm = Math.floor((hr - hh) * 60), clock = (night > 0.5 ? '🌙 ' : '☀️ ') + (hh % 12 || 12) + ':' + (mm < 10 ? '0' : '') + mm + (hh >= 12 ? ' PM' : ' AM');
        ctx.font = 'bold 15px Fredoka, system-ui, sans-serif'; ctx.textAlign = 'left'; ctx.textBaseline = 'middle';
        [[12, 150, clock], [170, 232, '🐾 ' + villagers.length + ' residents · M: sound']].forEach(function (b) {      // the little HUD
            ctx.fillStyle = 'rgba(255,248,231,.93)'; rr(b[0], 12, b[1], 32, 16); ctx.fill(); ctx.strokeStyle = '#8a5a33'; ctx.lineWidth = 3; ctx.stroke();
            ctx.fillStyle = '#6b4226'; ctx.fillText(b[2], b[0] + 14, 29);
        });
    }

    if (admin && /[?&]wrong=1/.test(location.search)) {              // came back from a wrong password
        me.x = admin.x + admin.w / 2; me.y = admin.y + admin.h + 24; near = admin;
        openPanel(admin, 'That password is not correct. Try again.');
    }

    var last = performance.now();
    function frame(now) {
        var dt = Math.min(0.05, (now - last) / 1000); last = now;
        update(dt); draw(now / 1000);
        requestAnimationFrame(frame);
    }
    requestAnimationFrame(frame);
})();