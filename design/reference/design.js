
const data={} /* embedded images omitted */, $=s=>document.querySelector(s), $$=s=>Array.from(document.querySelectorAll(s)), el=id=>document.getElementById(id)
const W=window,D=document,clamp=(x,a=0,b=1)=>Math.max(a,Math.min(x,b)),mix=(a,b,t)=>a+(b-a)*t,ease=t=>t*t*(3-2*t),soft=matchMedia('(prefers-reduced-motion: reduce)').matches

const paths={
win:'M3 3h8v8H3zM13 3h8v8h-8zM3 13h8v8H3zM13 13h8v8h-8z',
wifi:'M2 8q10-8 20 0M5 12q7-6 14 0m-11 4q4-4 8 0m-4 4h.1',
bt:'M5 6l13 11-6 5V2l6 5L5 18',pods:'M9 8C0 10 1 1 7 3q4 1 3 6v10q-2 3-3 0V9M15 8c9 2 8-7 2-5q-4 1-3 6v10q2 3 3 0V9',
music:'M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0M10 9l5 3-5 3z',
cc:'M6 3h12a4 4 0 0 1 0 8H6a4 4 0 0 1 0-8M6 14h12a3.5 3.5 0 0 1 0 7H6a3.5 3.5 0 0 1 0-7M7 6v2m10 9v1',
spot:'M17 10a7 7 0 1 1-14 0 7 7 0 0 1 14 0m-2 5 6 6',
sun:'M17 12a5 5 0 1 1-10 0 5 5 0 1 1 10 0M12 1v2m0 18v2M1 12h2m18 0h2M4 4l2 2m12 12 2 2M4 20l2-2M18 6l2-2',
moon:'M21 14A9 9 0 0 1 10 3a9 9 0 1 0 11 11Z',
sound:'M3 9h4l5-5v16l-5-5H3zM16 8q4 4 0 8M19 5q7 7 0 14',
screen:'M2 4h20v13H2zM9 21h6m-3 0v-4',dark:'M21 12A9 9 0 1 1 3 12a9 9 0 1 1 18 0M12 3v18',
share:'M3 10a9 9 0 0 1 18 0M6 12a6 6 0 0 1 12 0M9 13a3 3 0 0 1 6 0M7 21l5-6 5 6z',
next:'M2 6l9 6-9 6zM11 6l10 6-10 6z',prev:'M22 6l-9 6 9 6zM13 6L3 12l10 6z',play:'M6 4l13 8-13 8z',pause:'M6 4h4v16H6zM14 4h4v16h-4z',expand:'M8 10l4 4 4-4',
town:'M2 20L11 5l5 9 3-5 4 11zM3 6h2M4 5v2',bolt:'M14 2L4 14h7l-1 8 10-13h-7z',
settings:'M16 12a4 4 0 1 1-8 0 4 4 0 1 1 8 0M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0M12 1v2m0 18v2M1 12h2m18 0h2M4 4l2 2m12 12 2 2M4 20l2-2M18 6l2-2'
}
function ico(n){return '<svg aria-hidden=true viewBox="0 0 24 24" fill="'+(n==='win'?'currentColor':'none')+'" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="'+(n==='win'?0:1.85)+'"><path d="'+paths[n]+'"/></svg>'}
const names=['File Explorer','Microsoft Edge','Google Chrome','Visual Studio Code','Spotify','Discord','Notepad','PowerShell','Breakwater','Settings','Recycle Bin']
const icons=data.icons.concat(data.boat)
function icon(i){
if(i<9)return '<img draggable=false alt="" src="'+icons[i]+'">'
return '<svg viewBox="0 0 48 48"><defs><linearGradient id="grey'+i+'" x2="0" y2="100%"><stop stop-color="#fdfdfd"/><stop offset="1" stop-color="#8e919b"/></linearGradient></defs><g fill="url(#grey'+i+')">'+(i===9?'<rect x="2" y="2" width="44" height="44" rx="11"/><circle cx="24" cy="24" r="18" fill="#404046"/><g stroke="#ccc" stroke-width="6" stroke-dasharray="2 3" fill="none"><circle cx="24" cy="24" r="13.55"/></g><circle cx="24" cy="24" r="10"/><circle cx="24" cy="24" r="6" fill="#393943"/>':'<path d="M6 7h36l-4 35q-14 6-28 0Z"/><ellipse cx="24" cy="7" rx="18" ry="4" fill="#f4f6fa"/><ellipse cx="24" cy="7" rx="15" ry="2.7" fill="#838792"/><text x="14" y="34" font-size="19" fill="#4279bc">♻</text>')+'</g></svg>'
}
const action=(a,title,txt=ico(a),cls='')=>'<button data-go="'+a+'" title="'+title+'" class="'+cls+'">'+txt+'</button>'
$('nav').innerHTML=action('menu','Start',ico('win'))+action('about','Open the glass test window','<b>Breakwater</b>')+action('spaces','Workspaces and history · W','Spaces','opt')+action('town','Switch wallpaper','Pebblewick','mini')+action('bolt','Toggle Volt','Volt','mini')+action('finish','Glass finishes','Finish','opt')+action('tour','Play the motion tour · T','Play tour')+'<i></i>'+action('bt','Bluetooth',ico('bt'),'opt')+action('pods','Audio devices')+action('music','Now Playing',ico('music'),'mini')+action('hub','Windows settings',ico('win'),'opt')+action('spot','Spotlight · Ctrl K')+action('cc','Control Center')+'<button id=clock data-go=agenda title=Calendar></button>'
function tick(){let d=new Date;el('clock').textContent=d.toLocaleDateString('en-GB',{weekday:'short',day:'numeric',month:'short'})+'  '+d.toLocaleTimeString('en-GB',{hour:'2-digit',minute:'2-digit'})}tick();setInterval(tick,5000)
let w,h,u,dx,dh,maskw,target=-1,shown=-1,lastHot=0,zoom=1,mag=.69,light=false,scene=0,pet=false,focus=false,playing=false,track=0,progress=.42,active='',moving=null,touring=false,win=-1,collapsed=false,full=false,wx,wy,ww,wh
const dock=el('dock'),bed=el('bed'),tag=el('tag'),town=el('town'),volt=el('volt'),cc=el('cc'),spot=el('spot'),query=el('query')
function wallpaper(){
const c=el('silk'),s=c.getContext('2d'),k=Math.min(2.5,Math.max(1.5,devicePixelRatio),4608/w);c.width=w*k;c.height=h*k
s.scale(c.width/1600,c.height/900)
s.fillStyle='#020204';s.fillRect(0,0,1600,900)
s.lineCap='round';s.lineJoin='round'
function ridge(d,lum=1){
let path=new Path2D(d)
for(let i=180;i>=0;i-=1.5){
let t=i/180,tone=Math.round(lum*(117*Math.pow(1-t,2.4)+19*Math.exp(-Math.pow((t-.08)/.23,2))))
s.lineWidth=146+i*2;s.strokeStyle='rgb('+tone+','+(tone+Math.round(tone*.012))+','+(2+Math.round(tone*1.10))+')';s.stroke(path)
}
s.lineWidth=146.6;s.strokeStyle='#aaaab2';s.stroke(path)
let grad=s.createLinearGradient(0,0,1600,900)
grad.addColorStop(0,'#17171c');grad.addColorStop(.23,'#050507');grad.addColorStop(.6,'#101014');grad.addColorStop(.94,'#050507')
s.lineWidth=145;s.strokeStyle=grad;s.stroke(path)
}
ridge('M-120 900V700Q-120 250 315 250H976',.65)
ridge('M-140 220H980 M181 1020V710Q181 455 458 455H984 M562 1000V936Q562 661 788 661H956',.96)
ridge('M1360 1060V222 M1360 222V440Q1360 685 1620 685H1760',.89)
}
function lens(){
let c=D.createElement('canvas'),s=c.getContext('2d'),a=c.width=maskw,b=c.height=dh,r=b*.32,img=s.createImageData(a,b)
for(let y=0;y<b;y++)for(let x=0;x<a;x++){
let X=x+.5-a/2,Y=y+.5-b/2,q=Math.abs(X)-a/2+r,p=Math.abs(Y)-b/2+r,n=Math.max(q,0),m=Math.max(p,0),l=Math.hypot(n,m),v=r-l-Math.min(Math.max(q,p),0),f=112*Math.pow(clamp(1-v/11),2),j=(y*a+x)*4
img.data[j]=128-Math.sign(X)*f*n/(l||1);img.data[j+1]=128-Math.sign(Y)*f*m/(l||1);img.data[j+3]=255
}
s.putImageData(img,0,0);el('map').setAttribute('href',c.toDataURL())
if(/Chrome|Edg/.test(navigator.userAgent))bed.style.backdropFilter='url(#lens) blur(1.65px) saturate(1.2)'
}
let tray=0,trayGoal=0,extra=0,detached=false,playerVisible=false,barLeft=0,barWidth=0,ambient=0,styleIndex=0,newDrag=null,volumeIndex=-1;const running=new Set([0,3,4,8])
const apps=names.map((n,i)=>{
let b=D.createElement('button'),dot=D.createElement('i');b.className='app';dot.className='dot';b.innerHTML=icon(i);b.ariaLabel=n;b.onclick=()=>launch(i);dock.append(b,dot)
return {b,dot,x:0,y:0,v:0,s:1}
})
let px=-500,py=-500,prev=0,spread=0,vel=0,axis=0,dirty=true
function size(){
w=Math.max(innerWidth,1);h=Math.max(innerHeight,1);u=Math.round(Math.min(54*zoom,w/17.9,Math.max(36,Math.min(w*.033,h*.056))*zoom)*devicePixelRatio)/devicePixelRatio;dx=u*1.26;dh=Math.round(u+21);maskw=Math.round(11*dx+u*.8);bed.style.height=dh+'px';bed.style.borderRadius=dh*.325+'px';el('split').style.height=u+'px'
apps.forEach(o=>{o.b.style.width=o.b.style.height=(2*u)+'px'})
lens();setFinish(styleIndex);dirty=true
}
function follow(x,y){px=x;py=y;dirty=true}
function magnify(dt,t){
if(!dirty)return
let center=w/2-extra/2,reach=Math.abs(px-center)<maskw/2+spread*dx*1.05,goal=reach&&!moving&&!active&&!newDrag&&py>=h-dh-9-(spread*1.04*u)&&py<=h?1:0
if(!spread)axis=px
let f=1-Math.exp(-dt*49)
axis+=((goal?px:axis)-axis)*f
let rate=goal?32:25,err=spread-goal,delta=(vel+rate*err)*dt,k=Math.exp(-rate*dt)
spread=goal+(err+delta)*k;vel=(vel-rate*delta)*k
if(Math.abs(spread-goal)<.0005&&Math.abs(vel)<.02){spread=goal;vel=0}
if(soft)spread=goal
let total=u*.57,hot=-1,best=1e6
// Invert the expanded row to keep the highest icon under the pointer.
let pivot=clamp((axis-center)/dx+5,0,10)
function arrange(c){
total=u*.36
apps.forEach((o,i)=>{
let weight=.5+.5*Math.cos(Math.PI*clamp(Math.abs(i-c)/2.22))
o.s=1+mag*weight*spread
if(i===10)total+=u*.34
o.x=total+o.s*u/2;total+=u*(o.s+.26)
})
total+=u*.10
}
for(let j=0;j<4;j++){
arrange(pivot);let a=Math.min(9,Math.floor(pivot)),b=mix(apps[a].x,apps[a+1].x,pivot-a)
pivot=clamp(pivot+(axis-center+total/2-b)/dx*.68,0,10)
}
let off=(w-total-extra)/2;barLeft=off;barWidth=total+extra;bed.style.width=barWidth+'px';positionMedia()
apps.forEach((o,i)=>{
o.x+=off;if(spread===0)o.x=Math.round((o.x-u/2)*devicePixelRatio)/devicePixelRatio+u/2;o.y=h-18-(o.s-1)*u*.15
o.b.style.transform='translate3d('+(o.x-u)+'px,'+(o.y-h+18)+'px,0) scale('+(o.s/2)+')'
o.dot.style.transform='translateX('+(o.x-2)+'px)';o.dot.style.opacity=points&&running.has(i)?1:0
if(i===10)el('split').style.transform='translateX('+(o.x-o.s*u/2-.30*u)+'px)'
let d=Math.abs(o.x-px);if(goal&&d<best){hot=i;best=d}
})
renderEdge(pivot);if(hot!==target){lastHot=t;target=hot;if(hot<0)shown=-1}
if(volumeIndex>=0){tag.style.opacity=0;return}
if(hot>=0&&(shown>=0||t-lastHot>150)){
let o=apps[hot];if(shown!==hot){shown=hot;tag.textContent=names[hot]}
tag.style.transform='translate3d('+o.x+'px,'+(o.y-h-u*o.s-(contour?22:12))+'px,0) translateX(-50%)';tag.style.opacity=1
}else tag.style.opacity=0
dirty=spread!==goal||(goal&&Math.abs(px-axis)>.05)||shown!==target
}

const menu=el('menu'),pods=el('pods')
function openPanel(id='',big=false){
if(active)el(active).classList.remove('open');if(active==='pods'&&id!=='pods')el('reel').pause();if(id!=='fan'&&el('bridge'))el('bridge').classList.remove('drop')
active=id;dirty=true
$$('nav button').forEach(b=>b.classList.toggle('lit',b.dataset.go===id))
if(!id)return
if(id==='menu')renderStart()
if(id==='finish')renderFinish()
if(id==='cc')cc.classList.toggle('big',big)
if(id==='pods')paintDevice();if(id==='hub')hubPaint();if(id==='spaces')spacePaint();if(id==='agenda')agendaPaint();
el(id).classList.add('open')
if(id==='spot'){query.value='';filter='All';results();query.focus({preventScroll:true});requestAnimationFrame(()=>{if(active==='spot')query.focus({preventScroll:true})})}
}
function wide(a,b,c){return '<button id="'+a+'" class="glass tile wide '+(a==='moon'?'':'on')+'"><span class=round>'+ico(a)+'</span><span>'+b+'<small>'+c+'</small></span></button>'}
function range(n,v,title){return '<input aria-label="'+title+'" type=range id="'+n+'" min=0 max=100 value="'+v+'" style="--v:'+v+'%">'}
function slider(n,b,v){return '<div class="glass tile slider">'+b+'<div>'+ico(n)+range(n+'Bar',v,b)+ico(n==='sun'?n:'pods')+'</div></div>'}
cc.innerHTML=wide('bt','Bluetooth','On')+wide('share','Sharing','Contacts')+'<div id=player class="glass tile"><div class=cover></div><div class=label></div><button id=expand aria-label="Expand player">'+ico('expand')+'</button><div id=pos><i></i></div><div class=controls>'+['prev','play','next'].map(n=>'<button id="'+n+'" aria-label="'+n+'">'+ico(n)+'</button>').join('')+'</div></div>'+['dark','sun','screen','wifi','town','bolt'].map(n=>'<button class="glass tile '+(n==='wifi'?'on':'')+'" data-mode="'+n+'" aria-label="'+({town:'Pebblewick',bolt:'Volt',sun:'Day or night',screen:'Desktop and Dock',dark:'Silk wallpaper',wifi:'Wi-Fi'})[n]+'">'+ico(n)+'</button>').join('')+wide('moon','Focus','Off')+slider('sun','Display',80)+slider('sound','Sound',62)
let songs=['Low Tide','Afterglow','Cold Front']
function media(){setMusic();el('play').innerHTML=ico(playing?'pause':'play');$('#pos i').style.width=progress*100+'%'}
cc.onclick=e=>{
let b=e.target.closest('button'),k=b?.id
if(!b&&e.target.closest('#player')||k==='expand'){cc.classList.toggle('big');return}
if(!b)return
if(k==='play'){playing=!playing;if(playing)playerVisible=true;media();react('music',2400)}
if(k==='next'||k==='prev'){track=(track+(k==='next'?1:2))%3;progress=0;media()}
if(k==='bt'||k==='share'||b.dataset.mode==='wifi'){openPanel('hub');return}
if(['moon'].includes(k)){
let on=b.classList.toggle('on');b.querySelector('small').textContent=on?(k==='share'?'Contacts':'On'):'Off'
if(k==='moon'){toggleFocus(on);openPanel()}
}
let m=b.dataset.mode
if(m==='screen'){launch(9);return}
if(m==='wifi')b.classList.toggle('on')
if(m==='town'||m==='bolt'||m==='dark'||m==='sun')setScene(m==='bolt'?scene:m==='dark'?0:m==='sun'?(scene===1?2:1):scene?0:2,m==='bolt'?!pet:m==='dark'?false:true)
}
function setScene(n,v){if(v&&!pet){voltFree=false;placeCompanion()}
for(let [key,on] of [['scenery',!!n],['companion',v]]){let b=el(key);if(b){b.classList.toggle('on',on);b.setAttribute('aria-checked',on)}}
scene=n;pet=v;town.style.opacity=n?1:0
if(n)town.style.backgroundImage='url("'+data[n===1?'day':'night']+'")'
volt.hidden=!pet;react('stretch',1100)
$$('[data-mode]').forEach(b=>{let m=b.dataset.mode;if(m!=='wifi')b.classList.toggle('on',!!({town:n,bolt:v,sun:n===1,dark:!n})[m])})
}
D.oninput=e=>{
let b=e.target;if(b.type!=='range')return
let n=+b.value;b.style.setProperty('--v',n+'%')
if(b.id==='sunBar')el('fade').style.opacity=clamp((80-n)/130)
if(b.id==='scaleBar'){zoom=.64+n*.0072;size()}
if(b.id==='magBar'){mag=n/100;dirty=true}
}
let filter='All',matches=[],choice=0
el('search').insertAdjacentHTML('afterbegin',ico('spot'))
const things=names.map((n,i)=>[n,'Apps',()=>launch(i),i]).concat([['Desktop & Dock','Settings',()=>launch(9),9],['Pebblewick','Desktop',()=>setScene(2,true),'town'],['Volt','Desktop',()=>setScene(scene,!pet),'bolt'],['Audio devices · AirPods','Devices',()=>openPanel('pods'),'pods'],['Control Center','Settings',()=>openPanel('cc'),'cc'],['Silk','Desktop',()=>setScene(0,false),'dark']])
function results(){
let q=query.value.toLowerCase().trim();if(q==='réglages'||q==='reglages')q='settings'
choice=0;matches=q?things.filter(([n,g])=>(filter==='All'||g===filter)&&(n+' '+g).toLowerCase().includes(q)).slice(0,5):[]
let command=interpret(q);if(command&&filter==='All')matches.unshift(command);matches=matches.slice(0,5);let list=el('list')
if(!q){list.style.height='0';return}
list.innerHTML='<div><div class=filters>'+['All','Apps','Desktop','Settings','Devices'].map(g=>'<button class="'+(g===filter?'sel':'')+'">'+g+'</button>').join('')+'</div>'+(matches.map(([n,g,fn,i],j)=>'<button class="result '+(j?'':'sel')+'">'+(typeof i==='number'?icon(i):ico(i))+n+'<small>'+g+'</small></button>').join('')||'<div class=row>No results</div>')+'</div>'
list.style.height=list.firstChild.offsetHeight+'px'
$$('.filters button').forEach(b=>b.onclick=()=>{filter=b.textContent;results();query.focus()})
$$('.result').forEach((b,j)=>{b.onpointerenter=()=>choose(j);b.onclick=()=>accept(j)})
}
function choose(i){choice=i;$$('.result').forEach((b,j)=>b.classList.toggle('sel',i===j))}
function accept(i){let a=matches[i];if(a){openPanel();a[2]()}}
query.oninput=results

let a=$('main'),memorize={},bounce=true,genie=true,points=true
function switcher(id,on,name){return '<button id="'+id+'" role=switch aria-label="'+name+'" class="switch '+(on?'on':'')+'" aria-checked="'+on+'"></button>'}
function settings(){
let row=(n,k,on)=>'<div class=row>'+n+switcher(k,on,n)+'</div>'
return '<div class=inside><div class=side>'+action('about','About',ico('win')+'Breakwater')+action('settings','Dock',ico('screen')+'Desktop & Dock','sel')+action('town','Wallpaper',ico('town')+'Pebblewick')+action('bolt','Companion',ico('bolt')+'Volt')+action('pods','Devices',ico('pods')+'Devices')+'</div><div class=settings><h3>Dock</h3><div class=section><div class=row>Size'+range('scaleBar',Math.round((zoom-.64)/.0072),'Dock size')+'</div><div class=row>Magnification'+range('magBar',mag*100,'Magnification')+'</div></div><div class=section>'+row('Genie effect','genie',genie)+row('Animate opening apps','bounce',bounce)+row('Show running indicators','points',points)+'</div><h3>Desktop</h3><div class=section>'+row('Pebblewick','scenery',scene>0)+row('Show Volt','companion',pet)+'</div></div></div>'
}
function position(x,y){wx=x;wy=y;if(a.firstChild)a.firstChild.style.transform='translate3d('+x+'px,'+y+'px,0)'}
function resizeWindow(){
let b=a.firstChild
ww=full?w-16:Math.min(w-22,win===9?680:820,w*.78+70)
wh=full?h-dh-55:Math.min(h-dh-65,win===9?465:ww*.54)
b.style.width=ww+'px';b.style.height=wh+'px'
let hero=b.querySelector('.hero');if(hero)hero.style.fontSize=ww*(win===8?.164:.079)+'px'
position((w-ww)/2,full?36:Math.max(37,(h-wh-dh)/2))
}
function launch(i,force=false){
if(!touring&&!force&&win!==i)rememberState('Before '+names[i]);
if(touring&&!force)return
openPanel()
if(i===4){playerVisible=true;playing=!playing;running.add(4);media();react('music',2500);return}
if(win===i&&!collapsed&&!force){minimize();return}
if(win===i&&collapsed){a.firstChild.style.visibility='';collapsed=false;a.hidden=false;fold(true);return}
let b=D.createElement('article');win=i;collapsed=false;a.hidden=false;full=false
b.innerHTML='<header><div><button aria-label="Close"></button><button aria-label="Minimize"></button><button aria-label="Zoom"></button></div>'+ (i===9?'Desktop & Dock':names[i])+'</header>'+(i===9?settings():'<div class=hero>'+(i===8?'Breakwater':'<div style="text-align:center;letter-spacing:-.045em"><div style="width:1.3em;height:1.3em;margin:auto auto 12px;display:grid;place-items:center">'+icon(i).replace('<img','<img style="width:100%"').replace('<svg','<svg style="width:100%;height:100%"')+'</div>'+names[i]+'</div>')+'</div>')
a.replaceChildren(b);resizeWindow();running.add(i);dirty=true
let [close,min,max]=b.querySelectorAll('header button')
close.onclick=closeWindow;min.onclick=minimize
max.onclick=()=>{full=!full;let old=b.getBoundingClientRect();resizeWindow();if(!soft)b.animate([{transformOrigin:'0 0',transform:'translate('+old.left+'px,'+old.top+'px) scale('+old.width/ww+','+old.height/wh+')'},{transformOrigin:'0 0',transform:b.style.transform}],{duration:350,easing:'cubic-bezier(.2,.86,.22,1)'})}
b.querySelector('header').ondblclick=max.onclick
b.onpointerdown=e=>{if(!e.target.closest('button,input,.inside')&&!touring){moving={x:e.clientX-wx,y:e.clientY-wy};b.setPointerCapture(e.pointerId)}}
b.querySelectorAll('.switch').forEach(v=>v.onclick=()=>{
let on=v.classList.toggle('on');v.setAttribute('aria-checked',on)
if(v.id==='bounce')bounce=on
if(v.id==='points'){points=on;dirty=true}
if(v.id==='genie')genie=on
if(v.id==='scenery')setScene(on?2:0,pet)
if(v.id==='companion')setScene(scene,on)
})
if(!soft){
b.animate([{opacity:0,translate:'0 24px',scale:'.93'},{opacity:1,translate:'0 0',scale:'1'}],{duration:345,easing:'cubic-bezier(.15,.85,.22,1)'})
if(bounce)apps[i].b.animate([{translate:'0 0'},{translate:'0 -15px',offset:.4},{translate:'0 0',offset:.76},{translate:'0 -2px',offset:.88},{translate:'0 0'}],{duration:485,easing:'ease-out'})
}
react('look_up',950)
}
function closeWindow(){
if(win<0)return
running.delete(win);win=-1;dirty=true
let b=a.firstChild
if(!b)return
if(!soft&&!collapsed)b.animate([{opacity:1},{opacity:0,scale:'.96'}],{duration:150,fill:'both'}).onfinish=()=>b.remove()
else b.remove()
}
function minimize(){if(win<0||collapsed)return;fold(false);collapsed=true;a.hidden=true;react('startled',980)}
function fold(reverse){
if(soft)return
const b=a.firstChild,r=b.getBoundingClientRect(),cx=apps[win].x,cy=h-25,n=genie?26:1,band=r.height/n,root=D.createElement('div')
root.className='warp';root.inert=true;root.style.cssText='position:fixed;inset:0;pointer-events:none;overflow:hidden'
function line(y,t){
let phase=genie?ease(clamp((t-.38*(1-y))/.62)):ease(t),p=ease(clamp((t-.095)/.905)),scale=mix(1,26/r.width,phase)
let top=mix(r.top,cy-14,p),bottom=mix(Math.min(h+60,r.bottom),cy+8,p)
if(r.bottom>h+60)bottom+=Math.max(0,r.bottom-h-60)*(1-ease(clamp(t*2.5)))
return [mix(r.left+r.width/2,cx,phase)-r.width*scale/2,mix(top,bottom,y),scale]
}
let last
for(let j=0;j<n;j++){
let s=D.createElement('div'),copy=b.cloneNode(true)
s.style.cssText='position:absolute;left:0;top:0;overflow:hidden;transform-origin:0 0;width:'+r.width+'px;height:'+(band+.65)+'px;will-change:transform'
copy.style.transform='translateY('+(-j*band)+'px)';copy.style.boxShadow='none'
s.append(copy);root.append(s)
let frames=Array.from({length:43},(_,k)=>{
let t=k/42,[x,y,z]=line(j/n,t),[X,Y,Z]=line((j+1)/n,t),g=z/Z
return {transform:'matrix3d('+[z,0,0,0,(X*g-x)/band,(Y*g-y)/band,0,(g-1)/band,0,0,1,0,x,y,0,1].join(',')+')',opacity:clamp((1-t)*8)}
})
last=s.animate(frames,{duration:reverse?392:468,direction:reverse?'reverse':'normal',fill:'both',easing:'cubic-bezier(.36,.03,.37,1)'})
}
D.body.append(root)
if(reverse)b.style.visibility='hidden'
last.onfinish=()=>{root.remove();b.style.visibility=''}
}
let sprite=new Image; sprite.src=data.volt
let pose='idle',until=0,origin=0,vx,vy,frameKey='',vs=110
function react(p,d){pose=p;origin=performance.now();until=origin+d}
function drawVolt(t){
let state=t<until?pose:focus?'sleep':playing?'music':'idle',m=data.atlas[state],i=soft?0:Math.floor((t-origin)*m.fps/1000)%8
if(!sprite.naturalWidth||i<0||frameKey===state+i)return
frameKey=state+i
let s=$('#volt canvas').getContext('2d');s.clearRect(0,0,160,160);s.drawImage(sprite,m.x+i*160,m.y,160,160,0,0,160,160)
}
function putVolt(x,y){vx=clamp(x,0,w-vs);vy=clamp(y,30,h-vs);volt.style.cssText='width:'+vs+'px;height:'+vs+'px;transform:translate3d('+vx+'px,'+vy+'px,0);top:0;left:0'}
volt.onpointerdown=e=>{moving={pet:true,x:e.clientX-vx,y:e.clientY-vy,sx:e.clientX,sy:e.clientY};volt.setPointerCapture(e.pointerId);react('picked_up',10000)}
D.onpointermove=e=>{
if(touring||newDrag)return
follow(e.clientX,e.clientY)
if(moving){
if(moving.pet)putVolt(px-moving.x,py-moving.y)
else position(clamp(px-moving.x,65-ww,w-65),clamp(py-moving.y,30,h-36))
}
}
D.onpointerup=e=>{
if(moving?.pet){voltFree=true;
let i=apps.findIndex(o=>Math.abs(o.x-e.clientX)<dx/2&&e.clientY>h-dh-16)
if(i>=0){putVolt(apps[i].x-vs/2,h-dh-vs+6);react(['treasure','fly','curious','read','music','happy','paw_tap','charge','wing_display','look_up','confused'][i],3800)}
else react('love',1750)
}else if(moving&&wy+wh>h-dh-8){
let y=wy;position(wx,h-dh-15-wh)
if(!soft)a.firstChild.animate([{translate:'0 '+(y-wy)+'px'},{translate:'0 0'}],{duration:425,easing:'cubic-bezier(.19,.9,.23,1)'})
}
moving=null;dirty=true
}
D.onpointercancel=()=>{moving=null;dirty=true}
D.documentElement.onpointerleave=()=>{if(!touring)follow(-100,-100)}
D.onpointerdown=e=>{if(touring){if(!e.target.closest('[data-go=tour]'))stopTour();return}if(!e.target.closest('.pop,nav,#mini,#dock .app'))openPanel()}
D.onclick=e=>{
let key=e.target.closest('[data-go]')?.dataset.go
if(!key)return
if(key==='tour'){tour();return}
if(key==='bt'||key==='wifi'){openPanel('hub');return}
if(key==='settings'||key==='about'){launch(key==='settings'?9:8,true);return}
if(['town','day','night','silk','bolt'].includes(key)){
openPanel();let n=key==='bolt'?scene:key==='silk'?0:key==='town'?(scene?0:2):key==='day'?1:2
setScene(n,key==='bolt'?!pet:!!n);return
}
let id=['wifi','music','bt'].includes(key)?'cc':key

openPanel(active===id&&!(key==='music'&&!cc.classList.contains('big'))?'':id,key==='music')
}
D.onkeydown=e=>{
if(e.key==='Escape'&&session.classList.contains('expanded')){expandSession(false);return}
if(e.key==='Escape'){if(touring)stopTour();else if(active)openPanel();else minimize();return}
if(touring)return
if((e.ctrlKey&&e.key.toLowerCase()==='k')||(e.altKey&&e.code==='Space')){e.preventDefault();openPanel(active==='spot'?'':'spot');return}
if(active==='spot'){
if(e.key==='Enter')accept(choice)
if(e.key.startsWith('Arrow')&&matches.length){e.preventDefault();choose((choice+matches.length+(e.key==='ArrowDown'?1:-1))%matches.length)}
return
}
if(e.ctrlKey||e.altKey||e.metaKey||e.repeat)return;let key=e.key.toLowerCase();if(key==='w'){openPanel(active==='spaces'?'':'spaces');return}if(key==='r'){spaceTab=1;openPanel('spaces');return}if(key==='d'){openPanel('pods');return}if(key==='n'){openPanel('hub');return}if(key==='t')tour();if(key==='g')switchEdge();if(key==='f'){openPanel();toggleFocus(!focus)}
}

const mini=el('mini'),flow=el('flow'),finish=el('finish'),mixer=el('mixer')
const finishes=[
['Silk','#999ba01f','#24242ab8','#bbbbc5','#37373e',1.45],
['Crystal','#bed9ff0c','#29313c96','#e2f6ff','#59829a',.5],
['Obsidian','#0a0b10a6','#13141bd9','#5a5c69','#07080a',7],
['Frost','#d9e8ff42','#4b5566bc','#ffffff','#8295aa',13],
['Lagoon','#05747c61','#102c32c9','#73e3de','#00545d',3],
['Cobalt','#1943a25c','#192740c6','#69bcff','#243396',4],
['Rose','#aa567355','#412633c9','#ffcede','#873855',4],
['Ember','#be52124f','#412920c7','#ffc690','#ac3b0e',3]]
let waves=true,ambience=true
function setFinish(i){
styleIndex=i;let [n,b,s,a,c,blur]=finishes[i];let v=D.body.style
v.setProperty('--mat',b);v.setProperty('--surface',s)
v.setProperty('--hair',i<4?'#ffffff56':a+'99')
bed.style.backdropFilter=(/Chrome|Edg/.test(navigator.userAgent)?'url(#lens) ':'')+'blur('+blur+'px) saturate(1.26)'
if(active==='finish')renderFinish()
}
function renderFinish(){
finish.innerHTML='<div class=heading>Glass finish<small>'+finishes[styleIndex][0]+'</small></div><div class=swatches>'+finishes.map(([n,b,s,a,c],i)=>'<button class="'+(styleIndex===i?'selected':'')+'"><i style="background:radial-gradient(ellipse 85% 138% at 92% 122%,'+a+',transparent 65%),linear-gradient(142deg,'+a+', '+c+' 52%)">'+(i===styleIndex?'✓':'')+'</i>'+n+'</button>').join('')+'</div><hr><div class=row>Album colour'+switcher('colourOn',ambience,'Album colour')+'</div><div class=row>Wave motion'+switcher('waveOn',waves,'Wave motion')+'</div><div class=row>Show mini player'+switcher('miniOn',playerVisible,'Mini player')+'</div>'
$$('.swatches button').forEach((b,i)=>b.onclick=()=>setFinish(i))
el('colourOn').onclick=()=>{ambience=!ambience;renderFinish()}
el('waveOn').onclick=()=>{waves=!waves;renderFinish()}
el('miniOn').onclick=()=>{playerVisible=!playerVisible;if(!playerVisible)attach();media();renderFinish()}
}
let startPage=0,files=[]
paths.tray='M3 8l3-5h12l3 5v12H3zM3 12h5l2 3h4l2-3h5'
paths.file='M5 3h10l4 4v14H5zM14 3v6h5m-10 4h6m-6 4h4'
paths.close='M6 6l12 12m0-12L6 18'
paths.dock='M5 19h14M12 3v12m-5-5 5 5 5-5'
function renderStart(){
let s=['Pinned','File Shelf','Scenes']
menu.innerHTML='<button class=startfind data-go=spot>'+ico('spot')+'Search or type a command <small>Ctrl K</small></button><div class=tabs>'+s.map((n,i)=>'<button class="'+(i===startPage?'sel':'')+'">'+n+(i===1&&files.length?'  ·  '+files.length:'')+'</button>').join('')+'</div><div id=contents7></div><div class=shorts>'+action('cc','Controls',ico('cc')+'Controls')+action('finish','Glass finish',ico('dark')+'Finish')+action('tour','Tour',ico('play')+'Play tour')+'</div>'
$$('.tabs button').forEach((b,i)=>b.onclick=()=>{startPage=i;renderStart()})
let box=el('contents7')
if(startPage===0){
let order=[0,1,2,3,4,5,6,7,8,9],labels=['Explorer','Edge','Chrome','VS Code','Spotify','Discord','Notepad','PowerShell','Breakwater','Settings']
box.innerHTML='<div class=pins7>'+order.map(i=>'<button>'+icon(i)+labels[i]+'</button>').join('')+'<button data-go=town><img src="'+data.town+'">Pebblewick</button><button data-go=pods>'+ico('pods')+'Devices</button></div>'
$$('.pins7 button').slice(0,10).forEach((b,i)=>b.onclick=()=>launch(i))
}else if(startPage===1){
box.innerHTML='<div class=heading>File Shelf<small>Kept for this session</small></div>'
files.forEach(({file,url},i)=>{
let r=D.createElement('div');r.className='shelfitem';r.innerHTML=ico('file')+'<div><a></a><small>'+Math.max(1,Math.round(file.size/1024))+' KB</small></div><button aria-label="Remove from shelf">'+ico('close')+'</button>'
let l=r.querySelector('a');l.textContent=file.name;l.href=url;l.download=file.name
r.querySelector('button').onclick=()=>{URL.revokeObjectURL(url);files.splice(i,1);renderStart()}
box.append(r)
})
box.insertAdjacentHTML('beforeend','<button id=addFiles>'+ico('tray')+'Drop files here or choose files</button><input type=file id=picked multiple hidden>')
el('addFiles').onclick=()=>el('picked').click();el('picked').onchange=e=>collect(e.target.files)
}else{
for(let [i,n] of ['Silk','Pebblewick Day','Pebblewick Night'].entries()){
let b=D.createElement('button');b.className='scene7';b.textContent=n+(scene===i?'   ✓':'');b.style.backgroundImage=i?'linear-gradient(90deg,#0009,transparent),url("'+data[i===1?'day':'night']+'")':'linear-gradient(115deg,#141418,#454657 30%,#141418 31%,#141418 76%,#8d8e97 77%,#24252d)'
b.onclick=()=>{setScene(i,!!i);renderStart()};box.append(b)
}
box.insertAdjacentHTML('beforeend','<div class=row>Volt'+switcher('showV',pet,'Show Volt')+'</div>');el('showV').onclick=()=>{setScene(scene,!pet);renderStart()}
}
}
function collect(items){react('treasure',1700);for(let file of items)if(!files.some(x=>x.file.name===file.name&&x.file.size===file.size))files.push({file,url:URL.createObjectURL(file)});startPage=1;openPanel('menu')}
let fileTime
D.ondragover=e=>{if(e.dataTransfer.types.includes('Files')){e.preventDefault();el('draghint').style.opacity=1;clearTimeout(fileTime);fileTime=setTimeout(()=>el('draghint').style.opacity=0,350)}}
D.ondrop=e=>{e.preventDefault();el('draghint').style.opacity=0;if(e.dataTransfer.files.length)collect(e.dataTransfer.files)}
function interpret(q){
if(!q)return
if(/^(windows|native|mixer|wifi|wi-fi|bluetooth|audio|sound)$/.test(q))return ['Open Windows controls','Settings',()=>openPanel('hub'),'win'];if(/workspace|rewind/.test(q))return ['Workspaces','Desktop',()=>openPanel('spaces'),'screen'];
let f=finishes.findIndex(([name])=>new RegExp('\\b'+name.toLowerCase()+'\\b').test(q))
if(f>=0)return ['Use '+finishes[f][0]+' glass','Finish',()=>setFinish(f),'dark']
if(/shelf/.test(q))return ['Open File Shelf','Start',()=>{startPage=1;openPanel('menu')},'tray']
if(/hide volt|show volt/.test(q))return [q.includes('hide')?'Hide Volt':'Show Volt','Companion',()=>setScene(scene,!q.includes('hide')),'bolt']
if(/night|daylight|sunrise/.test(q))return ['Pebblewick '+(q.includes('night')?'Night':'Day'),'Scene',()=>setScene(q.includes('night')?2:1,true),'town']
if(/play|pause|music/.test(q))return [q.includes('pause')?'Pause player':'Play music preview','Media',()=>{playing=!q.includes('pause');playerVisible=true;media()},'music']
}
const tones=[['#144e93','#3caec9','#9fe8ff'],['#c74739','#ff8c39','#ffe4a1'],['#462276','#ab79f1','#cde6ff']]
function art(i){
let c=D.createElement('canvas');c.width=c.height=240;let s=c.getContext('2d'),[base,lit,pale]=tones[i]
let g=s.createLinearGradient(0,0,32,200);g.addColorStop(0,'#110e22');g.addColorStop(.47,lit);g.addColorStop(.7,pale);g.addColorStop(1,base);s.fillStyle=g;s.fillRect(0,0,240,240)
s.shadowBlur=27;s.shadowColor=pale;s.fillStyle='#fff1d1';s.beginPath();s.arc(146-i*27,111,33+i*4,0,Math.PI*2);s.fill();s.shadowBlur=0
for(let j=0;j<9;j++){
s.fillStyle=j<3?base:'#050923';s.globalAlpha=.31+j*.073;s.beginPath()
for(let x=0;x<=240;x+=2){let y=125+j*11+16*Math.sin(x/49+j*.58+i)+8*Math.sin(x/24+i*j)+2*Math.cos(x*.36);s.lineTo(x,y)}
s.lineTo(240,240);s.lineTo(0,240);s.fill()
}
s.globalAlpha=.38;s.strokeStyle=pale
for(let i=0;i<15;i++){s.beginPath();s.moveTo(122+i*2,151+6*i);s.lineTo(160-i,151+6*i);s.stroke()}
return 'url('+c.toDataURL()+')'
}
const artworks=tones.map((a,i)=>art(i))
el('transport').innerHTML=['prev','play','next'].map(n=>'<button aria-label="'+n+'">'+ico(n)+'</button>').join('')
$$('#transport button').forEach((b,i)=>b.onclick=()=>el(['prev','play','next'][i]).click())
el('return').innerHTML=ico('dock')
let fx=0,fy=0,miniWidth=240,miniX=0,miniY=0
function setMusic(){
let [a,b,c]=tones[track],v=D.body.style
v.setProperty('--tone',a);v.setProperty('--glow',b);v.setProperty('--pale',c)
for(let p of $$('.cover,.jacket')){p.style.backgroundImage=artworks[track];p.style.filter='none'}
$('#player .label').innerHTML='<b>'+songs[track]+'</b><small>Pebblewick</small>'
$('.song strong').textContent=songs[track];$('.song small').textContent='Pebblewick'
$('#transport button:nth-child(2)').innerHTML=ico(playing?'pause':'play')
$('#transport button:nth-child(2)').ariaLabel=playing?'Pause':'Play'
if(playerVisible&&w<=760&&!detached&&!focus){detach(w-328,h-295)}
if(focus)sessionState();syncProgress();dirty=true
}
function syncProgress(){
let s=$('#scrub input');s.value=progress*1000;s.style.setProperty('--v',progress*100+'%')
let sec=Math.floor(progress*212);$('#scrub span').textContent=Math.floor(sec/60)+':'+String(sec%60).padStart(2,'0')
}
$('#scrub input').oninput=e=>{progress=+e.target.value/1000;syncProgress();$('#pos i').style.width=progress*100+'%'}
function reposition(x,y){
fx=clamp(x,5,Math.max(5,w-Math.min(315,w*.94)-6));fy=clamp(y,34,h-191)
mini.style.transform='translate3d('+fx+'px,'+fy+'px,0)'
}
let voltFree=false,returnTime=0;function placeCompanion(){if(voltFree||moving?.pet)return;let left=(w-maskw-extra)/2;putVolt(Math.max(2,left-vs-6),left<vs+12?h-dh-vs-10:h-vs-1)}
function positionMedia(){if(pet)placeCompanion();
flow.style.width=barWidth+'px';flow.style.height=(dh+19)+'px';flow.style.left=barLeft+'px'
if(detached||performance.now()<returnTime)return
miniX=barLeft+barWidth-miniWidth-7;miniY=h-dh-1
mini.style.width=miniWidth+'px';mini.style.height=(dh-12)+'px'
mini.style.transform='translate3d('+(miniX+12*(1-tray))+'px,0,0) scale('+(1-.1*(1-tray))+')'
mini.style.opacity=clamp((tray-.39)/.61);mini.style.pointerEvents=tray>.9?'auto':'none';mini.style.visibility=tray<.05?'hidden':'visible'
}
function morph(before){
if(soft)return
let after=mini.getBoundingClientRect()
if(after.width<5)return
mini.animate([{translate:(before.x-after.x)+'px '+(before.y-after.y)+'px',scale:before.width/after.width+' '+before.height/after.height},{translate:'0 0',scale:'1 1'}],{duration:340,easing:'cubic-bezier(.17,.87,.2,1)'})
}
function detach(x,y){
let r=mini.getBoundingClientRect();detached=true;follow(-500,-500);mini.classList.add('float');mini.style.opacity=1;mini.style.visibility='visible';mini.style.pointerEvents='auto';reposition(x,y);if(r.width&&tray>.88)morph(r);dirty=true
}
function attach(){
if(!detached)return
let r=mini.getBoundingClientRect();detached=false;mini.classList.remove('float')
if(w<=760)playerVisible=false
if(playerVisible){returnTime=performance.now()+345;mini.style.width=miniWidth+"px";mini.style.height=(dh-12)+"px";mini.style.transform="translate3d("+((w+maskw+miniWidth+7)/2-miniWidth-7)+"px,0,0)";setTimeout(()=>{dirty=true},355)}
positionMedia();if(playerVisible)morph(r);dirty=true
}
el('return').onclick=attach
mini.onpointerdown=e=>{
if(touring||e.target.closest('button,input'))return
let b=mini.getBoundingClientRect();newDrag={x:e.clientX-b.x,y:e.clientY-b.y,ox:e.clientX,oy:e.clientY,was:detached};mini.setPointerCapture(e.pointerId);dirty=true
}
mini.onpointermove=e=>{
if(!newDrag||!e.buttons)return
let m=newDrag
if(!m.moved&&Math.hypot(e.clientX-m.ox,e.clientY-m.oy)>6){m.moved=true;mini.classList.add('drag');if(!detached){m.x=149;m.y=54;detach(e.clientX-m.x,e.clientY-m.y)}}
if(m.moved)reposition(e.clientX-m.x,e.clientY-m.y)
}
mini.onpointerup=e=>{
if(!newDrag)return
if(newDrag.moved){if(e.clientY>h-dh-22)attach()}
else if(!detached)detach(miniX-36,h-dh-210)
else if(w>760)attach()
mini.classList.remove('drag');newDrag=null;dirty=true
}
mini.onpointercancel=()=>{newDrag=null;mini.classList.remove('drag')}
const levels=names.map((_,i)=>[54,75,62,55,68,40,58,80,70,45,30][i])
let levelTimer
function volume(i,n){
levels[i]=clamp(n,0,100);volumeIndex=i;tag.style.opacity=0
el('level').textContent=(i===4?'Spotify':names[i])+'  '+levels[i]+'%';$('#meter i').style.width=levels[i]+'%'
mixer.classList.add('show')
clearTimeout(levelTimer);levelTimer=setTimeout(()=>{mixer.classList.remove('show');volumeIndex=-1;dirty=true},1050)
}
D.addEventListener('wheel',e=>{
if(touring||active||e.ctrlKey||!e.deltaY)return
let i=e.target.closest('#mini')?4:apps.findIndex(o=>o.b.contains(e.target))
if(i<0&&target>=0&&e.clientY>h-dh-12)i=target
if(i<0)return
e.preventDefault();volume(i,levels[i]-Math.sign(e.deltaY)*4)
},{passive:false})
let lastPlot=-100,lastSync=0
function stepMusic(t,dt){
if(volumeIndex>=0){let o=apps[volumeIndex];mixer.style.transform='translate3d('+clamp(o.x,145,w-145)+'px,'+(o.y-h-u*o.s-13)+'px,0) translateX(-50%)'}
let width=clamp(w-maskw-2.7*u-25,80,248)
if(miniWidth!==width){miniWidth=width;mini.classList.toggle('tiny',width<214);dirty=true}
trayGoal=playerVisible&&!detached&&w>760&&!focus?1:0
let k=soft?1:1-Math.exp(-dt*15)
if(tray!==trayGoal||extra!==(miniWidth+7)*tray){
tray=mix(tray,trayGoal,k);if(Math.abs(tray-trayGoal)<.001)tray=trayGoal
extra=(miniWidth+7)*tray;dirty=true
}
let goal=ambience&&playing&&!focus?1:0
if(ambient!==goal){ambient=mix(ambient,goal,k*.55);if(Math.abs(ambient-goal)<.002)ambient=goal;D.body.style.setProperty('--ambient',ambient)}
if(playing&&t-lastSync>280){lastSync=t;syncProgress()}
if(ambient<.001||t-lastPlot<14)return
lastPlot=t
let W=barWidth,H=dh+19,r=dh*.315,time=soft?0:t*.0024
let path='M1 '+(20+r)+' Q1 20 '+r+' 20'
for(let j=1;j<=96;j++){
let q=j/96,xx=r+q*(W-2*r)
let envelope=Math.sin(q*Math.PI)**1.6
let amp=(waves&&!soft?1:0)*envelope*ambient*(1.2+5*(.5+.5*Math.sin(q*15-time))**3+3*(.5+.5*Math.sin(q*28+time*1.5))**2)
path+=' L'+xx.toFixed(1)+' '+(20-amp).toFixed(2)
}
path+=' Q'+(W-1)+' 20 '+(W-1)+' '+(20+r)
el('crest').setAttribute('d',path);el('wave').setAttribute('d',path+' V'+(H-r)+' Q'+(W-1)+' '+H+' '+(W-r)+' '+H+' H'+r+' Q1 '+H+' 1 '+(H-r)+' Z')
}


let tourId=0
const tourButton=$('[data-go=tour]')
function stopTour(){tourId++;touring=false;moving=null;D.body.classList.remove('touring');openPanel();follow(-100,-100);tourButton.textContent='Play tour';if(win>=0&&wy+wh>h)resizeWindow()}
async function tour(){
if(touring){stopTour();return}
openPanel();if(focus)toggleFocus(false);if(!contour)switchEdge();touring=true;let token=++tourId
D.body.classList.add('touring');tourButton.textContent='Stop tour'
a.replaceChildren();win=-1;collapsed=false;setScene(0,false);playerVisible=false;playing=false;attach();setFinish(0);media();cc.classList.remove('big')
let x=w*.42,y=h*.59
function cursor(){el('cursor').style.transform='translate3d('+x+'px,'+y+'px,0)';follow(x,y)}
cursor()
let tween=(duration,fn)=>new Promise((res,rej)=>{let start=performance.now();function f(t){if(token!==tourId)return rej('stopped');let p=clamp((t-start)/duration);if(fn)fn(ease(p));if(p===1)res();else requestAnimationFrame(f)}requestAnimationFrame(f)})
let go=(tx,ty,d=550,cb)=>{let ox=x,oy=y;return tween(d,t=>{x=mix(ox,tx,t);y=mix(oy,ty,t)-Math.sin(t*Math.PI)*Math.min(28,Math.abs(ty-oy)*.15);cursor();if(cb)cb(t)})}
let point=(s,d)=>{let r=$(s).getBoundingClientRect();return go(r.left+r.width/2,r.top+r.height/2,d)}
function tap(){el('cursor').animate([{scale:1},{scale:.76},{scale:1}],{duration:210})}
try{
await go(w/2-dx*4,h-34,740);await tween(380);await go(w/2+dx*3,h-34,1730);await tween(450)
tap();launch(8,true);await tween(620)
await go(w*.49,wy+20,640);let ox=wx,oy=wy,drop=h-wh*.55-28
moving={};await go(w*.43,drop+20,930,()=>position(ox+x-w*.49,y-20));await go(w*.59,drop+4,1280,()=>position(ox+x-w*.49,y-20));await go(w*.49,oy+20,700,()=>position(ox+x-w*.49,y-20));moving=null
await point('header button:nth-child(2)',560);tap();minimize();await tween(800)
await point('[data-go=cc]',640);tap();openPanel('cc');await tween(820);await point('#expand');tap();cc.classList.add('big');await tween(850);await point('#play',410);tap();el('play').click();await tween(720);await point('#expand',420);cc.classList.remove('big');await tween(600);openPanel()
if(w>760){
await tween(360);await point('.jacket',630);tap();detach(w*.58,h*.43);await tween(900)
await point('#transport button:nth-child(3)',500);tap();el('next').click();await tween(750)
await point('#return',440);tap();attach();await tween(680)
await go(apps[4].x,h-36,600);await tween(300);volume(4,68);await tween(220);volume(4,60);await tween(250);volume(4,52);await tween(800)
await point('[data-go=finish]',590);openPanel('finish');await tween(470);await point('.swatches button:nth-child(7)',530);tap();setFinish(6);await tween(850);setFinish(0);openPanel()
}

await point('[data-go=pods]',550);tap();openPanel('pods');await tween(1750);await tween(550);openPanel();await tween(320);await point('[data-go=hub]',490);tap();openPanel('hub');await tween(1330);openPanel()
await point('[data-go=spot]',540);tap();openPanel('spot');await tween(550)
for(let ch of 'settings'){query.value+=ch;results();await tween(107)}
await tween(520);await point('.result',580);tap();openPanel();launch(9,true);await tween(850)
let sliderRect=el('magBar').getBoundingClientRect(),old=mag;await go(sliderRect.left+old*sliderRect.width,sliderRect.top+3);await tween(950,t=>{mag=mix(old,.88,t);x=sliderRect.left+mag*sliderRect.width;cursor();el('magBar').value=mag*100;el('magBar').style.setProperty('--v',mag*100+'%');dirty=true})
await go(w*.43-extra/2,h-31,540);await go(w*.60-extra/2,h-31,1180);await tween(420)
await point('header button:nth-child(2)');tap();minimize();await tween(700);mag=old;el('magBar').value=mag*100;el('magBar').style.setProperty('--v',mag*100+'%');await point('[data-go=town]',640);tap();setScene(2,true);react('wing_display',1600);await tween(1250);setFinish(2);await tween(680);await point('#focus8',690);tap();toggleFocus(true);await tween(1300);await point('#peek',540);tap();expandSession(true);await tween(1250);await point('#end8',540);tap();toggleFocus(false);await tween(850);setFinish(0);if(w>950){await point('[data-go=spaces]',540);spaceTab=0;openPanel('spaces');await tween(1250);openPanel();await go(apps[2].x,h-32,650);await tween(320);fanOpen(2);await tween(1500);openPanel();await go(w*.5,h*.61,590)}stopTour()
}catch(e){if(e!=='stopped'){stopTour();console.error(e)}}
}
const edge8=el('edge8'),rim8=el('rim8'),glint8=el('glint8'),shine8=el('shine8'),session=el('session')
let contour=true,drawn=false,until8=0,remaining=1500,paused8=false,interval8=0
const nav8=$('[data-go=tour]')
nav8.insertAdjacentHTML('beforebegin','<button id="edgeMode" title="Compare Prism and Contour · G">Contour</button><button id="focus8" title="25-minute focus · F">'+ico('moon')+'Focus</button>')
function switchEdge(){
contour=!contour;el('edgeMode').textContent=contour?'Contour':'Prism';dirty=true
}
el('edgeMode').onclick=switchEdge
function renderEdge(pivot){
const lift=spread*mag*u*1.15
if(!contour||lift<.07||soft){
 if(drawn){bed.style.height=dh+'px';bed.style.clipPath='none';bed.classList.remove('shaped');edge8.style.display='none';flow.style.opacity='';drawn=false}
 return
}
drawn=true
const H=dh+Math.ceil(u*1.28),B=barWidth,y=H-dh+.6,r=dh*.32
let i=Math.min(9,Math.floor(pivot)),c=mix(apps[i].x,apps[i+1].x,pivot-i)-barLeft
const radius=u*(2.46+mag*spread*.94),height=lift*1.055
function line(x){const q=clamp(Math.abs(x-c)/radius);return y-height*(1+Math.cos(Math.PI*q))*.5}
const left=line(r),right=line(B-r)
let d='M.6 '+(left+r)+' Q.6 '+left+' '+r+' '+left
let start=Math.max(r,c-radius),end=Math.min(B-r,c+radius)
if(start>r)d+=' L'+start+' '+y
for(let k=0;k<=70;k++){
 let v=mix(start,end,k/70);d+=' L'+v.toFixed(2)+' '+line(v).toFixed(2)
}
d+=' L'+(B-r)+' '+right+' Q'+(B-.6)+' '+right+' '+(B-.6)+' '+(right+r)+' L'+(B-.6)+' '+(H-r)+' Q'+(B-.6)+' '+(H-.6)+' '+(B-r)+' '+(H-.6)+' H'+r+' Q.6 '+(H-.6)+' .6 '+(H-r)+' Z'
bed.classList.add('shaped');bed.style.height=H+'px';bed.style.clipPath='path("'+d+'")'
edge8.style.width=B+'px';edge8.style.height=H+'px';edge8.style.display='block'
rim8.setAttribute('d',d);shine8.setAttribute('d',d);glint8.setAttribute('cx',c);glint8.setAttribute('cy',y-height);glint8.setAttribute('r',radius*.83)
flow.style.opacity=String(ambient*(1-.82*spread))
}
function expandSession(yes){
session.classList.toggle('expanded',yes);el('peek').setAttribute('aria-expanded',yes)
}
function sessionState(){
el('cover8').style.backgroundImage=playing?artworks[track]:'none'
el('cover8').innerHTML=playing?'':ico('moon')
el('album8').style.backgroundImage=artworks[track]
el('song8').textContent=songs[track];el('resume8').innerHTML=ico(playing?'pause':'play')
el('skip8').innerHTML=ico('next');el('hold8').textContent=paused8?'Resume timer':'Pause timer'
el('caption').textContent=paused8?'Paused':'Focus'
el('pulse8').style.background=paused8?'#ffffff66':'#bfdcff'
tick8()
}
function tick8(){
if(!paused8)remaining=Math.max(0,Math.ceil((until8-Date.now())/1000))
el('duration').textContent=String(Math.floor(remaining/60)).padStart(2,'0')+':'+String(remaining%60).padStart(2,'0')
$('#meter8 i').style.width=remaining/15+'%'
if(remaining<=0&&focus){toggleFocus(false);react('celebrate',3400)}
}
function toggleFocus(yes){
focus=yes
el('moon').classList.toggle('on',yes);$('#moon small').textContent=yes?'On':'Off'
el('focus8').classList.toggle('engaged',yes)
el('focus8').setAttribute('aria-pressed',yes)
expandSession(false);session.classList.toggle('shown',yes)
clearInterval(interval8)
if(yes){
remaining=1500;until8=Date.now()+remaining*1000;paused8=false
if(detached){detached=false;mini.classList.remove('float');mini.style.visibility='hidden';returnTime=0}
sessionState();interval8=setInterval(tick8,300);react('yawn',1100)
}else{react('wake_up',1200);if(playerVisible&&w<=760)detach(w-328,h-295)}
dirty=true
}
el('focus8').onclick=()=>{openPanel();toggleFocus(!focus)}
el('peek').onclick=()=>{openPanel();expandSession(!session.classList.contains('expanded'))}
el('hold8').onclick=()=>{if(paused8)until8=Date.now()+remaining*1000;paused8=!paused8;sessionState()}
el('resume8').onclick=()=>el('play').click()
el('skip8').onclick=()=>el('next').click()
el('end8').onclick=()=>toggleFocus(false)
D.addEventListener('pointerdown',e=>{if(!session.contains(e.target))expandSession(false)})


const hub=el('hub'),space=el('spaces'),agenda=el('agenda'),fan=el('fan'),clipFile=el('clipFile'),reel=el('reel')
let spaceTab=0,glassTab=0,noticeTimer=0,weather=0,workspace='Personal',snapshots=[],fanI=0,fanSlot=0,screenRefs=new Map(),example=true,outs=[],outIndex=0,scanMessage='',lastHold=0
const sources=[{name:'AirPods Pro',kind:'AirPods',id:'ex1'},{name:'soundcore A20i',kind:'Earbuds',id:'ex2'},{name:'Zone True Wireless',kind:'Earbuds',id:'ex3'},{name:'USB headset',kind:'Headset',id:'ex4'},{name:'Wired headphones',kind:'Headphones',id:'ex5'}],clips=new Map()
paths.phones='M3 15v-3a9 9 0 0 1 18 0v3M3 13h4v8H5q-2 0-2-2zM21 13h-4v8h2q2 0 2-2z'
paths.bell='M3 17h18l-2-3V9a7 7 0 0 0-14 0v5zm7 3q2 3 4 0'
paths.power='M12 2v10M6 5a9 9 0 1 0 12 0'
paths.mic='M9 5a3 3 0 1 1 6 0v7a3 3 0 1 1-6 0zM5 11a7 7 0 0 0 14 0M12 18v4'
function notice(t){let n=el('tideNotice');n.textContent=t;n.classList.add('present8');clearTimeout(noticeTimer);noticeTimer=setTimeout(()=>n.classList.remove('present8'),2050)}
function mediaKind(name){
if(/airpods/i.test(name))return /max/i.test(name)?'Headphones':'AirPods'
if(/buds|earbud|a20i|zone true wireless/i.test(name))return 'Earbuds'
if(/headset|hands.free/i.test(name))return 'Headset'
if(/headphones/i.test(name))return 'Headphones'
return 'Audio output'}
function glyph(k){return ico(k==='AirPods'||k==='Earbuds'?'pods':k==='Audio output'?'sound':'phones')}
let readID=0
async function scan(){
let rid=++readID;scanMessage='Reading visible audio outputs…';outs=[];paintDevice()
try{
const list=await navigator.mediaDevices.enumerateDevices();if(rid!==readID)return
outs=list.filter(d=>d.kind==='audiooutput'&&d.label&&d.deviceId&&!['default','communications'].includes(d.deviceId)).map(d=>({name:d.label,kind:mediaKind(d.label),id:'browser:'+d.deviceId}))
scanMessage='This browser did not expose named outputs. Open Windows Sound below to see your devices.'
}catch{scanMessage='Device listing unavailable here. Use Windows Sound below.'}
if(!example&&active==='pods'){outIndex=0;paintDevice()}
}
function selectedDevice(){return (example?sources:outs)[outIndex]}
function paintDevice(){
el('examples').classList.toggle('marked',example);el('detected').classList.toggle('marked',!example)
let box=el('devices');box.replaceChildren()
let list=example?sources:outs,d=selectedDevice()
if(!list.length){let n=D.createElement('small');n.className='none';n.textContent=scanMessage;box.append(n)}
list.forEach((dev,i)=>{let b=D.createElement('button');b.innerHTML=glyph(dev.kind);b.append(D.createTextNode(dev.name));b.classList.toggle('selected',i===outIndex);b.onclick=()=>{outIndex=i;paintDevice()};box.append(b)})
let curr=box.querySelector('.selected');if(curr)box.scrollTop=Math.max(0,curr.offsetTop-box.offsetTop-50)
let src=clips.get(d?.id)
el('modelName').textContent=d?.name||'Windows audio'
el('modelInfo').textContent=d?(example?'Sample · ':'Browser label · ')+d.kind+' · '+(src?'Local clip for this session':'No verified animation loaded'):'No microphone access requested.'
el('importReel').disabled=!d;el('importReel').textContent=src?'Replace local clip':'Choose local product clip'
el('devGlyph').innerHTML=glyph(d?.kind||'Audio output')
el('noInfo').textContent=d?'Device card':'No named device'
el('noReel').style.display=src?'none':'flex'
reel.pause();reel.style.visibility=src?'visible':'hidden'
if(src){
reel.src=src;reel.controls=soft
if(!soft)reel.play().catch(()=>{reel.controls=true})
}else{reel.removeAttribute('src');reel.load()}
}
reel.onerror=()=>{if(!reel.hasAttribute('src'))return;el('modelInfo').textContent='Unsupported clip. Try an H.264 MP4 or WebM.';el('noReel').style.display='flex'}
el('examples').onclick=()=>{example=true;outIndex=0;paintDevice()}
el('detected').onclick=()=>{example=false;outIndex=0;scan()}
let chosenClipId;el('importReel').onclick=()=>{chosenClipId=selectedDevice()?.id;clipFile.click()}
clipFile.onchange=()=>{let d=selectedDevice(),f=clipFile.files[0];if(f&&d?.id!==chosenClipId){clipFile.value='';notice('Output changed. Select the device again.');return}if(d&&f){if(clips.has(d.id))URL.revokeObjectURL(clips.get(d.id));clips.set(d.id,URL.createObjectURL(f));paintDevice()}clipFile.value=''}
navigator.mediaDevices?.addEventListener?.('devicechange',()=>{if(active==='pods'&&!example)scan()})
const nativePages=[['sound','Sound','sound'],['music','Volume mixer','apps-volume'],['bt','Bluetooth','bluetooth'],['wifi','Wi-Fi','network-wifi'],['sun','Display','display'],['mic','Microphone','privacy-microphone'],['bell','Notifications','notifications'],['moon','Focus','quiethours'],['screen','Taskbar','taskbar'],['power','Power','powersleep'],['file','Clipboard','clipboard'],['dark','Colours','colors']]
function hubPaint(){
hub.innerHTML='<div class=title8><h3>Windows settings</h3><small>System links</small></div><div class=grid8>'+nativePages.map(([ic,name,link])=>'<a href="ms-settings:'+link+'">'+ico(ic)+name+'</a>').join('')+'</div><p class=note8>Opens Settings on Windows. Your browser may ask first. Sliders inside this preview affect the demo only.</p><div class=links8>'+action('pods','Audio devices','Devices')+action('cc','Demo controls','Preview controls')+'</div>'
}
let places=[['Studio','Code & research',0,0,true,[3,2,7]],['Cinema','Low light',0,2,false,[1,4]],['Gaming','Quiet desktop',0,2,false,[5,4]],['Focus','25 minutes',2,4,true,[6,3]],['After Hours','Lanterns & music',2,7,true,[4,5]],['Morning','The 7 am Post',1,1,true,[0,8]]]
function rememberState(title){
let st={title,scene,pet,styleIndex,workspace,playing,playerVisible,track,wx,wy,ww,wh,collapsed,win,focus,weather,mag,zoom,full}
let last=snapshots[0];if(last&&Object.keys(st).every(k=>k==="title"||last[k]===st[k]))return
snapshots.unshift(st);if(snapshots.length>6)snapshots.pop()
}
function setAtmos(i){
weather=i
let colours=['transparent','linear-gradient(#ffb47b20,#fcaa5d2b)','linear-gradient(#366d9d39,#1b345444)','linear-gradient(#1a264e50,#131e4e5e)']
el('weather8').style.background=colours[i];setFinish([scene===1?1:0,7,4,5][i])
if(i===3)react('look_up',1800)
}
function useSpace(i){
rememberState('Before '+places[i][0]);openPanel();let [n,d,p,f,v]=places[i]
workspace=n;setScene(p,v);setAtmos(0);setFinish(f);toggleFocus(i===3);playing=playerVisible=i===4;track=i===4?1:0;media()
if(i===2||i===1){if(win>=0&&!collapsed)minimize()}
if(i===0)launch(3,true)
if(i===5)react('read',4000)
notice(n+'  ·  '+d)
}
function restore8(s){
openPanel();setScene(s.scene,s.pet);setAtmos(s.weather);setFinish(s.styleIndex);workspace=s.workspace;playing=s.playing;playerVisible=s.playerVisible;track=s.track;mag=s.mag;zoom=s.zoom;size();media()
if(focus!==s.focus)toggleFocus(s.focus)
if(s.win>=0&&s.win!==4){
win=-1;launch(s.win,true);full=s.full;resizeWindow()
position(clamp(s.wx,0,w-ww),clamp(s.wy,30,h-wh));if(s.collapsed){collapsed=true;a.hidden=true}
}else{win=-1;a.replaceChildren()}
notice('Layout restored · '+s.workspace)
}
function spacePaint(){
space.innerHTML='<div class=title8><h3>Workspaces</h3><small>'+workspace+'</small></div><div class=segments>'+['Scenes','Rewind','Light'].map((n,i)=>'<button class="'+(i===spaceTab?'marked':'')+'">'+n+'</button>').join('')+'</div><div class=spaceGrid></div>'
space.querySelectorAll('.segments button').forEach((b,i)=>b.onclick=()=>{spaceTab=i;spacePaint()})
let grid=space.querySelector('.spaceGrid')
function card(n,d,sc,icons,cb,selected=false){
let b=D.createElement('button');b.className='spaceCard'+(selected?' active8':'');b.innerHTML='<figure><span>'+icons.map(icon).join('')+'</span></figure><b>'+n+'</b><small>'+d+'</small>'
let f=b.firstChild;f.style.backgroundImage=sc?'url("'+data[sc===1?'day':'night']+'")':'linear-gradient(136deg,#050608,#14141b 28%,#9698a4 29%,#191a20 46%,#020203 62%,#797a85 63%,#131318 83%)'
b.onclick=cb;grid.append(b)
}
if(!spaceTab)places.forEach(([n,d,sc,f,v,icons],i)=>card(n,d,sc,icons,()=>useSpace(i),n===workspace))
if(spaceTab===1){
snapshots.forEach(s=>card(s.title,s.workspace,s.scene,[s.win>=0?s.win:8],()=>restore8(s)))
if(!snapshots.length)grid.innerHTML='<small style="grid-column:1/-1;padding:14px">Change scenes or open an app to record your first layout.</small>'
}
if(spaceTab===2)['Clear','Golden hour','Rain','Storm'].forEach((n,i)=>{card(n,['Neutral light','Amber edges','Cool reflections','Midnight glass'][i],i>1?2:1,[],()=>{setScene(i>1?2:1,true);setAtmos(i);spacePaint()},weather===i);let f=grid.lastChild.firstChild;f.innerHTML='';f.style.filter=['none','sepia(.45) saturate(1.6)','hue-rotate(27deg) brightness(.78)','hue-rotate(-16deg) brightness(.6)'][i]})
space.insertAdjacentHTML('beforeend','<p class=note8>'+['Scene previews change this desktop only. Rewind keeps the last six layouts.','Session layouts only. Open documents and unsaved work are never copied.','Preview how Pebblewick weather colours the dock. The real app will follow the town.'][spaceTab]+'</p><div class=links8>'+action('settings','Desktop & Dock','Dock settings')+action('finish','Finish','Glass finish')+'</div>')
}
function agendaPaint(){
let d=new Date,year=d.getFullYear(),month=d.getMonth(),days=new Date(year,month+1,0).getDate(),pad=(new Date(year,month,1).getDay()+6)%7
agenda.innerHTML='<div class=title8><h3>'+d.toLocaleDateString('en-GB',{month:'long',year:'numeric'})+'</h3><small>Today · '+d.getDate()+'</small></div><div class=days>'+['M','T','W','T','F','S','S'].map(l=>'<b>'+l+'</b>').join('')+'<span></span>'.repeat(pad)+Array.from({length:days},(_,i)=>'<span class="'+(i+1===d.getDate()?'now8':'')+'">'+(i+1)+'</span>').join('')+'</div><hr><div class=title8><h3>Today</h3><small>Sample notices</small></div><details open><summary>Pebblewick Post</summary><small>The morning edition is ready at the harbour.</small></details><details><summary>Volt Studio</summary><small>Lanternwatch is quiet tonight.</small></details><div class=links8><a href="ms-settings:notifications">Windows notifications ↗</a></div>'
}
function fanOpen(i){
fanI=i;fanSlot=0
let o=apps[i],c=o.x,y=h-o.y+u*o.s+20
let bw=Math.min(540,w*.96),xx=clamp(c,bw/2+6,w-bw/2-6)
fan.style.left=xx+'px';fan.style.bottom=y+'px';fan.style.setProperty('--tether',(c-xx+bw/2)+'px')
let choices=i===2?['Pebblewick','Design notes','After hours']:i===3?['Breakwater','Volt Studio','Pebblewick']:['Current','Workspace','Recent']
fan.innerHTML='<div class=title8><h3>'+names[i]+'</h3><small>Sample windows</small></div><div class=fanrow></div><div class=links8><button id=fanVol>Volume mixer ↗</button><button id=fanScene>Workspaces</button></div>'
choices.forEach((n,j)=>{
let b=D.createElement('button');b.innerHTML='<div class=thumb><div class=web>'+icon(i)+'</div></div><span>'+n+'</span>';let photo=b.querySelector('.web')
if(j!==1)photo.style.backgroundImage='linear-gradient(#0002,#0004),url("'+data[j?'night':'day']+'")'
else photo.style.backgroundImage='linear-gradient(125deg,#272945,#152034)'
b.onclick=()=>selectFan(j);b.onpointerenter=()=>markFan(j)
fan.querySelector('.fanrow').append(b)
if(!soft)b.animate([{opacity:0,transform:'translateY(20px) rotate('+((j-1)*-8)+'deg)'},{opacity:1,transform:'none'}],{duration:345,delay:j*26,easing:'cubic-bezier(.19,.87,.2,1)',fill:'backwards'})
})
el('fanVol').onclick=()=>location.href='ms-settings:apps-volume'
el('fanScene').onclick=()=>openPanel('spaces')
let bridge=el('bridge');bridge.style.left=c+'px';bridge.style.bottom=dh+'px';bridge.style.height=Math.max(20,y-dh+12)+'px'
openPanel('fan');bridge.classList.add('drop');markFan(0)
}
function markFan(j){fanSlot=j;$$('.fanrow button').forEach((b,k)=>b.classList.toggle('chosen',k===j))}
function selectFan(j){let title=$$('.fanrow button')[j].innerText;openPanel();launch(fanI,true);if(win===fanI&&win!==9&&a.firstChild){a.firstChild.querySelector('header').lastChild.textContent=names[win]+' · '+title;let hero=a.firstChild.querySelector('.hero');if(hero&&j!==1)hero.style.background='linear-gradient(#08081545,#08081570),url("'+data[j?'night':'day']+'") center/cover'}}
function initTide(){
cc.insertAdjacentHTML('beforeend','<button id=native8 data-go=hub>Windows settings ↗</button>')
apps.forEach((o,i)=>{o.b.oncontextmenu=e=>{e.preventDefault();if(!touring)fanOpen(i)}})
D.addEventListener('keydown',e=>{if(active==='fan'&&!touring){if(['ArrowLeft','ArrowRight','Enter'].includes(e.key)){e.preventDefault();e.stopImmediatePropagation();if(e.key==='Enter')selectFan(fanSlot);else markFan((fanSlot+(e.key==='ArrowRight'?1:2))%3)}}},true)
}


function loop(t){
let dt=clamp((t-prev)/1000,0,.06);prev=t;magnify(dt,t)
stepMusic(t,dt);
if(pet)drawVolt(t)
if(playing){progress=(progress+dt/212)%1;if(active==='cc')$('#pos i').style.width=progress*100+'%'}
requestAnimationFrame(loop)
}
let pending
function init(){if(!innerWidth||!innerHeight)return;size();voltFree=false;placeCompanion();if(detached)reposition(fx,fy);if(win>=0)resizeWindow();clearTimeout(pending);pending=setTimeout(wallpaper,60)}
W.onresize=init;init();setFinish(0);media();initTide();requestAnimationFrame(loop)
