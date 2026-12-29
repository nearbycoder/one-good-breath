/* One Good Breath: the page. The glass itself is in glass.js. MIT. */
(function () {
  "use strict";
  var $ = function (s, e) { return (e || document).querySelector(s); }, $$ = function (s, e) { return [].slice.call((e || document).querySelectorAll(s)); };
  var M = window.OGB_MEDIA || {}, root = document.documentElement, still = matchMedia("(prefers-reduced-motion: reduce)"), G = window.OGBGlass;
  function clamp(x, a, b) { return x < a ? a : x > b ? b : x; } function ease(x) { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); } function mix(a, b, t) { return a + (b - a) * t; }
  root.classList.add("js");

  // ------------------------------------------------------------ pictures and films that exist (media.js says which)
  $$("[data-media]").forEach(function (e) {
    var f = e.dataset.media; if (!M[f]) { var o = e.closest("[data-need]"), l = o && o.id && $('nav a[href="#' + o.id + '"]'); if (l) l.hidden = true; if (o) o.hidden = true; else e.classList.add("missing"); return; }
    if (e.tagName === "IMG") { e.width = M[f][0]; e.height = M[f][1]; e.src = f; e.hidden = false; }
  });
  $$("[data-hide-if]").forEach(function (e) { if (M[e.dataset.hideIf]) e.hidden = true; });

  // ------------------------------------------------------------ colours of the game, as light coming through
  var TINT = { clear: [.90, .95, .93], amber: [1, .60, .15], sea: [.30, .86, .70], cobalt: [.16, .34, 1], ruby: [1, .10, .17], vaseline: [.74, 1, .22], moon: [.78, .84, 1] };
  function hex(t) { return "rgb(" + t.map(function (v) { return Math.round(255 * Math.pow(v, .6)); }).join(",") + ")"; }

  // ------------------------------------------------------------ one spare renderer for everything that is not the hero
  var spare = null; function Spare() { if (spare === null) try { spare = new G.Glass(document.createElement("canvas")); } catch (e) { spare = false; } return spare; }
  /** Draws a piece, hanging by its neck or lying on the pipe, into a 2D canvas. */
  function print(cv, s, unit, x, y, pipe) { var g = Spare(); if (!g || g.gl.isContextLost()) return false; if (g.canvas.width !== cv.width || g.canvas.height !== cv.height) { g.canvas.width = cv.width; g.canvas.height = cv.height; } g.draw(s, { unit: unit, x: x, y: y, alone: true, pipe: pipe }); var c = cv.getContext("2d"); c.clearRect(0, 0, cv.width, cv.height); c.drawImage(g.canvas, 0, 0); return true; }

  // ------------------------------------------------------------ sound: only ever while somebody is holding, and there is a switch
  var AC = null, bus, breath, sing, quiet = false; try { quiet = localStorage.getItem("ogb.quiet") === "1"; } catch (e) { }
  function audio() {
    if (quiet) return null; if (AC) { if (AC.state === "suspended") AC.resume(); return AC; } var C = window.AudioContext || window.webkitAudioContext; if (!C) return null; AC = new C(); bus = AC.createGain(); bus.gain.value = .34; bus.connect(AC.destination);
    var n = AC.createBufferSource(), b = AC.createBuffer(1, AC.sampleRate * 2, AC.sampleRate), d = b.getChannelData(0), l = 0; for (var i = 0; i < d.length; i++) { l = l * .86 + (Math.random() * 2 - 1) * .14; d[i] = l * 2.4; } n.buffer = b; n.loop = true;
    var f = AC.createBiquadFilter(); f.type = "bandpass"; f.frequency.value = 520; f.Q.value = .8; breath = AC.createGain(); breath.gain.value = 0; breath.f = f; n.connect(f).connect(breath).connect(bus); n.start();
    sing = AC.createGain(); sing.gain.value = 0; sing.connect(bus); sing.o = [1, 2.003, 3.01].map(function (k, j) { var o = AC.createOscillator(), g = AC.createGain(); o.type = "sine"; g.gain.value = [.5, .22, .08][j]; o.connect(g).connect(sing); o.start(); o.k = k; return o; }); return AC;
  }
  function tone(air, on) { if (!AC) return; var t = AC.currentTime; breath.gain.setTargetAtTime(on ? .5 : 0, t, on ? .12 : .05); breath.f.frequency.setTargetAtTime(420 + air * 700, t, .1); var s = on ? ease((air - .55) / .4) : 0; sing.gain.setTargetAtTime(s * .34, t, .08); sing.o.forEach(function (o) { o.frequency.setTargetAtTime((370 + 180 * clamp(air, .5, 1.35)) * o.k, t, .06); }); }
  function ring(freq, long) { if (!AC) return; var t = AC.currentTime; [1, 2.76, 5.4, 8.9].forEach(function (k, i) { var o = AC.createOscillator(), g = AC.createGain(); o.frequency.value = freq * k; g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime([.4, .2, .1, .05][i], t + .004); g.gain.exponentialRampToValueAtTime(.0001, t + long / (1 + i * .8)); o.connect(g).connect(bus); o.start(t); o.stop(t + long + .1); }); }
  function pop() { if (!AC) return; for (var i = 0; i < 9; i++) setTimeout(ring, i * 34, 900 + Math.random() * 2400, .5); }
  var mute = $("#sound"); function label() { mute.setAttribute("aria-pressed", String(!quiet)); $("span", mute).textContent = quiet ? "Sound off" : "Sound on"; } label();
  mute.addEventListener("click", function () { quiet = !quiet; try { localStorage.setItem("ogb.quiet", quiet ? "1" : "0"); } catch (e) { } label(); if (AC) quiet ? AC.suspend() : AC.resume(); });

  // ------------------------------------------------------------ the hero
  // What is on the pipe next. Shapes, skins and colours are the game's own dials.
  var MENU = [["free", "sea"], ["free", "amber"], ["block", "ruby", { cane: 5 }], ["jacks", "cobalt"], ["free", "moon", { leaf: 1 }], ["block", "vaseline", { rib: 1 }], ["drop", "sea"], ["free", "ruby"], ["jacks", "amber", { cane: 4 }], ["twin", "cobalt"], ["free", "clear", { crackle: 1 }]];
  var LINES = { "Good Round One": "Round, even, let go at the right moment. Start here. End here.", "Honest Wobble": "Nearly round. So is the world.", "Slump": "It got tired. Who has not.", "Gob": "Let go rather early. Heavy for its size, like a biscuit.", "The Near Miss": "One more second and it was confetti. Named after the pub.", "Onion": "A little past the moment. Makes nobody cry.", "Angel Hair": "Burst. Orla used to stuff cushions with it, once.", "Party Weather": "Burst, with trimmings. Swept up and sold by the scoop.", "Red Rain": "Burst ruby. Expensive to walk through.", "Medicine Bottle": "One spoon, twice a day.", "Swan": "The neck went its own way. Better for it.", "Genie": "A long neck and a lot of nerve. Rub it and see.", "Humbug": "Straight stripes. Wick has licked it.", "Barber's Pole": "Stripes, well wound. Short back and sides.", "Pumpkin": "Ribs, hardly twisted. Would make a good coach.", "Barley Sugar": "Ribs with a proper twist in them.", "Icicle": "Long, thin, and sulks in the sun.", "Snowman": "Two breaths, one on the other. No scarf supplied.", "Night Sky": "Leaf torn to stars. Do not count them.", "Pocket Money": "Leaf, still mostly in one piece.", "Frost on the Pond": "Dipped hot, cracked all over, perfectly sound.", "Low Tide": "Sea glass, lying down, where it belongs.", "Champagne": "Burst with a neck on. Somebody cheered." };
  function named(s, burst) {
    var c = s.colour, k = s.skin, sh = s.shape, sl = Math.hypot(s.sx, s.sy) > .17; if (burst) return c === "ruby" ? "Red Rain" : sh === "jacks" ? "Champagne" : k.cane || k.rib || k.leaf ? "Party Weather" : "Angel Hair"; if (s.air < .55) return "Gob";
    if (s.air > 1.2) return sh === "jacks" ? "Genie" : "The Near Miss"; if (k.cane) return Math.abs(s.twist) > 2.2 ? "Barber's Pole" : "Humbug"; if (k.rib) return Math.abs(s.twist) > 2.2 ? "Barley Sugar" : "Pumpkin"; if (k.leaf) return "Pocket Money"; if (k.crackle) return "Frost on the Pond"; if (c === "sea" && sl) return "Low Tide";
    if (sh === "jacks") return sl ? "Swan" : "Medicine Bottle"; if (sh === "drop") return "Icicle"; if (sh === "twin") return "Snowman"; return sl ? "Slump" : s.air > 1.09 ? "Onion" : s.air >= .86 ? "Good Round One" : "Honest Wobble";
  }
  var hero = $("#hero"), cv = $("#glass"), fx = $("#fluff"), rail = $("#hung"), say = $("#say"), blow = $("#blow"), film = $("#backfilm"), back = $("#back"), g = null, V = { unit: 100, x: 0, y: 0, floor: -9, time: 0 }, dpr = 1, W = 0, H = 0, menu = 0, made = 0, seen = {}, purse = 0, S, bits = [], auto = true, lastTouch = -1e9, held = false, raf = 0, last = 0, onscreen = true, slow = 0, res = 1, calm = false, frozen = false;
  function gather() { var m = MENU[menu++ % MENU.length]; S = { shape: m[0], colour: m[1], tint: TINT[m[1]], skin: m[2] || {}, phase: "gather", t: 0, air: 0, heat: 1, sx: 0, sy: 0, sag: 0, ang: Math.random() * 6, spin: S ? S.spin : 1, twist: 0, ring: 0, light: 0, puff: 0, o: G.outline(m[0], 0) }; hero.style.setProperty("--now", hex(S.tint)); }
  function hooks() { return W < 700 ? [[.64, 30], [.86, 62], [.40, 52], [.16, 34], [.52, 92]] : [[.60, 44], [.735, 78], [.865, 40], [.475, 86], [.95, 96], [.36, 40], [.80, 128], [.235, 72], [.54, 132]]; }
  function size() {
    var r = hero.getBoundingClientRect(); W = r.width; H = r.height; dpr = Math.min(window.devicePixelRatio || 1, 1.75); var most = 2.3e6 * res; if (W * H * dpr * dpr > most) dpr = Math.sqrt(most / (W * H)); cv.width = Math.round(W * dpr); cv.height = Math.round(H * dpr); fx.width = Math.round(W); fx.height = Math.round(H);
    var tall = W / H < .95, u = tall ? Math.min(W * .215, H * .125) : Math.min(H * .195, W * .118); V.unit = u * dpr; V.x = (tall ? W * .84 : Math.min(W * .87, W * .5 + 900)) / u; V.y = H * (tall ? .665 : .56) / u; V.floor = H * (tall ? .30 : .235) / u; V.u = u; hero.style.setProperty("--tipx", V.x * u - 1.25 * u + "px"); hero.style.setProperty("--tipy", H - V.y * u + "px"); hero.style.setProperty("--unit", u + "px");
  }
  function hang(p, slot) {
    var hs = W < 700 ? 23 : clamp(W * .024, 30, 44), hk = hooks()[slot % hooks().length], old = $('[data-slot="' + slot % hooks().length + '"]', rail); if (old) old.remove();
    var li = document.createElement("li"), c = document.createElement("canvas"), d = Math.min(2, window.devicePixelRatio || 1), w = 3.2 * hs, h = (p.o.len + .35) * hs; c.width = Math.round(w * d); c.height = Math.round(h * d); c.style.width = w + "px"; c.style.height = h + "px"; li.dataset.slot = slot % hooks().length; li.style.left = hk[0] * 100 + "%"; li.style.setProperty("--len", hk[1] + "px"); li.style.setProperty("--glow", hex(p.tint)); li.style.setProperty("--swing", (2.6 + hk[1] * .012).toFixed(2) + "s");
    var q = { o: p.o, sag: p.sag, heat: 0, tint: p.tint, skin: p.skin, ang: p.ang, twist: p.twist, glow: 1.25, rot: Math.PI / 2 }; print(c, q, hs * d, w / 2 / hs, h / hs - .04); li.appendChild(document.createElement("i")); li.appendChild(c); rail.appendChild(li); return li;
  }
  function speak(name, value, first) { say.innerHTML = ""; var b = document.createElement("b"), p = document.createElement("span"), i = document.createElement("i"); b.textContent = name; p.textContent = LINES[name] || ""; i.innerHTML = '<svg aria-hidden="true"><use href="#glint"/></svg>' + value + (first ? "<small>new in the book</small>" : ""); say.append(b, i, p); say.classList.remove("in"); void say.offsetWidth; say.classList.add("in"); }
  function press(user) { if (user) { auto = false; lastTouch = performance.now(); if (audio()) tone(0, true); } held = true; hero.classList.add("holding"); }
  function release(user) {
    if (!held) return; held = false; hero.classList.remove("holding"); if (user) lastTouch = performance.now(); if (AC) tone(S.air, false); if (S.phase !== "blow") return;
    var name = named(S, false), first = !seen[name], perfect = S.air >= .86 && S.air <= 1.08, v = Math.round((8 + 26 * S.air * S.air) * (perfect ? 2 : 1) * (1 + Math.min(3, Math.abs(S.twist)) * .2) * (S.air > 1.08 ? 1 + (S.air - 1.08) * 5 : 1) * (first ? 5 : 1)); seen[name] = 1; purse += v; speak(name, v, first); if (user) { hero.classList.toggle("good", perfect); ring(S.air > .5 ? 980 / (S.air + .35) : 1500, perfect ? 3.2 : 1.5); if (perfect) setTimeout(ring, 90, 1470 / (S.air + .35), 2.4); }
    S.phase = "fly"; S.t = 0; S.px = V.x; S.py = V.y; S.vy = 0; S.slot = made++; S.heat0 = S.heat;
  }
  function burst() { var name = named(S, true), first = !seen[name], v = Math.round(20 * (first ? 5 : 1)); seen[name] = 1; speak(name, v, first); if (!auto) pop(); if (AC) tone(0, false); var x = (V.x - S.o.c) * V.u, y = H - V.y * V.u, col = hex(S.tint); for (var i = 0; i < 90; i++) { var a = Math.random() * 6.28, q = 90 + Math.random() * 420; bits.push({ x: x + Math.cos(a) * 30, y: y + Math.sin(a) * 30, vx: Math.cos(a) * q, vy: Math.sin(a) * q - 120, a: Math.random() * 6, r: (Math.random() - .5) * 9, l: 6 + Math.random() * 20, t: 0, e: 1.4 + Math.random() * 1.8, c: Math.random() < .7 ? "#ffd58a" : col }); } S.phase = "gone"; S.t = 0; S.puff = 1; S.scale = .001; S.heat = 0; }
  var tmp = null;
  function step(dt, now) {
    S.t += dt; V.time = now / 1000; if (S.puff > 0) S.puff = Math.max(0, S.puff - dt * 3.2);
    if (!auto && !held && now - lastTouch > 9000) auto = true;
    if (S.phase === "gather") { S.light = ease(S.t / .5); S.scale = mix(.55, 1, ease(S.t / .5)); S.heat = 1; if (S.t > .5) { S.phase = "ready"; S.t = 0; S.scale = 1; } }
    else if (S.phase === "ready") { S.heat = .96 + .04 * Math.sin(now / 900); if (auto && S.t > (made ? .9 : 1.1)) { S.goal = .9 + Math.random() * .14 + (Math.random() < .15 ? .16 : 0); press(false); } if (held) { S.phase = "blow"; S.t = 0; S.b = 0; } }
    else if (S.phase === "blow") {
      S.b = Math.min(1, S.b + dt * 4); S.air += (.24 + .36 * S.air) * S.b * dt; S.heat *= Math.exp(-.37 * dt); S.twist += S.spin * dt * .42; S.o = G.outline(S.shape, S.air, S.o); var r = ease((S.air - .74) / .16); S.ring = r * (.7 + .3 * Math.sin(now / 58)); if (!auto && AC) tone(S.air, true);
      hero.classList.toggle("now", S.air > .86); if (auto && S.air >= S.goal) release(false); else if (S.air >= 1.36) { burst(); held = false; hero.classList.remove("holding", "now"); }
    } else if (S.phase === "fly") {
      hero.classList.remove("now"); var hk = hooks()[S.slot % hooks().length], hs = W < 700 ? 23 : clamp(W * .024, 30, 44), beam = rail.getBoundingClientRect().bottom - hero.getBoundingClientRect().top, tx = hk[0] * W / V.u, ty = (H - beam - hk[1]) / V.u, a = clamp((S.t - .05) / .22, 0, 1), k = ease((S.t - .30) / .75);
      var dx = V.x - .1 * a, dy = V.y - .55 * a * a; S.px = mix(dx, tx, k); S.py = mix(dy, ty, ease((S.t - .30) / .66)) + Math.sin(k * 3.14) * .25; S.rot = ease((S.t - .2) / .7) * Math.PI / 2; S.scale = mix(1, hs / V.u, k); S.heat = S.heat0 * Math.exp(-S.t * 3.4); S.ring = Math.max(0, 1 - S.t * 2.2) * .8; S.light = mix(1, .55, k); S.spin *= Math.exp(-dt * 3);
      if (S.t > 1.08) { if (!still.matches) hang(S, S.slot).classList.add("new"); else hang(S, S.slot); gather(); }
    } else if (S.phase === "gone" && S.t > .75) gather();
    if (S.phase !== "fly") { S.spin += (.85 - S.spin) * dt * .55; } S.ang += S.spin * dt;
    // the slump lives in the glass: it goes round with the pipe, and gravity keeps pulling at whatever is lowest
    if (S.phase === "blow" || S.phase === "ready") { var cs = Math.cos(S.spin * dt), sn = Math.sin(S.spin * dt), x = S.sx * cs - S.sy * sn, y = S.sx * sn + S.sy * cs, soft = S.heat * (.35 + Math.min(1, S.air)) * .17 * (S.colour === "moon" ? -.7 : S.colour === "cobalt" ? .4 : 1); y -= soft * dt; var f = Math.exp(-dt * .5); S.sx = x * f; S.sy = y * f; S.sag = S.sy; }
    var sh = S.air > 1.12 && S.phase === "blow" ? (S.air - 1.12) * .05 : 0; if (S.phase !== "fly") { S.px = V.x + (sh ? (Math.random() - .5) * sh : 0); S.py = V.y + (sh ? (Math.random() - .5) * sh : 0); }
    root.style.setProperty("--breath", clamp(S.air, 0, 1).toFixed(3));
  }
  function fluff(dt) { if (!bits.length && !fx.on) return; var c = fx.getContext("2d"); c.clearRect(0, 0, fx.width, fx.height); fx.on = bits.length > 0; c.lineWidth = 1.3; c.globalCompositeOperation = "lighter"; for (var i = bits.length - 1; i >= 0; i--) { var b = bits[i]; b.t += dt; if (b.t > b.e) { bits.splice(i, 1); continue; } var d = Math.exp(-dt * 2.6); b.vx *= d; b.vy = b.vy * d + 150 * dt; b.x += (b.vx + Math.sin(b.t * 5 + b.a) * 22) * dt; b.y += b.vy * dt; b.a += b.r * dt; c.globalAlpha = Math.min(1, (b.e - b.t) * 1.6); c.strokeStyle = b.c; c.beginPath(); var q = b.l * .5; c.moveTo(b.x - Math.cos(b.a) * q, b.y - Math.sin(b.a) * q); c.quadraticCurveTo(b.x + Math.sin(b.a) * 6, b.y - Math.cos(b.a) * 6, b.x + Math.cos(b.a) * q, b.y + Math.sin(b.a) * q); c.stroke(); } }
  function frame(now) {
    raf = 0; if (frozen || !onscreen || document.hidden || !g) return; var dt = Math.min(.1, (now - last) / 1000 || .016); last = now; step(dt, now); if (g.media && film.readyState > 1 && !film.paused) g.picture(film, film.videoWidth, film.videoHeight); g.draw(S, V); fluff(dt);
    if (now > 2500) slow += dt > .03 ? 1 : slow > 0 ? -.5 : 0; if (slow > 60 && res > .35) { slow = 0; res *= .62; size(); } raf = requestAnimationFrame(frame);
  }
  function go() { if (!raf && g && !calm && onscreen && !document.hidden) { last = performance.now(); raf = requestAnimationFrame(frame); } }
  /** Stands still: one finished piece, for reduced motion. */
  function pose() { calm = true; gather(); S.air = 1; S.o = G.outline("free", 1); S.heat = .30; S.sag = -.07; S.ang = .6; S.ring = .25; S.light = 1; S.scale = 1; S.phase = "ready"; S.px = V.x; S.py = V.y; g.draw(S, V); }
  function furnish() { [["free", "amber", {}, .98, -.05], ["jacks", "cobalt", {}, 1, .1], ["block", "ruby", { cane: 5 }, .95, 0], ["free", "sea", {}, .8, -.12]].forEach(function (m, i) { hang({ o: G.outline(m[0], m[3]), sag: m[4], tint: TINT[m[1]], skin: m[2], ang: i, twist: 1.6 }, i); }); }
  function start() {
    try { g = new G.Glass(cv); } catch (e) { hero.classList.add("flat"); return; }
    size(); g.stone(W < 700 ? 768 : 1024); hero.classList.add("live");
    var art = M["media/hero.mp4"] ? film : M["img/keyart.webp"] ? back : null;
    if (art === film) { film.src = "media/hero.mp4"; film.addEventListener("playing", function () { if (!g.media) { g.picture(film, film.videoWidth, film.videoHeight); V.floor = -9; } }, { once: true }); if (!still.matches) { var p = film.play(); if (p) p.catch(function () { }); } }
    if (art) { var im = back; var put = function () { try { g.picture(im, im.naturalWidth, im.naturalHeight); if (calm) pose(); } catch (e) { } }; if (M["img/keyart.webp"]) im.complete && im.naturalWidth ? put() : im.addEventListener("load", put, { once: true }); }
    cv.addEventListener("webglcontextlost", function (e) { e.preventDefault(); cancelAnimationFrame(raf); raf = 0; hero.classList.remove("live"); hero.classList.add("flat"); g = null; });
    if (still.matches) { pose(); furnish(); } else { gather(); go(); }
  }
  if (cv && G) {
    start(); addEventListener("resize", function () { if (!g) return; size(); if (calm) pose(); });
    new IntersectionObserver(function (e) { onscreen = e[0].isIntersecting; if (onscreen) go(); else { if (held) release(false); if (film.src) film.pause(); } if (onscreen && film.src && film.paused && !still.matches) film.play().catch(function () { }); }, { threshold: .02 }).observe(hero);
    document.addEventListener("visibilitychange", function () { if (document.hidden) { if (held) release(false); } else go(); });
    if (g && !calm) {
      var px = 0, id = null; hero.addEventListener("pointerdown", function (e) { if (e.button || e.target.closest("a,button:not(#blow),nav")) return; if (held && auto) { held = false; } id = e.pointerId; px = e.clientX; try { hero.setPointerCapture(id); } catch (x) { } press(true); });
      hero.addEventListener("pointermove", function (e) { var d = e.clientX - px; px = e.clientX; if (S && (e.pointerId === id || e.pointerType === "mouse")) S.spin = clamp(S.spin + d * (id === null ? .006 : .02), -9, 9); });
      hero.addEventListener("pointerup", function (e) { if (e.pointerId === id) { id = null; release(true); } }); hero.addEventListener("pointercancel", function (e) { if (e.pointerId === id) { id = null; held = false; hero.classList.remove("holding"); if (AC) tone(0, false); S.phase === "blow" && S.air > .2 ? (held = true, release(true)) : 0; } });
      hero.addEventListener("contextmenu", function (e) { if (!e.target.closest("a")) e.preventDefault(); }); blow.addEventListener("keydown", function (e) { if (e.key === " " || e.key === "Enter") { e.preventDefault(); if (!e.repeat) press(true); } else if (/^Arrow(Left|Right)$/.test(e.key)) { e.preventDefault(); S.spin = clamp(S.spin + (e.key === "ArrowLeft" ? -1.2 : 1.2), -9, 9); } }); blow.addEventListener("keyup", function (e) { if (e.key === " " || e.key === "Enter") { e.preventDefault(); release(true); } }); blow.addEventListener("blur", function () { if (held && !auto) release(true); });
    } else blow.disabled = true;
  }

  // ------------------------------------------------------------ the verb, shown: the game's own loops, or our glass until they exist
  var near = new IntersectionObserver(function (es) { es.forEach(function (e) { e.target.near = e.isIntersecting; if (e.target.tagName === "VIDEO") { var v = e.target; if (e.isIntersecting) { if (!v.src) v.src = v.dataset.media; if (!still.matches) { var p = v.play(); if (p) p.catch(function () { }); } } else if (v.src) v.pause(); } }); if (demos.some(function (d) { return d.near; })) run(); }, { rootMargin: "10% 0px" });
  var demos = $$("canvas[data-demo]").filter(function (c) { return !M[c.dataset.film]; }), drun = 0;
  $$("video[data-media]").forEach(function (v) { if (!M[v.dataset.media]) { v.hidden = true; return; } var c = $("canvas", v.parentNode); if (c) c.hidden = true; var po = v.dataset.media.replace(/^media\/(.*)\.mp4$/, "img/$1.webp"); if (M[po]) v.poster = po; if (still.matches) v.controls = true; near.observe(v); });
  var P = demos.map(function (c, i) { near.observe(c); return { shape: "free", tint: TINT[["amber", "ruby", "sea"][i]], skin: i === 1 ? { cane: 5 } : {}, o: null, ang: 0, sag: 0, twist: 0 }; });
  function demo(c, p, now) {
    var k = c.dataset.demo, t, w = c.clientWidth, h = c.clientHeight, d = Math.min(1.5, window.devicePixelRatio || 1), u = Math.min(w * .185, h * .27) * d; if (!w) return; if (c.width !== Math.round(w * d)) { c.width = Math.round(w * d); c.height = Math.round(h * d); }
    p.px = p.py = undefined; p.rot = 0; p.light = 1; p.ring = 0; p.glow = 1.2; var air = 1, X = c.width / u - w * .04 / (u / d), Y = c.height / u * .5; X = c.width / u * .80;
    if (k === "hold") { t = still.matches ? 2.6 : (now / 1000) % 4.4; var b = clamp(t / 3.3, 0, 1); air = b * b * .55 + b * .45; p.heat = mix(1, .33, b) * (1 - ease((t - 3.4) / .9) * .35); p.ang = now / 1100; p.sag = -.05 * b; }
    else if (k === "turn") { t = still.matches ? 5 : (now / 1000) % 8; var on = ease((t - 2.6) / .7) - ease((t - 7) / .9); air = .92; p.heat = .33; p.ang += (still.matches ? 0 : .016) * mix(.12, 5.2, on); p.twist = 1.3; p.sag = mix(p.sag, -mix(.34, .015, on), .03); c.parentNode.classList.toggle("on", on > .5); }
    else { t = still.matches ? 1.5 : (now / 1000) % 4.6; air = mix(.80, 1, ease(t / 1.4)); p.heat = .33 * Math.exp(-Math.max(0, t - 1.6) * 2.6); p.ring = ease((t - .4) / .8) * (.7 + .3 * Math.sin(now / 58)) * (1 - ease((t - 1.6) / .5)); p.ang = now / 1300; p.sag = -.05; var f = Math.max(0, t - 1.6); p.px = X - f * .05; p.py = Y - f * f * .9 + (still.matches ? 0 : 0); p.rot = -f * .10; if (t > 3.9) { p.light = 0; } }
    p.o = G.outline(p.shape, air, p.o); print(c, p, u, X, Y, true); c.parentNode.style.setProperty("--hot", clamp(p.heat * 1.5, 0, 1).toFixed(2));
  }
  function run() { if (drun) return; drun = requestAnimationFrame(function f(now) { drun = 0; if (document.hidden || !G) return; var any = false; demos.forEach(function (c, i) { if (c.near) { any = true; demo(c, P[i], now); } }); if (any && !still.matches) drun = requestAnimationFrame(f); }); }
  document.addEventListener("visibilitychange", function () { if (!document.hidden) run(); });

  // ------------------------------------------------------------ the Style Book, printed once when it comes near
  var shelf = $("#pieces"); if (shelf && G) new IntersectionObserver(function (e, me) {
    if (!e[0].isIntersecting) return; me.disconnect(); $$("li", shelf).forEach(function (li) {
      var c = $("canvas", li); if (M["img/style-" + li.dataset.id + ".webp"]) { var im = new Image(); im.alt = ""; im.src = "img/style-" + li.dataset.id + ".webp"; c.replaceWith(im); return; }
      var w = c.clientWidth || 200, h = c.clientHeight || 240, d = Math.min(2, window.devicePixelRatio || 1), k = {}; if (li.dataset.skin) li.dataset.skin.split(",").forEach(function (x) { var a = x.split(":"); k[a[0]] = +a[1]; }); c.width = w * d; c.height = h * d; var up = li.dataset.up === "1", o = G.outline(li.dataset.shape, +li.dataset.air), u = Math.min(h / (o.len + .3), w / 2.5) * d * (+li.dataset.scale || 1);
      li.style.setProperty("--glow", hex(TINT[li.dataset.colour])); print(c, { o: o, sag: +li.dataset.sag, heat: 0, tint: TINT[li.dataset.colour], skin: k, ang: +li.dataset.ang || .5, twist: +li.dataset.twist || 0, glow: 1.3, rot: Math.PI / 2 }, u, w * d / 2 / u, o.len + .06);
    });
  }, { rootMargin: "60% 0px" }).observe(shelf);

  // ------------------------------------------------------------ twelve techniques, one picture frame
  var lab = $("#lab"), techs = $$("#techs button"), A = $("#off"), B = $("#on"), cut = $("#cut"), cap = $("#techline"), any = techs.filter(function (b) { return M["img/tech-" + b.dataset.n + "-on.webp"] && M["img/tech-" + b.dataset.n + "-off.webp"]; });
  function slide() { lab.style.setProperty("--cut", cut.value + "%"); cut.setAttribute("aria-valuetext", cut.value + " percent switched off"); }
  function pick(b) { techs.forEach(function (x) { x.setAttribute("aria-pressed", String(x === b)); }); cap.textContent = b.dataset.line; var n = b.dataset.n, name = $("span", b).textContent; A.src = "img/tech-" + n + "-off.webp"; B.src = "img/tech-" + n + "-on.webp"; A.alt = name + " switched off"; B.alt = name + " switched on"; cut.setAttribute("aria-label", "Compare: " + name + " off and on"); }
  if (any.length) { lab.classList.add("ready"); techs.forEach(function (b) { if (any.indexOf(b) < 0) { b.disabled = true; } b.addEventListener("click", function () { pick(b); }); }); cut.addEventListener("input", slide); slide(); new IntersectionObserver(function (e, me) { if (e[0].isIntersecting) { me.disconnect(); pick(any[0]); } }, { rootMargin: "60% 0px" }).observe(lab); }
  else { lab.classList.add("plain"); techs.forEach(function (b) { b.disabled = true; var s = document.createElement("small"); s.textContent = b.dataset.line; b.appendChild(s); }); }

  // ------------------------------------------------------------ the trailer
  var tr = $("#trailer video"), tb = $("#playtrailer"); if (tr && M["media/trailer.mp4"]) { if (M["img/trailer.webp"]) tr.poster = "img/trailer.webp"; tb.addEventListener("click", function () { tr.src = tr.src || "media/trailer.mp4"; tr.controls = true; tb.hidden = true; var p = tr.play(); if (p) p.catch(function () { }); tr.focus(); }); }

  // ------------------------------------------------------------ downloads
  function big(b) { return b >= 1e6 ? Math.round(b / 1e6) + " MB" : Math.round(b / 1e3) + " KB"; }
  if (window.fetch) fetch("downloads.json").then(function (r) { return r.ok ? r.json() : null; }).then(function (d) { if (!d) return; $$("[data-os]").forEach(function (li) { var f = d.files[li.dataset.os]; if (!f) return; if (f.bytes) $(".mb", li).textContent = big(f.bytes); if (f.file) $("a", li).href = d.base + f.file; }); if (d.play) $$(".playmb").forEach(function (e) { e.textContent = "About " + big(d.play) + " to load."; }); }).catch(function () { });
  var ua = navigator.userAgent, os = /Android/.test(ua) ? "android" : /iPhone|iPad|iPod/.test(ua) || /Mac/.test(ua) && navigator.maxTouchPoints > 1 ? "" : /Mac/.test(ua) ? "mac" : /Win/.test(ua) ? "windows" : /Linux|X11/.test(ua) && !/CrOS/.test(ua) ? "linux" : "", mine = os && $('[data-os="' + os + '"]');
  if (mine) { mine.classList.add("yours"); mine.parentNode.prepend(mine); $("#take").textContent = "Or take it home for " + $("b", mine).textContent; }

  window.OGB = { state: function () { return S; }, print: print, tints: TINT, outline: function (a, b) { return G.outline(a, b); }, hold: function () { press(true); }, drop: function () { release(true); }, furnish: furnish, freeze: function (on) { frozen = on; if (!on) go(); }, live: function () { return !!g; }, res: function () { return [cv.width, cv.height, res]; } };
})();
