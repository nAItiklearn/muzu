const groups = [
  ['Files', 'Drop a folder to zip it, shrink a photo to fit a form, or combine a stack of scans into a PDF.'],
  ['Windows', 'Put two documents side by side or give a reference window a third of the screen. Open the wheel with the shortcut to target your active window.'],
  ['Explorer', 'Copy full file paths, calculate a SHA-256 checksum or open a terminal in a folder you choose.'],
  ['Capture', 'Grab a region, read text from an image or draw opaque masks over private details. Review the whole screen before sharing.'],
  ['Clipboard', 'Open Windows clipboard history, turn rich text into plain text or save a copied picture as a PNG.'],
  ['Quick', 'Keep the display awake during a presentation, open the sound mixer or blank the screen while you wipe it.'],
  ['Care', 'Inspect your largest files or find identical copies in a folder. You pick what goes to the Recycle Bin.'],
  ['Settings', 'Turn on a floating drop target, check where FFmpeg is installed or look up the keyboard controls.']
];
const el = id => document.getElementById(id);
let current = 0;
const buttons = groups.map(([label],i) => {
  const button = document.createElement('button');
  button.setAttribute('aria-label',label);
  button.style.left = (50 + 28.6 * Math.sin(i*Math.PI/4)) + '%';
  button.style.top = (51.1 - 27.75 * Math.cos(i*Math.PI/4)) + '%';
  button.onclick = () => select(i);
  button.onkeydown = event => {
    if (!['ArrowRight','ArrowLeft'].includes(event.key)) return;
    event.preventDefault();
    select(i + (event.key === 'ArrowRight' ? 1 : -1));
    buttons[current].focus();
  };
  el('targets').append(button);
  return button;
});
function select(index) {
  current = (index + groups.length) % groups.length;
  buttons.forEach((b,i) => b.setAttribute('aria-pressed',String(i === current)));
  [el('group').textContent, el('detail').textContent] = groups[current];
  el('position').textContent = '0' + (current+1) + ' / 08';
}
el('prev').onclick = () => select(current-1);
el('next').onclick = () => select(current+1);
select(0);

if (window.gsap && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
  gsap.from('.intro > *', {opacity:0, y:16, duration:.7, stagger:.08, ease:'power3.out'});
  gsap.from('.landscape', {opacity:0, y:22, duration:1.1, ease:'power2.out'});
  const observer = new IntersectionObserver(entries => {
    for (const entry of entries) {
      if (!entry.isIntersecting) continue;
      gsap.from(entry.target, {opacity:0, y:20, duration:.65, ease:'power2.out'});
      observer.unobserve(entry.target);
    }
  }, {threshold:.12});
  document.querySelectorAll('.visual, .steps article, .columns, .end span').forEach(node=>observer.observe(node));
}
