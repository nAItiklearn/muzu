(() => {
  const pane = document.getElementById('pane');
  const layouts = document.querySelectorAll('[data-snap]');
  for (const button of layouts) {
    button.onclick = () => {
      const [left, width] = button.dataset.snap.split(',');
      pane.style.left = left + '%';
      pane.style.width = width + '%';
      for (const choice of layouts) choice.setAttribute('aria-pressed', String(choice === button));
    };
  }
  layouts[0].click();

  const box = document.getElementById('snippet');
  const status = document.getElementById('json-result');
  const sample = box.value;
  function report() {
    status.value = new Blob([box.value]).size + ' bytes';
    box.removeAttribute('aria-invalid');
  }
  function convert(indent) {
    try {
      // Keep number tokens intact, including integers beyond JavaScript's safe range.
      JSON.parse(box.value);
      const tokens = box.value.match(/"(?:[^"\\]|\\.)*"|[^\s]/g);
      let text = '', depth = 0;
      const line = () => indent ? '\n' + '  '.repeat(depth) : '';
      tokens.forEach((token, i) => {
        if (token === '{' || token === '[') {
          depth++;
          if (depth > 100) throw new RangeError();
          text += token + (['}',']'].includes(tokens[i+1]) ? '' : line());
        } else if (token === '}' || token === ']') {
          depth--;
          text += (['{','['].includes(tokens[i-1]) ? '' : line()) + token;
        } else if (token === ',') text += ',' + line();
        else text += token === ':' && indent ? ': ' : token;
      });
      if (text.length > box.maxLength) throw new RangeError();
      box.value = text;
      report();
    } catch (error) {
      status.value = error instanceof RangeError ? 'Try a shorter snippet.' : 'Invalid JSON. Check commas and quotes.';
      box.setAttribute('aria-invalid','true');
    }
  }
  document.getElementById('pretty').onclick = () => convert(true);
  document.getElementById('compact').onclick = () => convert(false);
  document.getElementById('original').onclick = () => { box.value = sample; report(); };
  box.oninput = report;
  report();
})();
