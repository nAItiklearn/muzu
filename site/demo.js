(() => {
  const find = selector => document.querySelector(selector);
  const selectors = [...document.querySelectorAll('[data-scene]')];
  const play = find('#play');
  const reduced = matchMedia('(prefers-reduced-motion: reduce)');
  const scenes = [
    ['Drop a photo on Muzu and choose a size limit. The original stays in place.', 'JPEG copy', 'Fit JPEG to KB', 'Resize width', 'Saved a copy under 100 KB'],
    ['Open the wheel over Explorer. Choose Windows, then Left half to make room for notes.', 'Center', 'Left half', 'Right half', 'Explorer moved to the left'],
    ['Choose Capture, then Read text. Drag across the words to copy them to the clipboard.', 'Save region', 'Read text · OCR', 'Pick color', 'Copied “Meet at the lake”']
  ];
  let current = 0;
  let timeline;
  const desk = find('.desk');
  const pointer = find('.pointer');
  function point(x,y) {
    return {x:()=>desk.clientWidth*x/100,y:()=>desk.clientWidth*y/100};
  }
  function reset(index, start) {
    current = index;
    const [text,above,active,below,notice] = scenes[index];
    selectors.forEach((button,i)=>button.setAttribute('aria-pressed',String(index===i)));
    find('#sceneText').textContent = text;
    find('.actionlist strong').textContent = active;
    find('.actionlist span').textContent = above;
    find('.actionlist span:last-child').textContent = below;
    find('.toast').textContent = notice;
    if (!window.gsap) { play.hidden = true; return; }
    timeline?.kill();
    const gs = window.gsap; gs.set('.actionlist span',{autoAlpha:1});
    gs.set('.ghost,.toast,.mask,.result,.note,.actionlist,.demo-wheel,.pointer',{autoAlpha:0,scale:1,x:0,y:0});
    gs.set('.explorer',{xPercent:0,scale:1,transformOrigin:'left center'});
    gs.set('.mask',{transformOrigin:'top left'});
    gs.set(pointer,{autoAlpha:1,...point(47,42)});
    if (index===0) gs.set('.demo-wheel',{autoAlpha:1});
    if (index===2) gs.set('.note',{autoAlpha:1});
    const tl = timeline = gs.timeline({
      paused:true,defaults:{duration:.65,ease:'power2.inOut'},
      onComplete:()=>{play.textContent='Replay';}
    });
    if (index===0) {
      tl.to(pointer,{...point(31,32)},.35)
        .set('.ghost',{autoAlpha:1})
        .to('.ghost',{...point(49,-6),duration:1.05})
        .to(pointer,{...point(80,26),duration:1.05},'<')
        .to('.ghost',{autoAlpha:0,scale:.6,duration:.22});
    } else {
      tl.to('.demo-wheel',{scale:1,autoAlpha:1,duration:.42},.3)
        .to(pointer,{...point(index===1?85:85,index===1?21:33)});
    }
    tl.to('.demo-wheel',{autoAlpha:0,scale:.95,duration:.23})
      .fromTo('.actionlist',{scale:.95},{autoAlpha:1,scale:1,duration:.28})
      .to(pointer,{...point(80,25)},'<')
      .to('.actionlist',{autoAlpha:0,duration:.24},'+=.65');
    if (index===0) {
      tl.set('.actionlist strong',{textContent:'100 KB'})
        .set('.actionlist span',{autoAlpha:0})
        .to('.actionlist',{autoAlpha:1,duration:.24})
        .to('.actionlist',{autoAlpha:0,duration:.23},'+=.68')
        .fromTo('.result',{scale:.85},{autoAlpha:1,scale:1,duration:.45});
    } else if (index===1) {
      tl.to('.explorer',{scale:.76,xPercent:-9})
        .fromTo('.note',{xPercent:10},{autoAlpha:1,xPercent:0},'<');
    } else {
      tl.to(pointer,{...point(54,17.3)})
        .fromTo('.mask',{autoAlpha:1,scaleX:0,scaleY:0},{scaleX:1,scaleY:1,duration:.88})
        .to(pointer,{...point(85,27.1),duration:.88},'<');
    }
    tl.to(pointer,{autoAlpha:0,duration:.2})
      .fromTo('.toast',{y:12},{autoAlpha:1,y:0,duration:.45});
    play.textContent = 'Play demo';
    if (reduced.matches) {
      tl.progress(1);
      play.hidden = true;
    } else {
      play.hidden = false;
      if (start) { tl.play(); play.textContent = 'Pause'; }
    }
  }
  selectors.forEach((button,i)=>button.onclick=()=>reset(i,true));
  play.onclick = () => {
    if (timeline.isActive()) { timeline.pause(); play.textContent='Resume'; }
    else if (timeline.progress()===1) reset(current,true);
    else { timeline.play(); play.textContent='Pause'; }
  };
  reset(0,false);
  const observer = new IntersectionObserver(entries=>{
    if (entries[0].isIntersecting && timeline?.progress()===0 && !reduced.matches) {
      timeline.play(); play.textContent='Pause';observer.disconnect();
    }
  },{threshold:.45});
  observer.observe(desk);
  reduced.addEventListener('change',()=>reset(current,false));
  let w=desk.clientWidth;
  new ResizeObserver(()=>{
    if (w!==desk.clientWidth) { w=desk.clientWidth;reset(current,false); }
  }).observe(desk);
})();

