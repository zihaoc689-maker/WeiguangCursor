// Runs in the extension isolated world. Only the local preferences are read.
// No remote resources, page text, key logging, timers when inactive, or network.
(() => {
  'use strict';
  let opt = { ...WG.defaults }, active = null, consumeAux = false;
  const store = globalThis.chrome?.storage;
  const skip = 'a[href],area,button,input,select,textarea,label,summary,video,audio,canvas,object,embed,[contenteditable]:not([contenteditable=false]),[role=link],[role=button],[role=textbox],[role=slider],[draggable=true]';
  const clamp = (v, a, b) => Math.max(a, Math.min(v, b));
  function configure(data) {
    opt = { ...WG.defaults, ...(data || {}) };
    if (!opt.enabled) stop();
  }
  store?.local.get('settings', res => configure(res.settings));
  store?.onChanged.addListener((changes, area) => {
    if (area === 'local' && changes.settings) configure(changes.settings.newValue);
  });

  function scroller(path) {
    const root = document.scrollingElement;
    for (const el of path) {
      if (!(el instanceof Element) || el === root || el === document.body) continue;
      const style = getComputedStyle(el);
      const h = opt.horizontal && /auto|scroll|overlay/.test(style.overflowX) && el.scrollWidth > el.clientWidth + 1;
      const v = /auto|scroll|overlay/.test(style.overflowY) && el.scrollHeight > el.clientHeight + 1;
      if (h || v) return { el, h, v };
    }
    if (!root) return null;
    const a = getComputedStyle(root), b = document.body && getComputedStyle(document.body);
    const allowed = key => !/hidden|clip/.test(a[key]) && (!b || a[key] !== 'visible' || !/hidden|clip/.test(b[key]));
    const v = allowed('overflowY') && root.scrollHeight > root.clientHeight + 1;
    const h = opt.horizontal && allowed('overflowX') && root.scrollWidth > root.clientWidth + 1;
    return h || v ? { el: root, h, v } : null;
  }
  function node(kind, attrs) {
    const el = document.createElementNS('http://www.w3.org/2000/svg', kind);
    for (const [name, value] of Object.entries(attrs)) el.setAttribute(name, value);
    return el;
  }
  function path(d, fill, props) {
    return node('path', { d, fill, 'fill-rule': 'evenodd', ...props });
  }
  function plate(state, root) {
    const [outline, arrow, core, trim, paper, ink, rim, width] = WG.paths[opt.family] || WG.paths[0];
    const { h, v } = state;
    const svg = node('svg', { viewBox: '0 0 64 64', width: opt.size, height: opt.size });
    svg.style.cssText = 'position:fixed;left:' + state.x + 'px;top:' + state.y + 'px;transform:translate(-50%,-50%);overflow:visible;filter:drop-shadow(0 1px 2px #101c3329)';
    const group = node('g', {});
    group.append(path(outline, paper, { stroke: rim, 'stroke-width': width, 'stroke-linejoin': 'round' }));
    if (trim && !h) group.append(path(trim, opt.color));
    const arrows = [];
    for (let i=0; i<4; i++) {
      if (i % 2 ? !h : !v) continue;
      const item = path(arrow, ink, { transform: 'rotate(' + (90*i) + ' 32 32)' });
      arrows.push([i, item]); group.append(item);
    }
    group.append(path(core, opt.color)); svg.append(group); root.append(svg);
    const pointer = node('svg', { viewBox: '-16 -16 32 32', width: 27, height: 27 });
    pointer.style.cssText = 'position:fixed;left:0;top:0;display:none;filter:drop-shadow(0 1px 1px #101c3350)';
    pointer.append(path('M0 -13 L11 7 L0 3 L-11 7 Z', opt.color, {stroke: paper, 'stroke-width': 3, 'stroke-linejoin': 'round'}));
    root.append(pointer);
    if (opt.motion && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
      group.style.transformOrigin = '32px 32px';
      group.animate([{transform:'scale(1)'}, {transform:'scale(1.055)'}, {transform:'scale(1)'}],
        { duration: opt.period, iterations: Infinity, easing:'ease-in-out' });
    }
    return (dx, dy, x, y) => {
      const dir = !dx && !dy ? -1 : Math.abs(dx) > Math.abs(dy) ? dx < 0 ? 3 : 1 : dy < 0 ? 0 : 2;
      for (const [i, el] of arrows) el.setAttribute('fill', i === dir ? opt.color : ink);
      pointer.style.display = Math.hypot(x-state.x,y-state.y) > Math.max(opt.size*.60,opt.dead) ? 'block' : 'none';
      pointer.style.transform = 'translate(' + (x-13.5) + 'px,' + (y-13.5) + 'px) rotate(' +
        Math.atan2(x-state.x, state.y-y) + 'rad)';
    };
  }
  function stop() {
    if (!active) return;
    cancelAnimationFrame(active.frame);
    active.listeners.abort();
    active.host.remove(); active = null;
  }
  function start(event, target) {
    const host = document.createElement('div');
    host.setAttribute('aria-hidden','true');
    host.style.cssText = 'all:initial!important;cursor:none!important;display:block!important;position:fixed!important;inset:0!important;z-index:2147483647!important;user-select:none!important;pointer-events:auto!important;opacity:' + opt.power/100 + '!important;';
    const root = host.attachShadow({mode:'closed'});
    const state = active = { ...target, host, x:event.clientX, y:event.clientY, listeners:new AbortController() };
    const draw = plate(state,root);
    (document.fullscreenElement || document.documentElement).append(host);
    const signal = state.listeners.signal;
    const on = (name, fn, passive = true) => window.addEventListener(name, fn, { capture:true, passive, signal });
    let dx=0,dy=0,ex=0,ey=0,moved=false,prev=performance.now();
    const speed = d => Math.sign(d) * Math.min(3400, Math.pow(Math.max(0,Math.abs(d)-opt.dead),1.45) * 1.4 * opt.speed/100);
    on('mousemove', e => {
      dx = target.h ? speed(e.clientX-state.x) : 0;
      dy = target.v ? speed(e.clientY-state.y) : 0;
      moved ||= Boolean(dx || dy);
      draw(dx,dy,e.clientX,e.clientY);
    });
    on('mouseup', e => {
      if (e.button === 1 && (opt.hold || moved && e.timeStamp-event.timeStamp > 130)) stop();
    });
    on('keydown', e => { if (e.key === 'Escape') stop(); });
    on('wheel',stop); on('blur',stop); on('pagehide',stop); on('resize',stop);
    on('pointercancel',stop); on('visibilitychange',stop);
    const advance = t => {
      if (!host.isConnected || !target.el.isConnected || document.hidden) { stop(); return; }
      const dt = clamp(t-prev,0,48) / 1000; prev=t;
      ex += dx * dt; ey += dy * dt;
      const x = Math.trunc(ex), y = Math.trunc(ey);
      if (x || y) {
        target.el.scrollBy({left:x, top:y, behavior:'instant'});
        ex -= x; ey -= y;
      }
      state.frame=requestAnimationFrame(advance);
    };
    state.frame=requestAnimationFrame(advance);
  }
  window.addEventListener('mousedown', event => {
    if (active) { stop(); event.preventDefault(); consumeAux = event.button === 1; return; }
    consumeAux = false;
    if (!opt.enabled || event.defaultPrevented || event.button !== 1 || event.ctrlKey || event.shiftKey ||
        event.metaKey || event.altKey || document.designMode === 'on' || document.pointerLockElement) return;
    const chain = event.composedPath();
    if (chain.some(el => el instanceof Element && (el.matches(skip) || el.isContentEditable))) return;
    const target = scroller(chain);
    if (!target) return;
    try {
      start(event,target);
      event.preventDefault(); consumeAux = true;
    } catch { stop(); }
  }, {capture:true,passive:false});
  window.addEventListener('auxclick', e => {
    if (consumeAux && e.button === 1) { e.preventDefault(); consumeAux = false; }
  }, {capture:true,passive:false});
})();
