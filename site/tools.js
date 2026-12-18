(() => {
  const get = id => document.getElementById(id);
  const category = get('category'), query = get('query');
  if (category) {
  let entries = [], all = false;
  const system = /Windows colors|History •|History settings|Calculator|Timers|Sound mixer|Folder Options|Paint|Storage and|Uninstall apps|Store updates|Recycle Bin|terminal in folder|Desktop folder|Show file in Explorer/i;
  function render() {
    const term = query.value.toLowerCase().trim();
    const matches = entries.filter(({group,label,type}) =>
      (!category.value || category.value === group) &&
      [group,label,type,group === 'Windows' ? 'snap' : ''].join(' ').toLowerCase().includes(term));
    const rows = matches.slice(0,all ? matches.length : 9).map(({label,group,type}) => {
      const row = document.createElement('li'), name = document.createElement('b'), tag = document.createElement('small');
      name.textContent = label;
      tag.textContent = group + '  ·  ' + type;
      row.append(name,tag);
      return row;
    });
    get('actions').replaceChildren(...rows);
    get('total').textContent = matches.length ? rows.length+' of '+matches.length+' entries' : 'No results. Try JPEG, window or ZIP.';
    get('more').hidden = matches.length <= 9;
    get('more').textContent = all ? 'Show fewer' : 'Show all '+matches.length+' entries';
  }
  fetch('actions.json').then(r=>r.json()).then(data=>{
    for (const [group,labels] of Object.entries(data)) {
      category.add(new Option(group,group));
      labels.forEach(label=>entries.push({group,label,type:group==='Settings'?'Setting':system.test(label)?'Windows shortcut':group==='Files'&&labels.slice(labels.indexOf('WebP image'),labels.indexOf('Trim audio')+1).includes(label)?'FFmpeg':'Muzu'}));
    }
    get('count').textContent=entries.length;
    render();
  }).catch(()=>get('total').textContent='Could not load the directory. Reload this page.');
  category.onchange=query.oninput=()=>{all=false;render()};
  get('clear').onclick=()=>{category.value=query.value='';all=false;render();query.focus()};
  get('more').onclick=()=>{all=!all;render();if(!all)get('catalog').scrollIntoView()};
  }
  if (!get("ink")) return;
  const boxes = [...document.querySelectorAll('.duplicates input')];
  boxes.forEach(box=>box.onchange=()=>{
    const n=boxes.filter(b=>b.checked).length;
    get('space').textContent=n*12+' MB selected';
    boxes.forEach(b=>b.disabled=!b.checked&&n===2);
  });
  const pad=get('ink'), pen=pad.getContext('2d'), strokes=[];
  let active=null;
  function redraw(){
    pen.clearRect(0,0,pad.width,pad.height);
    pen.strokeStyle='#2754bc';pen.lineWidth=5;pen.lineJoin=pen.lineCap='round';
    for(const stroke of strokes){
      pen.beginPath();
      stroke.forEach(([x,y])=>pen.lineTo(x,y));
      pen.stroke();
    }
    get('undoInk').disabled=!strokes.length;
  }
  function point(e){
    const r=pad.getBoundingClientRect();
    return [(e.clientX-r.left)*pad.width/r.width,(e.clientY-r.top)*pad.height/r.height];
  }
  pad.onpointerdown=e=>{
    if(active!==null)return;
    active=e.pointerId;pad.setPointerCapture(active);strokes.push([point(e)]);
  };
  pad.onpointermove=e=>{if(active===e.pointerId){strokes.at(-1).push(point(e));redraw()}};
  pad.onlostpointercapture=e=>{if(e.pointerId===active)active=null};
  get('undoInk').onclick=()=>{if(active===null){strokes.pop();redraw()}};
  get('drawInk').onclick=()=>{
    if(active!==null)return;
    strokes.push([[45,126],[100,25],[108,110],[163,35],[145,125],[234,79],[206,112],[325,70],[248,128],[490,101]]);
    redraw();
  };
  redraw();
})();