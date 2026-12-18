const el = id => document.getElementById(id);
if (el('targets')) {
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
}

if (window.gsap && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
  if (el('dial')) gsap.from('.intro > *', {opacity:0, y:16, duration:.7, stagger:.08, ease:'power3.out'});

  const observer = new IntersectionObserver(entries => {
    for (const entry of entries) {
      if (!entry.isIntersecting) continue;
      gsap.from(entry.target, {opacity:0, y:20, duration:.65, ease:'power2.out'});
      observer.unobserve(entry.target);
    }
  }, {threshold:.12});
  document.querySelectorAll('.visual, .steps article, .columns, .end span, .pair article, .lab, .facts').forEach(node=>observer.observe(node));
}

if (el('picture')) {
// Keep the original in memory only for this tab. A newer selection invalidates pending encodes.
let revision = 0;
let original = el('picture');
let sourceBytes = 0;
let outputURL;
const photos = [
  ['lake.jpg','A cabin beside a mountain lake',391759],
  ['forest.jpg','A stream in a forest',565571],
  ['trail.jpg','A road through a desert canyon',763738]
];
function highlight(index){
  [...el('samples').children].forEach((button,i)=>button.setAttribute('aria-pressed',String(i===index)));
}
function choosePhoto(index){
  if(original.src.startsWith('blob:')) URL.revokeObjectURL(original.src);
  const [path,description,bytes]=photos[index];
  original=new Image();
  original.src=path;
  el('picture').src=path;
  el('picture').alt=description;
  el('caption').textContent=path;
  sourceBytes=bytes;
  highlight(index);
  preview();
}
photos.forEach(([path,alt],index)=>{
  const button=document.createElement('button');
  const image=new Image();
  image.src=path;image.alt=alt;
  button.type='button';
  button.append(image);
  button.onclick=()=>choosePhoto(index);
  el('samples').append(button);
});
el('reset').onclick=()=>{
  document.querySelector('[value="100"]').checked=true;
  choosePhoto(0);
};
const encode = (canvas, quality) => new Promise(resolve => canvas.toBlob(resolve,'image/jpeg',quality));
async function preview() {
  const id = ++revision;
  const target = +document.querySelector('[name=limit]:checked').value * 1000;
  el('save').removeAttribute('href');
  document.querySelector('.meter span').style.transform = 'scaleX(0)';
  el('stats').textContent = 'Preparing preview…';
  try {
    await original.decode();
    if (id !== revision) return;
    const canvas = document.createElement('canvas');
    const ctx = canvas.getContext('2d');
    let width = Math.min(original.naturalWidth, 4200);
    const ratio = original.naturalHeight / original.naturalWidth;
    width = Math.min(width, Math.floor(4200/ratio));
    for (; width >= 1; width = Math.floor(width*.75)) {
      canvas.width = width;
      canvas.height = Math.max(1, Math.round(width * ratio));
      ctx.fillStyle = '#fcfbf6';
      ctx.fillRect(0,0,width,canvas.height);
      ctx.drawImage(original,0,0,width,canvas.height);
      for (let quality = 92; quality >= 32; quality -= 10) {
        const blob = await encode(canvas,quality/100);
        if (id !== revision) return;
        if (!blob || blob.size > target) continue;
        if (outputURL) URL.revokeObjectURL(outputURL);
        outputURL = URL.createObjectURL(blob);
        el('save').href = outputURL;
        const before = sourceBytes ? (sourceBytes/1000).toFixed(1)+' KB → ' : 'Output  ';
        document.querySelector('.meter span').style.transform = 'scaleX(' + blob.size / target + ')';
        el('stats').textContent = before+(blob.size/1000).toFixed(1)+' KB · '+width+' × '+canvas.height+' px';
        return;
      }
    }
    throw Error();
  } catch {
    if (id === revision) el('stats').textContent = 'Could not encode this image. Try another JPEG or PNG.';
  }
}
el('photo').onchange = async event => {
  const file = event.target.files[0];
  if (!file) return;
  event.target.value = '';
  const id = ++revision;
  el('save').removeAttribute('href');
  document.querySelector('.meter span').style.transform = 'scaleX(0)';
  if (!['image/png','image/jpeg'].includes(file.type) || file.size > 25000000) {
    el('stats').textContent = 'Choose a JPEG or PNG smaller than 25 MB.';
    return;
  }
  const image = new Image();
  image.src = URL.createObjectURL(file);
  try {
    await image.decode();
    if (id !== revision) { URL.revokeObjectURL(image.src); return; }
    if (original.src.startsWith('blob:')) URL.revokeObjectURL(original.src);
    original = image;
    highlight(-1);
    el('picture').src = image.src;
    el('picture').alt = 'Your selected photo';
    el('caption').textContent = file.name;
    sourceBytes = file.size;
    preview();
  } catch {
    URL.revokeObjectURL(image.src);
    if (id === revision) el('stats').textContent = 'Unreadable image. Choose a different file.';
  }
};
document.querySelectorAll('[name=limit]').forEach(input => input.onchange = preview);
choosePhoto(0);

}
