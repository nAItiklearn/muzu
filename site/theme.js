(() => {
  let dark = matchMedia('(prefers-color-scheme: dark)').matches;
  try {
    const saved = localStorage.getItem('muzu-theme');
    if (saved !== null) dark = saved === 'dark';
  } catch {}
  function apply() {
    document.documentElement.dataset.theme = dark ? 'dark' : 'light';
    document.getElementById('theme')?.setAttribute('aria-pressed', String(dark));
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content',dark?'#111722':'#fbfcfe');
  }
  apply();
  addEventListener('DOMContentLoaded',()=>{
    apply();
    document.getElementById('theme').onclick = () => {
      dark = !dark;
      apply();
      try { localStorage.setItem('muzu-theme',dark?'dark':'light'); } catch {}
    };
  });
})();
