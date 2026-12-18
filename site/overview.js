(() => {
  const id = name => document.getElementById(name);
  const samples = [
    ['Summit.jpg', 'Get a photo ready to send', 'Fit JPEG to KB', 'Resize width', 'Strip metadata'],
    ['Trip notes.pdf', 'Put the pages in order', 'Arrange PDF pages', 'Number PDF pages', 'Sign PDF with ink'],
    ['Hike.mp4', 'Cut a clip for the group', 'Trim video', 'Mute video', 'Video to GIF'],
    ['Field notes.wav', 'Tidy up a recording', 'Remove silence from audio', 'Normalize audio', 'MP3 audio'],
    ['Photos.zip', 'Check a shared archive', 'Copy SHA-256 checksum', 'Extract ZIP', 'Show file in Explorer']
  ];
  const types = document.querySelectorAll('.types button');
  function choose(i) {
    const [name, heading, ...actions] = samples[i];
    document.querySelector('.match').dataset.kind = i;
    id('file-label').textContent = name;
    id('task-title').textContent = heading;
    id('file-actions').replaceChildren(...actions.map(action => {
      const item = document.createElement('li');
      item.textContent = action;
      return item;
    }));
    types.forEach((button,j) => button.setAttribute('aria-pressed', String(i === j)));
  }
  types.forEach((button,i) => button.onclick = () => choose(i));
  choose(0);
  fetch('actions.json').then(r => r.json()).then(groups => {
    id('action-total').textContent = Object.values(groups).flat().length;
  }).catch(() => {}); // Keep the packaged count when offline.
  const mask = id('cover-private');
  mask.onclick = () => {
    const active = document.querySelector('.message-paper').classList.toggle('covered');
    mask.setAttribute('aria-pressed', String(active));
    mask.textContent = active ? 'Reveal sample details' : 'Mask sample details';
  };
  const files = [['Summit.jpg','Images'], ['Trip notes.pdf','PDFs'], ['Camp.png','Images'], ['Hike.mp4','Videos']];
  const sort = id('tidy-files');
  let sorted = false;
  function render() {
    const rows = sorted ? [['Images','2 files'],['PDFs','1 file'],['Videos','1 file']] : files;
    id('tray-files').replaceChildren(...rows.map(([name, info]) => {
      const row = document.createElement('div');
      const detail = document.createElement('span');
      detail.textContent = sorted ? info : name.split('.').pop().toUpperCase();
      row.append(name,detail);
      return row;
    }));
    id('tray-files').classList.toggle('sorted',sorted);
    id('sort-result').value = sorted ? '4 files in 3 folders' : '4 sample files';
    sort.textContent = sorted ? 'Undo sorting' : 'Sort sample files';
  }
  sort.onclick = () => { sorted = !sorted; render(); };
  render();
})();
