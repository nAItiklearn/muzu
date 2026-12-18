(() => {
  const get = id => document.getElementById(id);
  const canvas = get('edit');
  const photo = new Image();
  let square = false, mirror = false, turns = 0;
  function paint() {
    if (!photo.naturalWidth) return;
    const side = Math.min(photo.naturalWidth, photo.naturalHeight);
    const w = square ? side : photo.naturalWidth;
    const h = square ? side : photo.naturalHeight;
    canvas.width = turns % 2 ? h : w;
    canvas.height = turns % 2 ? w : h;
    const ctx = canvas.getContext('2d');
    ctx.translate(canvas.width / 2, canvas.height / 2);
    ctx.scale(mirror ? -1 : 1, 1);
    ctx.rotate(turns * Math.PI / 2);
    ctx.drawImage(photo, (photo.naturalWidth-w)/2, (photo.naturalHeight-h)/2, w, h, -w/2, -h/2, w, h);
    get('crop').setAttribute('aria-pressed', String(square));
    get('mirror').setAttribute('aria-pressed', String(mirror));
    get('dimensions').textContent = canvas.width + ' × ' + canvas.height + ' px · ' + turns*90 + '°' + (mirror ? ' · Mirrored' : '');
  }
  photo.onload = paint;
  photo.onerror = () => get('dimensions').textContent = 'The sample could not load. Refresh to retry.';
  photo.src = 'trail.jpg';
  get('crop').onclick = () => { square = !square; paint(); };
  get('mirror').onclick = () => { mirror = !mirror; paint(); };
  get('rotate').onclick = () => { turns = (turns + (mirror ? 3 : 1)) % 4; paint(); };
  get('restore').onclick = () => { turns = 0; square = mirror = false; paint(); };

  const input = get('hashFile'), output = get('digest');
  let revision = 0;
  async function checksum(file) {
    const id = ++revision;
    document.querySelector('.verify small').textContent = file ? 'SHA-256 checksum' : 'SHA-256 · lake.jpg';
    if (file && file.size > 20000000) {
      output.value = 'Choose a smaller file (20 MB maximum).';
      return;
    }
    output.value = 'Checking…';
    try {
      if (!file) {
        const sample = await fetch('lake.jpg');
        if (!sample.ok) throw new Error();
        file = await sample.blob();
      }
      const bytes = await crypto.subtle.digest('SHA-256', await file.arrayBuffer());
      if (id === revision) output.value = Array.from(new Uint8Array(bytes), b => b.toString(16).padStart(2,'0')).join('');
    } catch {
      if (id === revision) output.value = 'Could not read this file. Use HTTPS or localhost and try again.';
    }
  }
  input.onchange = () => { if (input.files.length) checksum(input.files[0]); };
  get('hashSample').onclick = () => { input.value = ''; checksum(); };
  checksum();
})();
