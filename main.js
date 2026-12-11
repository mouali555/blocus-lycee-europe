// ============================================================
// Le Cœur de Pierre — site de téléchargement
// ============================================================

// Lien du fichier à télécharger. Il pointe vers la dernière « release »
// GitHub du dépôt : publier une nouvelle release met le site à jour tout seul.
const DOWNLOAD_URL =
  "https://github.com/mouali555/blocus-lycee-europe/releases/latest/download/LeCoeurDePierre-Windows.zip";

(() => {
  "use strict";

  // ---------- Boutons de téléchargement ----------
  // Le bouton du haut fait défiler jusqu'aux instructions ;
  // celui de la section « Télécharger » lance le fichier.
  const big = document.querySelector("#telecharger .js-download");
  if (big) big.href = DOWNLOAD_URL;

  // ---------- Barre de navigation ----------
  const nav = document.getElementById("nav");
  const onScroll = () => nav.classList.toggle("scrolled", window.scrollY > 40);
  window.addEventListener("scroll", onScroll, { passive: true });
  onScroll();

  // ---------- Apparition au défilement ----------
  const items = document.querySelectorAll(".reveal");
  if ("IntersectionObserver" in window) {
    const io = new IntersectionObserver((entries) => {
      for (const e of entries) {
        if (e.isIntersecting) { e.target.classList.add("visible"); io.unobserve(e.target); }
      }
    }, { threshold: 0.12 });
    items.forEach((el) => io.observe(el));
  } else {
    items.forEach((el) => el.classList.add("visible"));
  }

  // ---------- Onglets des plateaux ----------
  const tabs = document.querySelectorAll(".board-tabs button");
  const shot = document.getElementById("board-shot");
  const text = document.getElementById("board-text");
  tabs.forEach((tab) => {
    tab.addEventListener("click", () => {
      if (tab.getAttribute("aria-selected") === "true") return;
      tabs.forEach((t) => t.setAttribute("aria-selected", String(t === tab)));
      shot.classList.add("fading");
      const next = new Image();
      next.onload = () => {
        shot.src = next.src;
        text.textContent = tab.dataset.text;
        requestAnimationFrame(() => shot.classList.remove("fading"));
      };
      next.src = tab.dataset.shot;
    });
  });
  // Précharge les autres captures une fois la page chargée.
  window.addEventListener("load", () => tabs.forEach((t) => { new Image().src = t.dataset.shot; }));

  // ---------- Braises qui montent ----------
  const canvas = document.getElementById("embers");
  const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  if (!canvas || reduce) return;
  const ctx = canvas.getContext("2d");
  let w = 0, h = 0, dpr = 1;
  const embers = [];
  const count = window.innerWidth < 700 ? 22 : 45;

  function resize() {
    dpr = Math.min(window.devicePixelRatio || 1, 2);
    w = window.innerWidth; h = window.innerHeight;
    canvas.width = w * dpr; canvas.height = h * dpr;
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }
  function spawn(e, anywhere) {
    e.x = Math.random() * w;
    e.y = anywhere ? Math.random() * h : h + 10;
    e.r = 0.8 + Math.random() * 2.2;
    e.vy = 12 + Math.random() * 28;
    e.drift = Math.random() * Math.PI * 2;
    e.life = 0.4 + Math.random() * 0.6;
    e.hue = Math.random() < 0.8 ? 38 : 8;   // or, parfois rouge braise
    return e;
  }
  resize();
  window.addEventListener("resize", resize);
  for (let i = 0; i < count; i++) embers.push(spawn({}, true));

  let last = performance.now();
  function frame(now) {
    const dt = Math.min((now - last) / 1000, 0.05);
    last = now;
    ctx.clearRect(0, 0, w, h);
    for (const e of embers) {
      e.y -= e.vy * dt;
      e.drift += dt * 0.8;
      e.x += Math.sin(e.drift) * 10 * dt;
      if (e.y < -10) spawn(e, false);
      const fade = Math.min(1, e.y / h + 0.15) * e.life;
      const g = ctx.createRadialGradient(e.x, e.y, 0, e.x, e.y, e.r * 4);
      g.addColorStop(0, `hsla(${e.hue}, 90%, 70%, ${fade})`);
      g.addColorStop(1, `hsla(${e.hue}, 90%, 50%, 0)`);
      ctx.fillStyle = g;
      ctx.beginPath();
      ctx.arc(e.x, e.y, e.r * 4, 0, Math.PI * 2);
      ctx.fill();
    }
    requestAnimationFrame(frame);
  }
  // Ne dessine que lorsque l'onglet est visible (économise la batterie).
  requestAnimationFrame(frame);
})();
