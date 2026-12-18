(() => {
  const get = id => document.getElementById('pdf-' + id);
  const strip = document.querySelector('.pdf-pages');
  const number = get('number');
  const names = ['Lake', 'Forest', 'Trail'];
  let pages = [...names], selected = names[1];

  function render() {
    const old = new Map([...strip.children].map(page => [page.dataset.name, page.getBoundingClientRect().left]));
    const index = pages.indexOf(selected);
    strip.replaceChildren(...pages.map((name, i) => {
      const page = document.createElement('button');
      page.type = 'button';
      page.dataset.name = name;
      page.setAttribute('aria-pressed', String(name === selected));
      page.setAttribute('aria-label', name + ', position ' + (i + 1) + ' of ' + pages.length);
      page.innerHTML = '<b>' + name + '</b><img alt="" src="' + name.toLowerCase() + '.jpg"><span></span><strong>' + (number.checked ? i+1 : '') + '</strong>';
      page.onclick = () => {
        selected = name;
        render();
        strip.children[i].focus({preventScroll:true});
      };
      return page;
    }));
    if (!matchMedia('(prefers-reduced-motion: reduce)').matches) {
      for (const page of strip.children) {
        const from = old.get(page.dataset.name);
        if (from === undefined) continue;
        const delta = from - page.getBoundingClientRect().left;
        if (delta) page.animate([{transform:'translateX(' + delta + 'px)'},{transform:'translateX(0)'}],
          {duration:260, easing:'ease-out'});
      }
    }
    get('left').disabled = index === 0;
    get('right').disabled = index === pages.length - 1;
    get('remove').disabled = pages.length === 1;
    get('state').textContent = selected + ' selected · ' + (index+1) + ' of ' + pages.length +
      (number.checked ? ' · Numbered' : '');
  }

  function move(direction) {
    const i = pages.indexOf(selected);
    [pages[i], pages[i+direction]] = [pages[i+direction], pages[i]];
    render();
    if (i+direction === 0 || i+direction === pages.length-1) get(direction < 0 ? 'right' : 'left').focus({preventScroll:true});
  }
  get('left').onclick = () => move(-1);
  get('right').onclick = () => move(1);
  get('remove').onclick = () => {
    const i = pages.indexOf(selected);
    pages.splice(i,1);
    selected = pages[Math.min(i, pages.length-1)];
    render();
    if (pages.length === 1) get('reset').focus({preventScroll:true});
  };
  get('reset').onclick = () => {
    pages = [...names];
    selected = names[1];
    number.checked = false;
    render();
  };
  number.onchange = render;
  render();
})();
