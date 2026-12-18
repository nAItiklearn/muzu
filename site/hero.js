(() => {
  const icons=[
    'M4 3h10l6 6v12H4z M14 3v6h6 M8 13h8 M8 17h5',
    'M2 5h20v14H2z M12 5v14 M2 9h20',
    'M2 6h8l2 3h10v11H2z M2 10h20',
    'M3 9V4h5 M16 4h5v5 M21 15v5h-5 M8 20H3v-5 M7 9h10v6H7z',
    'M8 5H4v16h16V5h-4 M8 3h8v5H8z M8 12h8 M8 16h5',
    'M14 2L4 14h7l-1 8 10-13h-7z',
    'M2 12h5l3-8 4 16 3-8h5',
    'M3 7h5m5 0h8M3 17h10m5 0h3 M8 7a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0-5 0 M13 17a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0-5 0'
  ];
  const polar=(r,a)=>[160+r*Math.sin(a*Math.PI/180),160-r*Math.cos(a*Math.PI/180)];
  const slices=document.querySelector('.slices');
  slices.innerHTML=icons.map((icon,i)=>{
    const a=i*45;
    const [x,y]=polar(113,a);
    return '<g><path d="M'+polar(154,a-21.8)+' A154 154 0 0 1 '+polar(154,a+21.8)+' L'+polar(73,a+21)+' A73 73 0 0 0 '+polar(73,a-21)+'Z" fill="url(#porcelain)" stroke="white"/><path transform="translate('+(x-15)+','+(y-15)+') scale(1.25)" d="'+icon+'" fill="none" stroke="#263754" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.7"/></g>';
  }).join('');
  const media=matchMedia('(prefers-reduced-motion: reduce)');
  if (!window.gsap || media.matches) return;
  document.querySelector(".orbit").classList.add("running");
  const tl=gsap.timeline({defaults:{ease:'power3.out'}});
  tl.from('.instrument',{scale:.84,rotate:-14,opacity:0,duration:.86})
    .from('.photo-card',{x:-32,opacity:0,rotate:-19,duration:.6},.22)
    .from('.arrow',{xPercent:150,yPercent:250,opacity:0,duration:.64},.46)
    .to('.arrow',{xPercent:510,yPercent:-176,duration:.95,ease:'power2.inOut'},1.18)
    .to('.photo-card',{xPercent:110,yPercent:-41,scale:.56,rotate:0,duration:.95,ease:'power2.inOut'},'<')
    .to('.photo-card',{opacity:0,scale:.2,duration:.24},1.95)
    .from('.chip',{opacity:0,xPercent:-44,scale:.7,stagger:.08,duration:.44},1.86)
    .to('.arrow',{xPercent:1480,yPercent:-14,duration:.85,ease:'power2.inOut'},2.18)
    .to('.fit',{scale:.92,duration:.14,repeat:1,yoyo:true})
    .to('.chip',{opacity:0,scale:.7,duration:.28},3.44)
    .to('.arrow',{opacity:0,duration:.25},3.45)
    .fromTo('.saved',{opacity:0,y:14},{opacity:1,y:0,duration:.5},3.65)
    .to('.photo-card',{opacity:1,xPercent:0,yPercent:0,scale:1,rotate:-9,duration:.72},3.85);
  const replay=document.querySelector('.hero .replay');
  replay.hidden=false;
  replay.onclick=()=>tl.restart();
  media.addEventListener('change',()=>{
    replay.hidden=media.matches;
    if(media.matches)tl.progress(1);
  });
})();
