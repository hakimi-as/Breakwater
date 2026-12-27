// Reading copy only. Both asset payloads omitted. Run design/Breakwater_Eclipse.html.

const data=/* embedded scene assets removed */{}, $=s=>document.querySelector(s), $$=s=>Array.from(document.querySelectorAll(s)), el=id=>document.getElementById(id)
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
function tick(){
 let d=new Date,tm=d.toLocaleTimeString('en-US',{hour:'numeric',minute:'2-digit'}),str=d.toLocaleDateString('en-GB',{weekday:'short',day:'numeric',month:'short'})
 el('clock').textContent=innerWidth>890?str+'　'+tm:tm.replace(/ [AP]M$/,'')
}tick();setInterval(tick,5000)
let vready=false,wide9=false;let w,h,u,dx,dh,maskw,target=-1,shown=-1,lastHot=0,zoom=1,mag=.69,light=false,scene=0,pet=false,focus=false,playing=false,track=0,progress=.42,active='',moving=null,touring=false,win=-1,collapsed=false,full=false,wx,wy,ww,wh
const dock=el('dock'),bed=el('bed'),tag=el('tag'),town=el('town'),volt=el('volt'),cc=el('cc'),spot=el('spot'),query=el('query')
function wallpaper(){
 const canvas=el('silk'),s=canvas.getContext('2d'), K=Math.min(devicePixelRatio>1?devicePixelRatio:1.35,2.6,2680/w,2400/h), Y=Math.round(h*K),X=Math.round(w*K)
 if(X===canvas.width&&Y===canvas.height&&canvas.title)return
 canvas.width=X;canvas.height=Y;canvas.title="The northern sound"
 let seed=928718
 const rnd=()=>((seed=Math.imul(seed,1664525)+1013904223|0)>>>0)/4294967296,pi=Math.PI
 let L=Y*.702,short=Math.min(X,Y),cx=X*(X>Y?.74:.654),cy=Y*(X>Y?.365:.42),rad=short*(X>Y?.058:.083)
 const grad=(a,b,colors)=>{const g=s.createLinearGradient(0,a,0,b);colors.forEach((c,i)=>g.addColorStop(i/(colors.length-1),c));return g}
 const spot=(x,y,r,c,scale=1)=>{s.save();s.translate(x,y);s.scale(1,scale);let g=s.createRadialGradient(0,0,0,0,0,r);g.addColorStop(0,c);g.addColorStop(1,c.slice(0,7)+'00');s.fillStyle=g;s.fillRect(-r,-r,2*r,2*r);s.restore()}
 s.fillStyle=grad(0,L,['#020718','#081435','#17254b','#43427a','#9a6093','#e88685','#ffb881','#ffda98','#fff5cb']);s.fillRect(0,0,X,Y)
 spot(X*.16,Y*.32,X*.49,'#4d39a855',1.3)
 spot(cx,cy,short*.48,'#ffad6277');spot(cx,L*.79,X*.4,'#ffb66aaa',.52)
 const ribbon=(fn,c,alpha,len,edge)=>{
 s.save();s.globalCompositeOperation='screen'
 for(let x=0;x<X;x+=1){
 let u=x/X,t=fn(u),amp=alpha*(.82+.13*Math.sin(u*57)+.04*Math.sin(u*130)+.012*Math.sin(u*551)+.022*rnd())*Math.min(1,Math.max(0,t*5))
 let a=t*Y,b=Y*len*(.94+.09*Math.cos(10*u))
 let g=s.createLinearGradient(0,a-b,0,a+Y*edge)
 g.addColorStop(0,c+'00');g.addColorStop(.47,c+'35');g.addColorStop(.87,c+'b5');g.addColorStop(.946,c+'fb');g.addColorStop(1,c+'00')
 s.globalAlpha=amp;s.fillStyle=g;s.fillRect(x,0,1,Y)
 }
 s.restore()}
 if(false)ribbon(x=>.044+.175*Math.sin(4.5*x+1.26)+.235*x+.037*Math.cos(x*13),'#3be6df',.42,.41,.015)
 if(false)ribbon(x=>.058+.161*Math.sin(4.45*x+1.35)+.24*x+.041*Math.cos(x*13),'#4ad0ed',.29,.41,.025)
 if(false)ribbon(x=>.12+.15*Math.sin(5*x+1.2)+.2*x+.054*Math.cos(x*10),'#439cde',.26,.36,.008)
 if(false)ribbon(x=>.31+.098*Math.cos(x*6.23+.36)+.023*Math.cos(x*14),'#4eeccc',.25,.31,.001)
 for(let i=0;i<X*Y/780;i++){
 let x=rnd()*X,y=rnd()*L*.91,r=.18+rnd()**5*K*.72;s.globalAlpha=(.16+rnd()*.75)*(1-y/L)**1.5;s.fillStyle='#f1fcff';s.beginPath();s.arc(x,y,r,0,pi*2);s.fill()
 if(i%83===0)spot(x,y,7*K,'#cffcff80')
 }
 s.globalAlpha=1;spot(cx,cy,short*.2,'#ffe3c748');spot(cx,cy,rad*2.35,'#ffeddc4a')
 
 let circle=(x,y,r,c)=>{s.fillStyle=c;s.beginPath();s.arc(x,y,r,0,pi*2);s.fill()}
 spot(cx,cy,rad*3,'#ffe3baab')
 s.shadowColor='#ffca84';s.shadowBlur=rad*.48;circle(cx,cy,rad*1.032,'#fff5d6');s.shadowBlur=0
 s.globalCompositeOperation='source-over'
 circle(cx-.008*rad,cy-.02*rad,rad,grad(cy-rad,cy+rad,['#151735','#261832','#5c2c42']))
 s.globalCompositeOperation='screen'
 let bx=cx+rad*.67,by=cy+rad*.74
 spot(bx,by,rad*.7,'#ffd184');spot(bx,by,rad*.34,'#ffecd1');spot(bx,by,rad*2,'#ffbb73b3',.018);circle(bx,by,rad*.058,'white')
 for(let j=0;j<210;j++){let x=rnd()*X,y=rnd()*cy*1.12;if(Math.hypot(x-cx,y-cy)>rad*1.2)circle(x,y,K*(.15+rnd()*.61),'#ffeacb7f')}

 s.globalCompositeOperation='source-over'
 for(let i=0;i<75;i++){
  let x=X*rnd(),y=Y*(.41+rnd()*.212),r=X*(.011+.13*rnd());spot(x,y,r,'#ffcbad28',.012+.05*rnd())
 }
 function noise(n,amp){
  let z=Array(X+2).fill(0)
  for(let d=n;d>1;d/=2,amp*=.566){let arr=Array(Math.ceil(X/d)+3).fill().map(()=>rnd()-.5)
   for(let i=0;i<z.length;i++){let x=i/d;z[i]+=(arr[x|0]*(1-x%1)+arr[(x|0)+1]*(x%1))*amp}}
  return z
 }
 function pine(x,y,d,color){
 s.fillStyle=color;s.beginPath();s.moveTo(x,y-d)
 for(let side of [-1,1]){
  for(let i=0;i<=21;i++){let t=(side===-1?i:21-i)/21
   s.lineTo(x+side*d*t*(.055+rnd()*.106),y-d*(1-t*.91));s.lineTo(x+side*d*t*.05,y-d*(1-t*.91+.053))}
  if(side===-1){s.lineTo(x-d*.019,y);s.lineTo(x+d*.018,y)}
 }s.fill()
 }
 function mountain(ctrl,amp,colors,trees=0,snow=0){
  const z=noise(X*.088,Y*amp),p=[],n=ctrl.length-1
  for(let x=0;x<=X;x++){let i=x/X*n,k=Math.min(n-1,i|0);p.push(Y*mix(ctrl[k],ctrl[k+1],i-k)+z[x])}
  s.fillStyle=grad(Math.min(...p),L,colors);s.beginPath();s.moveTo(0,L+1);for(let i=0;i<=X;i++)s.lineTo(i,p[i]);s.lineTo(X,L+1);s.closePath();s.fill()
  if(snow){
   let ridge=noise(X/19,Y*.049)
   for(let x=0;x<X-1;x++){let dir=x<cx?1:-1
    let slope=dir*(p[Math.min(X,x+6)]-p[Math.max(0,x-6)])/12,y=p[x]
    let len=Math.max(0,(Y*.584-y+ridge[x])*(.25+clamp(slope+.05)*.72))
    if(len<1)continue
    let c=grad(y,y+len,[slope>0?'#ffdccebd':'#e6cfe980',slope>0?'#efb6c88c':'#9d9fdd4d','#cbaacc00']);s.fillStyle=c
    s.beginPath();s.moveTo(x,y);s.lineTo(x+1.8,y);s.lineTo(x-dir*len*.26+1,y+len);s.lineTo(x-dir*len*.26,y+len);s.fill()
   }
  }
  if(trees)for(let x=-4;x<X+6;x+=Math.max(1,trees*short*.048*rnd()))if(p[clamp(Math.round(x),0,X)]<L+1)pine(x,p[clamp(Math.round(x),0,X)]+2,trees*short*(.21+.83*rnd()**2),colors[0])
 }
 s.save();s.beginPath();s.rect(0,0,X,L);s.clip()
 mountain([.55,.57,.525,.56,.52,.57,.551,.586,.548,.606,.56,.54,.56,.52,.47,.57],.056,['#996b98','#d58b9c'])
 mountain([.49,.52,.47,.39,.483,.51,.499,.564,.58,.61,.602,.59,.541,.47,.44,.397,.48],.054,['#374476','#6e6296','#eea6a0'],0,true)
 mountain([.54,.499,.53,.559,.527,.57,.606,.63,.622,.66,.601,.624,.585,.538,.568,.481,.46],.037,['#304577','#655c8a','#e7969d'],.009)
 mountain([.49,.56,.61,.64,.638,.668,.683,.678,.696,.71,.67,.656,.595,.594,.546],.018,['#172d54','#3b436e','#a27680'],.026)
 mountain([.533,.59,.665,.679,.698,.715,.75,.76,.78,.719,.68,.66,.64,.58],.016,['#0c1938','#1a2842'],.065)
 mountain([.608,.65,.695,.716,.74,.8,.77,.81,.77,.705,.7,.68,.63],.012,['#050f25','#0a142a'],.118)
 s.restore()
 let iy=Math.floor(L),slice=D.createElement('canvas');slice.width=X;slice.height=iy;slice.getContext('2d').drawImage(canvas,0,0)
 for(let y=iy;y<Y;y++){
 let f=(y-iy)/(Y-iy),sy=Math.max(1,Math.min(iy-1,Math.round(iy-(y-iy)*.97+(.4+f*5)*K*(rnd()-.5)))),offset=(rnd()-.5)*K*(f*24+2)
 s.drawImage(slice,0,sy,X,1,offset-15*K,y,X+30*K,1)
 }
 s.fillStyle=grad(iy,Y,['#120b3319','#17183c56','#050e2fbd','#040c27eb']);s.fillRect(0,iy,X,Y-iy)
 for(let i=0;i<X*1.6;i++){
  let x=rnd()*X,y=iy+rnd()*(Y-iy),f=(y-iy)/(Y-iy)
  s.fillStyle=rnd()<.6?'#0c123833':'#adc2fa21';s.fillRect(x,y,rnd()*X*.04,Math.max(.3,f*K*.67))
 }
 for(let i=0;i<137;i++){
 let t=rnd(),x=cx+(rnd()-.5)*short*(.035+t*.126)
 s.fillStyle='rgba(255,221,189,'+((1-t)*.42+.03)+')';s.fillRect(x,L+Y*t*.278,short*(.003+rnd()*.023),.3+rnd()*K)
 }
 for(let side of [0,1])for(let z=0;z<68;z++){
  let j=rnd()**1.8,xx=Math.round(j*X*.16),x=side?X-xx:xx
  let d=Y*(.16+.46*rnd())*(1-j)
  pine(x,Y+.1*d,d,'#060c1e')
 }
 s.fillStyle=grad(Y*.69,Y,['#090b1900','#05091910','#01051470']);s.fillRect(0,Y*.69,X,Y*.31)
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
let startTile,zoom9,visible9=[],order9=[0,1,2,3,4,5,6,7,8,9,10],dragDock9=null,block9=false
function size(){
 w=Math.max(1,innerWidth);h=Math.max(innerHeight,1)
 if(!startTile)startTile={b:start9,x:0,y:0,s:1,idx:-1}
 const small=w<680,ids=w<405?[0,2,3,4,5,9]:w<505?[0,1,2,3,4,5,9]:w<680?[0,1,2,3,4,5,6,9,10]:order9
 visible9=[startTile]
 apps.forEach((o,i)=>{o.idx=i;o.b.hidden=o.dot.hidden=!ids.includes(i)})
 order9.filter(i=>ids.includes(i)).forEach(i=>visible9.push(apps[i]))
 let count=visible9.length
 const dim=small?Math.min(47,(w-26)/(count*1.30+.85)):Math.max(36,Math.min(55,w*.035,h*.061))
 u=Math.round(Math.min(dim*zoom,(w-(small?15:35))/(count*1.30+.72))*devicePixelRatio)/devicePixelRatio
 dx=u*1.3;dh=Math.round(u+22);maskw=Math.round(dx*count+u*.69)
 bed.style.height=dh+'px';bed.style.borderRadius=dh*.345+'px';el('split').style.height=u*.81+'px'
 visible9.forEach(o=>{o.b.style.width=o.b.style.height=(2*u)+'px'})
 lens();setFinish(styleIndex);dirty=true;tick()
 D.body.style.setProperty('--gap9',dh+22+'px')
 if(vready)layout9()
}
function follow(x,y){px=x;py=y;dirty=true}
function magnify(dt,t){
 if(!dirty)return
 let center=w/2,reach=Math.abs(px-center)<maskw/2+spread*dx*1.05,goal=reach&&!moving&&!active&&!newDrag&&py>=h-dh-10-(spread*1.1*u)&&py<=h?1:0
 if(!spread)axis=px
 axis+=((goal?px:axis)-axis)*(1-Math.exp(-dt*51))
 let rate=goal?37:28,err=spread-goal,delta=(vel+rate*err)*dt,k=Math.exp(-rate*dt)
 spread=goal+(err+delta)*k;vel=(vel-rate*delta)*k
 if(Math.abs(spread-goal)<.0005&&Math.abs(vel)<.02){spread=goal;vel=0}
 if(soft)spread=0
 const n=visible9.length
 let total=0,hot=-1,best=1e6,pivot=clamp((axis-center)/dx+(n-1)/2,0,n-1)
 function arrange(c){
 total=u*.33
 visible9.forEach((o,i)=>{
 let weight=.5+.5*Math.cos(Math.PI*clamp(Math.abs(i-c)/2.18))
 o.s=1+mag*weight*spread
 if(i===1||o.idx===10)total+=u*.26
 o.x=total+o.s*u/2;total+=u*(o.s+.30)
 })
 total+=u*.03
 }
 for(let j=0;j<4;j++){
 arrange(pivot);let a=Math.min(n-2,Math.floor(pivot)),b=mix(visible9[a].x,visible9[a+1].x,pivot-a)
 pivot=clamp(pivot+(axis-center+total/2-b)/dx*.68,0,n-1)
 }
 if(total>w-12){let f=(w-12)/total;for(let o of visible9){o.x*=f;o.s*=f}total*=f}
 let off=(w-total)/2;barLeft=off;barWidth=total;bed.style.width=barWidth+'px';positionMedia()
 el('split').hidden=!visible9.some(o=>o.idx===10)
 visible9.forEach((o,i)=>{
 o.x+=off;if(!spread)o.x=Math.round((o.x-u/2)*devicePixelRatio)/devicePixelRatio+u/2
 o.y=h-18-(o.s-1)*u*.15
 o.b.style.transform='translate3d('+(o.x-u)+'px,'+(o.y-h+18)+'px,0) scale('+(o.s/2)+')'
 if(o.dot){o.dot.style.transform='translateX('+(o.x-2)+'px)';o.dot.style.opacity=points&&running.has(o.idx)?1:0}
 if(o.idx===10||i===1){let line=el(i===1?'firstSplit':'split');line.style.height=u*.74+'px';line.style.bottom=(18+u*.13)+'px';line.style.transform='translateX('+(o.x-o.s*u/2-.28*u)+'px)'}
 let d=Math.abs(o.x-px);if(goal&&d<best){hot=i;best=d}
 })
 renderEdge(pivot)
 if(hot!==target){lastHot=t;target=hot;if(hot<0)shown=-1}
 if(volumeIndex>=0){tag.style.opacity=0;return}
 if(hot>=0&&(shown>=0||t-lastHot>160)&&!dragDock9){
 let o=visible9[hot]
 if(shown!==hot){shown=hot;tag.textContent=o.idx===-1?'Start':names[o.idx]}
 tag.style.transform='translate3d('+clamp(o.x,48,w-48)+'px,'+(o.y-h-u*o.s-(contour?22:12))+'px,0) translateX(-50%)';tag.style.opacity=1
 }else tag.style.opacity=0
 dirty=(!soft&&spread!==goal)||(goal&&Math.abs(px-axis)>.05)||shown!==target
}

const menu=el('menu'),pods=el('pods')
function openPanel(id='',big=false){
if(vready&&wide9) shrink9()
if(vready) {if(id==='tray9')tray9();if(id==='event9')event9();if(id==='stack9')stack9();if(id==='library9')library9();if(id==='recents9')recents9();if(id==='desktop9')desktop9()}

if(currentCard)closeAudio10();if(active==='menu')close9(false)
start9.setAttribute('aria-expanded',String(id==='menu'))
if(active)el(active).classList.remove('open');if(active==='pods'&&id!=='pods')el('reel').pause();if(id!=='fan'&&el('bridge'))el('bridge').classList.remove('drop')
active=id;dirty=true
$$('nav button').forEach(b=>b.classList.toggle('lit',b.dataset.go===id))
if(!id)return
if(id==='menu'){renderStart();el('menu').style.left=clamp(startTile.x-48,9,Math.max(9,w-421))+'px'}
if(id==='finish')renderFinish()
if(id==='cc')cc.classList.toggle('big',big)
if(id==='pods'){paintDevice();if(!example)scan('open')};if(id==='hub')hubPaint();if(id==='spaces')spacePaint();if(id==='agenda')agendaPaint();
el(id).classList.add('open')
if(id==='spot'){query.value='';filter='All';results();query.focus({preventScroll:true});requestAnimationFrame(()=>{if(active==='spot')query.focus({preventScroll:true})})}
}
function wide(a,b,c){return '<button id="'+a+'" class="glass tile wide '+(a==='moon'?'':'on')+'"><span class=round>'+ico(a)+'</span><span>'+b+'<small>'+c+'</small></span></button>'}
function range(n,v,title){return '<input aria-label="'+title+'" type=range id="'+n+'" min=0 max=100 value="'+v+'" style="--v:'+v+'%">'}
function slider(n,b,v){return '<div class="glass tile slider">'+b+'<div>'+ico(n)+range(n+'Bar',v,b)+ico(n==='sun'?n:'pods')+'</div></div>'}
cc.innerHTML=wide('bt','Bluetooth','On')+wide('share','Sharing','Contacts')+'<div id=player class="glass tile"><div class=cover></div><div class=label></div><button id=expand aria-label="Expand player">'+ico('expand')+'</button><div id=pos><i></i></div><div class=controls>'+['prev','play','next'].map(n=>'<button id="'+n+'" aria-label="'+n+'">'+ico(n)+'</button>').join('')+'</div></div>'+['dark','sun','screen','wifi','town','bolt'].map(n=>'<button class="glass tile '+(n==='wifi'?'on':'')+'" data-mode="'+n+'" aria-label="'+({town:'Pebblewick',bolt:'Volt',sun:'Day or night',screen:'Desktop and Dock',dark:'Eclipse wallpaper',wifi:'Wi-Fi'})[n]+'">'+ico(n)+'</button>').join('')+wide('moon','Focus','Off')+slider('sun','Display',80)+slider('sound','Sound',62)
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
function setScene(n,v){
if(vready){el('silk').style.opacity=n?0:1;el('skyglow').style.visibility=n?'hidden':'visible'}if(v&&!pet){voltFree=false;placeCompanion()}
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
if(b.id==='scaleBar'){zoom=.64+n*.0072;cancelAnimationFrame(zoom9);zoom9=requestAnimationFrame(()=>{size();placeCompanion()})}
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
wh=full?h-(vready&&['Smart hide','Auto-hide'].includes(mode9)?0:dh)-55:Math.min(h-dh-65,win===9?465:ww*.54)
b.style.width=ww+'px';b.style.height=wh+'px'
let hero=b.querySelector('.hero');if(hero)hero.style.fontSize=ww*(win===8?.164:.079)+'px'
position((w-ww)/2,full?(w<620?48:41):Math.max(w<620?48:41,(h-wh-dh)/2))
}
function launch(i,force=false){
if(!touring&&!force&&win!==i)rememberState('Before '+names[i]);
if(touring&&!force)return
if(vready&&i!==4)history9=[i,...history9.filter(j=>j!==i)].slice(0,7)
openPanel()
if(i===4){playerVisible=true;playing=true;running.add(4);media();react('music',2500);island9('music',true);return}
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
const b=a.firstChild,r=b.getBoundingClientRect(),cx=apps[win].b.hidden?startTile.x:apps[win].x,cy=h-25,n=genie?26:1,band=r.height/n,root=D.createElement('div')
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
D.onpointerdown=e=>{if(touring){if(!e.target.closest('[data-go=tour]'))stopTour();return}if(!e.target.closest('.pop,nav,#mini,#dock .app,#notch,#bubble9'))openPanel()}
D.onclick=e=>{
let key=e.target.closest('[data-go]')?.dataset.go
if(!key)return
if(key==='tour'){play9();return}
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
if(e.target.closest('input:not([type=range]),textarea,select')&&wide9&&e.key!=='Escape')return;if(e.key==='Escape'&&wide9){shrink9();return}
if(e.key==='Escape'&&session.classList.contains('expanded')){expandSession(false);return}
if(e.key==='Escape'){if(touring)stopTour();else if(active)openPanel();else minimize();return}
if(touring)return
if((e.ctrlKey&&e.key.toLowerCase()==='k')||(e.altKey&&e.code==='Space')){e.preventDefault();openPanel(active==='spot'?'':'spot');return}
if(active==='spot'){
if(e.key==='Enter'){e.preventDefault();if(!e.repeat)accept(choice)}
if(e.key.startsWith('Arrow')&&matches.length){e.preventDefault();choose((choice+matches.length+(e.key==='ArrowDown'?1:-1))%matches.length)}
return
}
if(e.ctrlKey||e.altKey||e.metaKey||e.repeat)return;let key=e.key.toLowerCase();if(key==='w'){openPanel(active==='spaces'?'':'spaces');return}if(key==='r'){spaceTab=1;openPanel('spaces');return}if(key==='d'){openPanel('pods');return}if(key==='n'){openPanel('hub');return}if(key==='t')play9();if(key==='g')switchEdge();if(key==='f'){openPanel();toggleFocus(!focus)}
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
finish.innerHTML='<div class=heading>Glass finish<small>'+finishes[styleIndex][0]+'</small></div><div class=swatches>'+finishes.map(([n,b,s,a,c],i)=>'<button class="'+(styleIndex===i?'selected':'')+'"><i style="background:radial-gradient(ellipse 85% 138% at 92% 122%,'+a+',transparent 65%),linear-gradient(142deg,'+a+', '+c+' 52%)">'+(i===styleIndex?'✓':'')+'</i>'+n+'</button>').join('')+'</div><hr><div class=row>Album colour'+switcher('colourOn',ambience,'Album colour')+'</div><div class=row>Wave motion'+switcher('waveOn',waves,'Wave motion')+'</div><div class=row>Island artwork'+switcher('miniOn',showCover9,'Island artwork')+'</div>'
$$('.swatches button').forEach((b,i)=>b.onclick=()=>setFinish(i))
el('colourOn').onclick=()=>{ambience=!ambience;renderFinish()}
el('waveOn').onclick=()=>{waves=!waves;renderFinish()}
el('miniOn').onclick=()=>{showCover9=!showCover9;lastIcon9='';icon9();layout9();renderFinish()}
}
let startPage=0,files=[]
paths.tray='M3 8l3-5h12l3 5v12H3zM3 12h5l2 3h4l2-3h5'
paths.file='M5 3h10l4 4v14H5zM14 3v6h5m-10 4h6m-6 4h4'
paths.close='M6 6l12 12m0-12L6 18'
paths.dock='M5 19h14M12 3v12m-5-5 5 5 5-5'
Object.assign(paths,{
  sleep9:'M20.7 14A9.1 9.1 0 0 1 10 3.3a9 9 0 1 0 10.7 10.7Z',
  hibernate9:'M3 8h5l-5 7h5M10 4h5l-5 7h5M11 15v3h10V9h-3M9 21h10',
  off9:'M12 2v10M6.7 5.3a9 9 0 1 0 10.6 0',
  reboot9:'M4 10a8.25 8.25 0 1 1 2.15 8.1M4 4v6h6',
  locked9:'M6 10h12q2 0 2 2v7q0 2-2 2H6q-2 0-2-2v-7q0-2 2-2M7.5 10V7a4.5 4.5 0 0 1 9 0v3M12 14v3',
  out9:'M10 3H5q-2 0-2 2v14q0 2 2 2h5M9 12h12M16 7l5 5-5 5',
  switch9:'M4 20c0-3 2-5 6-5s6 2 6 5M14 7a4 4 0 1 1-8 0 4 4 0 1 1 8 0M17 6h5m-2-2 2 2-2 2M22 12h-5l2-2m-2 2 2 2',
  up9:'m6 15 6-6 6 6'
})
const ops9={
sleep:['Sleep','sleep9'],hibernate:['Hibernate','hibernate9'],
off:['Shut down','off9','Windows will close your apps and turn off this PC. Save your work first.'],
restart:['Restart','reboot9','Windows will close your apps and restart this PC. Save your work first.'],
lock:['Lock','locked9'],switch:['Switch user','switch9'],
logout:['Sign out','out9','Windows will close your apps and sign you out. Save your work first.']}
const menu9={power:['sleep','hibernate','off','restart'],user:['switch','logout']}
const start9=$('nav [data-go=menu]')
start9.setAttribute('aria-label','Start');start9.setAttribute('aria-controls','menu')
start9.setAttribute('aria-expanded','false')
let state9='',pending9=''
function mount9(){
  state9='';pending9=''
  const main=D.createElement('div');main.id='startMain'
  while(menu.firstChild)main.append(menu.firstChild)
  menu.append(main)
  menu.insertAdjacentHTML('beforeend','<div class=pFoot><button id=user9 aria-label="Hakimi, account options" aria-haspopup=menu aria-expanded=false aria-controls=pPanel9><span aria-hidden=true class=profile9>HA</span>Hakimi'+ico('up9')+'</button><button id=lock9 aria-label="Lock" title="Lock">'+ico('locked9')+'</button><button id=power9 aria-haspopup=menu aria-expanded=false aria-controls=pPanel9>'+ico('off9')+'Power</button></div><div id=pVeil></div><div id=pPanel9 class=pPanel inert></div><div id=pLive role=status></div>')
  for(let k of ['user','power']) el(k+'9').onclick=()=>state9===k?close9():pop9(k)
  el('lock9').onclick=()=>simulate9('lock')
  el('pVeil').onclick=()=>close9()
  $$('#menu .tabs button').forEach((b,i)=>{b.setAttribute('aria-pressed',String(startPage===i));b.onclick=()=>{startPage=i;renderStart();$$('#menu .tabs button')[i].focus({preventScroll:true})}})
}
function close9(refocus=true){
  if(!state9)return
  let k=state9;state9='';pending9=''
  el('startMain').inert=false;menu.querySelector('.pFoot').inert=false
  el('pVeil').classList.remove('on')
  el('pPanel9').classList.remove('on');el('pPanel9').inert=true
  el(k+'9').setAttribute('aria-expanded','false')
  if(refocus)el(k+'9').focus({preventScroll:true})
}
function focus9(id){el(id)?.focus({preventScroll:true})}
function pop9(k,selected=menu9[k][0]){
  close9(false);state9=k
  let p=el('pPanel9');p.className='pPanel'+(k==='user'?' left9':'')
  p.setAttribute('role','menu');p.setAttribute('aria-label',k==='power'?'Power':'Account')
  p.removeAttribute('aria-describedby')
  p.innerHTML=menu9[k].map(n=>(n==='off'?'<hr role=separator>':'')+'<button id="op9'+n+'" role=menuitem class=pLine data-command="'+n+'" tabindex=-1>'+ico(ops9[n][1])+ops9[n][0]+'</button>').join('')
  p.querySelectorAll('button').forEach(b=>b.onclick=()=>request9(b.dataset.command))
  el('startMain').inert=true;el('pVeil').classList.add('on')
  el(k+'9').setAttribute('aria-expanded','true');p.inert=false
  void p.offsetWidth;p.classList.add('on');focus9('op9'+selected)
}
function request9(n){
  let [label,symbol,warning]=ops9[n]
  if(!warning){simulate9(n);return}
  menu.querySelector('.pFoot').inert=true;pending9=n;let p=el('pPanel9')
  p.className='pPanel check9 on';p.setAttribute('role','dialog');p.setAttribute('aria-label',label+'?');p.setAttribute('aria-describedby','explain9')
  p.innerHTML='<h3>'+ico(symbol)+label+'?</h3><p id=explain9>'+warning+'<br><span style="opacity:.8;font-size:11.5px">Preview only. Your PC will stay on.</span></p><div class=checks><button id=no9>Cancel</button><button id=yes9>'+label+'</button></div>'
  el('no9').onclick=()=>pop9(state9,n)
  el('yes9').onclick=()=>simulate9(n)
  focus9('no9')
  if(!soft)p.animate([{opacity:.45,transform:'translateY(5px) scale(.985)'},{opacity:1,transform:'none'}],{duration:170,easing:'ease-out'})
}
function simulate9(n){
  close9(false);openPanel();start9.focus({preventScroll:true})
  notice(ops9[n][0]+' preview · No changes made')
}
function fromSearch9(k,n){
  openPanel('menu');pop9(k,n)
}
D.addEventListener('keydown',e=>{
  if(active!=='menu'||touring)return
  function consume(){e.stopImmediatePropagation();e.preventDefault()}
  if(e.key==='Escape'){consume();if(pending9)pop9(state9,pending9);else if(state9)close9();else{openPanel();start9.focus({preventScroll:true})}return}
  if(!state9){
    if(e.key==='Tab'){let bs=[...menu.querySelectorAll('#startMain button,#startMain a,.pFoot button')].filter(b=>b.getClientRects().length&&!b.disabled);let i=bs.indexOf(D.activeElement);if(i<0||i===0&&e.shiftKey||i===bs.length-1&&!e.shiftKey){consume();bs[e.shiftKey?bs.length-1:0].focus()}}
    return
  }
  if(e.repeat&&['Enter',' '].includes(e.key)){consume();return}
  if(!['Tab','ArrowDown','ArrowUp','Home','End','ArrowRight','ArrowLeft'].includes(e.key)){if(e.key.length===1||e.key==='Enter') e.stopImmediatePropagation();return}
  consume()
  if(e.key==='Tab'&&!pending9){close9();return}
  const bs=[...el('pPanel9').querySelectorAll('button')],i=bs.indexOf(D.activeElement),len=bs.length
  const prev=e.shiftKey||['ArrowUp','ArrowLeft'].includes(e.key)
  const to=e.key==='Home'?0:e.key==='End'?len-1:(i+len+(prev?-1:1))%len
  bs[to].focus()
},true)

function renderStart(){
let s=['Pinned','File Shelf','Scenes']
menu.innerHTML='<button class=startfind data-go=spot>'+ico('spot')+'Search or type a command <small>Ctrl K</small></button><div class=tabs>'+s.map((n,i)=>'<button class="'+(i===startPage?'sel':'')+'">'+n+(i===1&&files.length?'  ·  '+files.length:'')+'</button>').join('')+'</div><div id=contents7></div>'
mount9()

let box=el('contents7')
menu.querySelector('.tabs').insertAdjacentHTML('beforebegin','<div class="startStrip"><button data-go="library9">All apps '+ico('right9')+'</button><button data-go="recents9">Recent '+ico('right9')+'</button><button data-go="spaces">Spaces '+ico('right9')+'</button></div>')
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
for(let [i,n] of ['Eclipse','Pebblewick Day','Pebblewick Night'].entries()){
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
let word=q.replace(/[ -]/g,'')
let op={power:'sleep',sleep:'sleep',hibernate:'hibernate',restart:'restart',shutdown:'off',signout:'logout',switchuser:'switch'}[word]
if(typeof op==='string')return [word==='power'?'Power options':'Show '+ops9[op][0],'Start',()=>fromSearch9(menu9.power.includes(op)?'power':'user',op),ops9[op][1]]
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
let voltFree=false,returnTime=0;function placeCompanion(){if(voltFree||moving?.pet)return;vs=w<700?85:106;let left=(w-maskw-extra)/2;putVolt(Math.max(0,left-vs-6),left<vs+12?h-dh-vs-5:h-vs-2)}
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
if(i<0&&target>=0&&e.clientY>h-dh-12)i=visible9[target]?.idx??-1
if(i<0)return
e.preventDefault();volume(i,levels[i]-Math.sign(e.deltaY)*4)
},{passive:false})
let lastPlot=-100,lastSync=0
function stepMusic(t,dt){
if(volumeIndex>=0){let o=apps[volumeIndex];mixer.style.transform='translate3d('+clamp(o.x,145,w-145)+'px,'+(o.y-h-u*o.s-13)+'px,0) translateX(-50%)'}
let width=clamp(w-maskw-2.7*u-25,80,248)
if(miniWidth!==width){miniWidth=width;mini.classList.toggle('tiny',width<214);dirty=true}
trayGoal=0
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
let i=Math.min(visible9.length-2,Math.floor(pivot)),c=mix(visible9[i].x,visible9[i+1].x,pivot-i)-barLeft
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
if(vready)queueMicrotask(()=>{if(yes&&!wide9)island9('timer',false);else if(!yes&&current9==='timer')island9('music',false)})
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
}else{react('wake_up',1200);}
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
const showcase={name:'Tide One',kind:'Headphones',id:'demo-tide'}
sources.unshift(showcase)
const turnViews=/* see fixtures/TideOne */[]
const card=el('listenToast'),view=el('showroom'),art10=el('toastArt'),audioKey=$('nav [data-go=pods]')
let liveId='',simId=showcase.id,lastScan=0,inventory=null,changeTicket,hideId,currentCard=null,chosenClipId,drag10=null
let scene10=0,spin10=0,spin11=0,initialListen=true,primed=false
function get10(){return example?sources.find(o=>o.id===simId):outs.find(o=>o.id===liveId)}
function front10(dev){return dev?.route?'Default output':dev?.calls?'Calls':'Available'}
function frame10(img,i){
 i=((Math.round(i)%72)+72)%72
 if(img.dataset.frame!==String(i)){img.src=turnViews[i];img.dataset.frame=i+''}
}
function spinProduct(box,popup,go=true){
 let img=D.createElement('img');img.alt='Tide One demonstration headphones';img.draggable=false;box.replaceChildren(img)
 if(popup)cancelAnimationFrame(spin11);else{cancelAnimationFrame(spin10);scene10=0}
 frame10(img,0);if(!go)return
 const born=performance.now()
 function next(t){
  if(!img.isConnected||D.hidden||(!popup&&active!=='pods')||(popup&&!card.classList.contains('open')&&!el('media9').contains(img)))return
  let p=clamp((t-born)/(popup?2160:2610)),i=72*(p-Math.sin(2*Math.PI*p)/(2*Math.PI))
  frame10(img,i);if(!popup)scene10=i
  if(p<1){if(popup)spin11=requestAnimationFrame(next);else spin10=requestAnimationFrame(next)}
 }
 next(born)
}
function nudge10(i){cancelAnimationFrame(spin10);scene10=i;if(view.firstChild)frame10(view.firstChild,i)}
view.onpointerdown=e=>{if(view.hidden)return;view.setPointerCapture(e.pointerId);drag10=[e.clientX,scene10];nudge10(scene10);e.stopPropagation()}
view.onpointermove=e=>{if(drag10)nudge10(drag10[1]+(e.clientX-drag10[0])*.29)}
view.onlostpointercapture=view.onpointercancel=view.onpointerup=()=>{drag10=null}
view.onkeydown=e=>{if(['ArrowLeft','ArrowRight'].includes(e.key)){e.preventDefault();nudge10(scene10+(e.key==='ArrowRight'?2:-2))}}
view.tabIndex=0;view.setAttribute('aria-label','Rotate Tide One with left and right arrows')
function closeAudio10(){
 clearTimeout(hideId);card.classList.remove('open');card.inert=true;cancelAnimationFrame(spin11)
 art10.querySelector('video')?.pause();currentCard=null
}
function scheduleClose10(){
 clearTimeout(hideId)
 if(!card.matches(':hover')&&!card.contains(D.activeElement))hideId=setTimeout(closeAudio10,4800)
}
card.onpointerenter=card.onfocusin=()=>clearTimeout(hideId)
card.onpointerleave=card.onfocusout=()=>setTimeout(scheduleClose10,0)
el('listenClose').onclick=()=>{closeAudio10();audioKey.focus({preventScroll:true})}
el('listenView').onclick=()=>{
 if(!currentCard)return
 example=currentCard.demo
 if(example)simId=currentCard.d.id
 else liveId=outs.some(o=>o.id===currentCard.d.id)?currentCard.d.id:outs[0]?.id||''
 closeAudio10();openPanel('pods');el('closePods').focus({preventScroll:true})
}
D.addEventListener('keydown',e=>{if(e.key==='Escape'&&currentCard){e.stopImmediatePropagation();closeAudio10();audioKey.focus({preventScroll:true})}},true)
function toast10(d,event,demo=false){
if(vready){device9=d;simulated9=demo;if(!active&&!quiet9&&!callAt9&&!D.activeElement.closest('textarea,input')){island9('device',true);react('look_up',1900);autoclose9(4800)}else if(active==='pods')paintDevice();return}
 if(!d||D.hidden||touring)return
 if(active==='pods'&&!demo){el('listenSpeak').textContent=event+' · '+d.name;return}
 if(active||el('session')?.classList.contains('expanded'))return
 currentCard={d,demo};card.inert=false;card.classList.add('open')
 let eventText=el('listenEvent');eventText.classList.toggle('demo',demo);eventText.textContent=demo?'Demo connection':event
 el('listenName').textContent=d.name
 el('listenSub').textContent=demo?'Connected · '+d.kind:front10(d)+' · '+d.kind
 el('listenSpeak').textContent=eventText.textContent+' · '+d.name
 art10.replaceChildren();let src=clips.get(d.id)
 if(src&&!soft){
  let video=D.createElement('video');video.muted=true;video.playsInline=true;video.src=src;art10.append(video)
  video.play().catch(()=>{if(video.isConnected)art10.innerHTML=glyph(d.kind)})
 }else if(d===showcase)spinProduct(art10,true,!soft)
 else art10.innerHTML=glyph(d.kind)
 if(!soft)art10.animate([{transform:'scale(.88)',opacity:.1},{transform:'none',opacity:1}],{duration:365,easing:'cubic-bezier(.21,.92,.28,1)'})
 scheduleClose10()
}
function group10(rows){
 let data=rows.filter(o=>o.kind==='audiooutput'&&o.label.trim()&&o.deviceId)
 const normal=o=>({id:'browser:'+o.deviceId,name:o.label.trim(),kind:mediaKind(o.label),group:o.groupId,route:false,calls:false})
 let list=data.filter(o=>!['default','communications'].includes(o.deviceId)).map(normal)
 for(let alias of data.filter(o=>['default','communications'].includes(o.deviceId))){
  let match=list.filter(d=>d.group&&d.group===alias.groupId)
  let item=match.length===1?match[0]:null
  if(!item){
   item=normal(alias);item.id+=':'+alias.label
   list.push(item)
  }
  if(alias.deviceId==='default')item.route=true
  else item.calls=true
 }
 return list.sort((a,b)=>Number(b.route)-Number(a.route)||Number(b.calls)-Number(a.calls))
}
async function scan(reason='refresh'){
 let id=++lastScan,rows=[],ok=true,why=''
 try{
  if(!navigator.mediaDevices?.enumerateDevices)throw Error()
  rows=group10(await navigator.mediaDevices.enumerateDevices())
  if(!rows.length)why='Device names are hidden here. Check Windows Sound for all outputs.'
 }catch{ok=false;why='This browser cannot list audio outputs. Open Windows Sound to check your headset.'}
 if(id!==lastScan)return
 if(vready&&!simulated9&&device9&&!rows.some(o=>o.id===device9.id)){device9=null;if(current9==='device')island9('music',false)}
 let old=inventory,was=old?.find(o=>o.route),def=rows.find(o=>o.route)
 let next=rows.find(o=>!old?.some(d=>d.id===o.id))
 let delta=def&&(def.id!==was?.id||def.name!==was?.name)
 let focus=delta?def:next||def||rows[0]
 const changed=JSON.stringify(outs)!==JSON.stringify(rows)||why!==scanMessage
 scanMessage=why;outs=rows
 if(ok)inventory=rows
 let named=rows.find(o=>o.kind!=='Audio output')
 let now=def||named||rows[0]
 audioKey.classList.toggle('audioHere',!!named)
 audioKey.title=now?front10(now)+' · '+now.name+' · D':'Audio devices · D'
 audioKey.setAttribute('aria-label',audioKey.title)
 if(now)audioKey.innerHTML=glyph(now.kind);else audioKey.innerHTML=ico('pods');let key9=$('#nr9 [data-v=devices]');if(key9){key9.title=audioKey.title;key9.setAttribute('aria-label',audioKey.title);key9.innerHTML=now?glyph(now.kind):ico('phones')}
 if(!rows.some(d=>d.id===liveId)||delta||next)liveId=focus?.id||''
 if(initialListen){
  initialListen=false
  if(!active&&!primed)example=!rows.length
 }else if(changed&&ok&&rows.length&&(next||delta)&&reason!=='open'){
  example=false
  if(currentCard)closeAudio10()
  toast10(focus,delta?'Output changed':'Output available')
 }else if(currentCard&&!currentCard.demo&&!rows.some(o=>o.id===currentCard.d.id))closeAudio10()
 if(active==='pods'&&(!example||reason==='manual')&&(changed||reason==='manual'))paintDevice()
 if(reason==='manual')notice(rows.length?rows.length+' named output'+(rows.length===1?'':'s'):'No named outputs exposed')
}
function paintDevice(){
 const d=get10(),sim=d===showcase,src=clips.get(d?.id)
 cancelAnimationFrame(spin10)
 for(const [key,on] of [['examples',example],['detected',!example]]){
  el(key).classList.toggle('marked',on);el(key).setAttribute('aria-pressed',String(on))
 }
 let list=example?sources:outs,box=el('devices');box.replaceChildren()
 list.forEach(dev=>{
  let b=D.createElement('button');b.innerHTML=glyph(dev.kind)
  b.append(D.createTextNode(dev.name));let tag=D.createElement('span');tag.className='tag';tag.textContent=example?dev===showcase?'360° demo':dev.kind:front10(dev)
  b.append(tag);b.classList.toggle('selected',dev===d);b.setAttribute('aria-pressed',String(dev===d))
  b.onclick=e=>{if(example)simId=dev.id;else liveId=dev.id;paintDevice();if(!e.detail)box.querySelector('.selected')?.focus({preventScroll:true})};box.append(b)
 })
 box.hidden=!list.length
 let curr=box.querySelector('.selected')
 if(curr)box.scrollTop=Math.max(0,curr.offsetTop-box.offsetTop-45)
 el('stageTag').classList.toggle('demo',example)
 el('stageTag').textContent=example?'Demo':d?front10(d):'Browser'
 el('modelName').textContent=d?.name||'No named output'
 el('modelInfo').textContent=!d?'Try Refresh or open Windows Sound.':src?'Local clip · This session':sim?'Over-ear headphones · Drag to rotate':example?d.kind+' · Sample device':d.kind+' · Browser output'
 el('readout').textContent=example?(sim?'Test the pop-up with this original demo model.':/airpods/i.test(d.name)?'Load the original Apple setup clip for this model.':'Load a matching product clip to see it here.'):scanMessage||'Only browser-visible outputs appear here. No microphone access is requested.'
 el('pairActions').hidden=!d
 el('importReel').textContent=src?'Replace clip':'Load clip'
 el('arrive').innerHTML=ico('play')+(example?'Try connection':'Show preview')
 el('turn').hidden=view.hidden=!sim||!!src
 el('noReel').hidden=!!src||sim
 el('devGlyph').innerHTML=glyph(d?.kind||'Audio output')
 reel.pause();reel.hidden=!src
 if(src){
  reel.src=src;reel.controls=true
  if(!soft)reel.play().catch(()=>{})
 }else{
  reel.removeAttribute('src');reel.load()
  if(sim)spinProduct(view,false,!soft)
 }
}
reel.onerror=()=>{
 if(!reel.hasAttribute('src')||!get10())return
 let id=get10().id
 if(reel.getAttribute('src')!==clips.get(id))return
 URL.revokeObjectURL(clips.get(id));clips.delete(id);paintDevice()
 el('readout').textContent='This clip could not play. Choose an H.264 MP4 or WebM.'
}
el('examples').onclick=()=>{example=true;paintDevice()}
el('detected').onclick=()=>{example=false;paintDevice();scan('open')}
el('rescan').onclick=()=>{example=false;scan('manual')}
el('closePods').onclick=()=>{openPanel();audioKey.focus({preventScroll:true})}
el('importReel').onclick=()=>{chosenClipId=get10()?.id;clipFile.click()}
clipFile.onchange=()=>{
 let d=get10(),f=clipFile.files[0];clipFile.value=''
 if(!f)return
 if(d?.id!==chosenClipId||!d){notice('Output changed. Choose the device again.');return}
 if(clips.has(d.id))URL.revokeObjectURL(clips.get(d.id))
 clips.set(d.id,URL.createObjectURL(f));paintDevice()
}
el('turn').onclick=()=>spinProduct(view,false,true)
el('arrive').onclick=()=>{let d=get10();if(!d)return;openPanel();toast10(d,'Output preview',example)}
function queue10(){clearTimeout(changeTicket);changeTicket=setTimeout(()=>scan('event'),320)}
navigator.mediaDevices?.addEventListener?.('devicechange',queue10)
D.addEventListener('visibilitychange',()=>{if(!D.hidden)queue10();else closeAudio10()})
W.addEventListener('focus',queue10)
D.addEventListener('pointerdown',()=>{primed=true},{capture:true,once:true})
const nativePages=[['sound','Sound','sound'],['music','Volume mixer','apps-volume'],['bt','Bluetooth','bluetooth'],['wifi','Wi-Fi','network-wifi'],['sun','Display','display'],['mic','Microphone','privacy-microphone'],['bell','Notifications','notifications'],['moon','Focus','quiethours'],['screen','Taskbar','taskbar'],['power','Power','powersleep'],['file','Clipboard','clipboard'],['dark','Colours','colors']]
function hubPaint(){
hub.innerHTML='<div class=title8><h3>Windows settings</h3><small>System links</small></div><div class=grid8>'+nativePages.map(([ic,name,link])=>'<a href="ms-settings:'+link+'">'+ico(ic)+name+'</a>').join('')+'</div><p class=note8>Opens Settings on Windows. Your browser may ask first. Sliders inside this preview affect the demo only.</p><div class=links8>'+action('pods','Audio devices','Devices')+action('cc','Demo controls','Preview controls')+'</div>'
}
let places=[['Studio','Code & research',0,0,true,[3,2,7]],['Cinema','Low light',0,2,false,[1,4]],['Gaming','Quiet desktop',0,2,false,[5,4]],['Focus','25 minutes',2,4,true,[6,3]],['After Hours','Lanterns & music',2,7,true,[4,5]],['Morning','The 7 am Post',1,1,true,[0,8]],['Presentation','Hide distractions',0,0,false,[2,6]]]
function rememberState(title){
let st={title,scene,pet,styleIndex,workspace,playing,playerVisible,track,wx,wy,ww,wh,collapsed,win,focus,weather,mag,zoom,full}
let last=snapshots[0];if(last&&Object.keys(st).every(k=>k==="title"||last[k]===st[k]))return
snapshots.unshift(st);if(snapshots.length>6)snapshots.pop()
}
function setAtmos(i){
el('rain9').classList.toggle('sprinkle',i>1);if(i>1)react('sleep',3600)
weather=i
let colours=['transparent','linear-gradient(#ffb47b20,#fcaa5d2b)','linear-gradient(#366d9d39,#1b345444)','linear-gradient(#1a264e50,#131e4e5e)']
el('weather8').style.background=colours[i];setFinish([scene===1?1:0,7,4,5][i])
if(i===3)react('look_up',1800)
}
function useSpace(i){
if(vready){D.body.classList.toggle('quiet9',[1,2,6].includes(i));quiet9=i===1||i===2||i===6}
rememberState('Before '+places[i][0]);openPanel();let [n,d,p,f,v]=places[i]
workspace=n;setScene(p,v);setAtmos(0);setFinish(f);toggleFocus(i===3);playing=playerVisible=i===4;track=i===4?1:0;media()
if(i===2||i===1||i===6){if(win>=0&&!collapsed)minimize()}
if(i===0)launch(3,true)
if(i===4)island9("music",false);if(i===5)react('read',4000)
notice(n+'  ·  '+d)
}
function restore8(s){
openPanel();setScene(s.scene,s.pet);setAtmos(s.weather);setFinish(s.styleIndex);workspace=s.workspace;quiet9=["Presentation","Cinema","Gaming"].includes(workspace);D.body.classList.toggle("quiet9",quiet9);playing=s.playing;playerVisible=s.playerVisible;track=s.track;mag=s.mag;zoom=s.zoom;size();media()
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
if(pet)drawVolt(t);if(vready)sync9(t)
if(playing){progress=(progress+dt/212)%1;if(active==='cc')$('#pos i').style.width=progress*100+'%'}
requestAnimationFrame(loop)
}
let pending
function init(){if(!innerWidth||!innerHeight)return;size();voltFree=false;placeCompanion();if(detached)reposition(fx,fy);if(win>=0)resizeWindow();clearTimeout(pending);pending=setTimeout(wallpaper,60)}
let heldE=0,current9='music',device9=null,simulated9=true,quiet9=false,history9=[3,0,2],last9=0,lastSong9='',lastIcon9='',job9=0,begin9=0,kind9='download',callAt9=0,mute9=false,outputVolume9=64,close9Timer,ring9=0,menuX9=10,entered9=0,mode9='Float',gallery9=[],tour9=0
const shell9=$('nav'),el9=(str)=>D.body.insertAdjacentHTML('beforeend',str)
const newPath={
grid9:'M3 5h18v14H3zM10 5v14M3 10h7',
right9:'m9 6 6 6-6 6',down9:'m6 9 6 6 6-6',exit9:'M6 6l12 12M6 18 18 6',
stack9:'M3 7h7l2 2h9v11H3zM5 4h6l2 2h6',
stop9:'M6 6h12v12H6z',cast9:'M8 15H3V4h18v11h-5M7 21l5-6 5 6z',
tel9:'M4 4l4-1 3 5-2 3c1 2 2 3 4 4l3-2 5 3-1 4c-6 4-20-10-16-16Z',
timer9:'M9 2h6M12 2v3M19 7l2-2M12 9v5l3 1M20 13.5A8 8 0 1 1 4 13.5a8 8 0 1 1 16 0Z',
get9:'M12 3v12m-5-5 5 5 5-5M4 16v4h16v-4',
shot9:'M3 8V4h5m8 0h5v4m0 8v4h-5M8 20H3v-4M7 9h10v6H7z',
sun9:'M16 12a4 4 0 1 1-8 0 4 4 0 1 1 8 0M12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.4 1.4M17.6 17.6 19 19M19 5l-1.4 1.4M6.4 17.6 5 19',
cloud9:'M7 18h11a4 4 0 1 0-.5-8A6 6 0 0 0 6 10a4 4 0 0 0 1 8',
usb9:'M9 3h6v6H9zM7 9h10v12H7zM12 15v3',
copy9:'M8 8h12v13H8zM5 16H3V3h12v2',
dots9:'M4 12h.1m7.8 0h.1m7.8 0h.1',
game9:'M7 6h10c5 0 7 14 3 13l-5-4H9l-5 4C0 19 2 6 7 6ZM7 9v4m-2-2h4m6-1h.1m2.9 2h.1',
mouse9:'M5 9a7 7 0 1 1 14 0v6a7 7 0 0 1-14 0ZM12 6v4',
key9:'M2 5h20v14H2zM6 9h.1m3.9 0h.1m3.9 0h.1m3.9 0h.1M7 14h10',
volt9:'M14 2 4 14h7l-1 8 10-13h-7z',
plus9:'M4 12h16M12 4v16',
shuffle9:'M4 6h3c4 0 6 12 10 12h3m-3-3 3 3-3 3M4 18h3c1 0 2-1 3-2.5M14 8c1-1.5 2-2 3-2h3m-3-3 3 3-3 3',
repeat9:'M4 12V9q0-4 4-4h10m-3-3 3 3-3 3m5 4v3q0 4-4 4H6m3 3-3-3 3-3'
}
Object.assign(paths,newPath)
const ui9={
 wifi:'<path d="M1 8a17 17 0 0 1 22 0l-3.2 3.3a12.1 12.1 0 0 0-15.6 0Zm4.6 4.6a10 10 0 0 1 12.8 0l-3.1 3.2a5.4 5.4 0 0 0-6.6 0Zm4.3 4.5a3.2 3.2 0 0 1 4.2 0L12 19.5Z"/>',
 battery:'<rect x="1" y="6" width="19" height="12" rx="3" stroke="currentColor" stroke-width="1.3" opacity=".85" fill="none"/><rect x="3" y="8" width="13" height="8" rx="1.3"/><path d="M21.5 9.4q3 2.6 0 5.2z"/>',
 cc:'<path fill-rule="evenodd" d="M6 2.5h12a4.4 4.4 0 0 1 0 8.8H6a4.4 4.4 0 0 1 0-8.8Zm.4 1.9a2.5 2.5 0 1 0 0 5 2.5 2.5 0 1 0 0-5Z"/><rect x="2.4" y="14" width="19.2" height="7.5" rx="3.7" fill="none" stroke="currentColor" stroke-width="1.6"/><circle cx="17.6" cy="17.7" r="2.25"/>',
 play:'<path d="M6 4Q6 1.7 8 3l13 8q1.5 1 0 2L8 21q-2 1.3-2-1Z"/>',
 pause:'<rect x="5" y="3" width="5" height="18" rx="1.5"/><rect x="14" y="3" width="5" height="18" rx="1.5"/>',
 next:'<path d="M2 6q0-2 2-.7l8 5V6q0-2 2-.7l9 6q1 .7 0 1.4l-9 6q-2 1.3-2-.7v-4.3l-8 5q-2 1.3-2-.7Z"/>',
 speaker:'<path d="M3 9h4l5-4v14l-5-4H3z"/><path d="M16 9q3 3 0 6m3-9q6 6 0 12" fill="none" stroke="currentColor" stroke-linecap="round" stroke-width="1.6"/>',
 bell9:'<path d="M6 10c0-9 12-9 12 0v4l2 3H4l2-3Z" fill="none" stroke="currentColor" stroke-width="1.6"/><rect x="10" y="19" width="4" height="2" rx="1"/>'
}
function mark9(n){return ui9[n]?'<svg aria-hidden="true" viewBox="0 0 24 24" fill="currentColor">'+ui9[n]+'</svg>':n==='prev'?mark9('next').replace('<svg','<svg style="transform:rotate(180deg)"'):ico(n)}
function ib9(key,title,sym,cl=''){return '<button class="'+cl+'" aria-label="'+title+'" title="'+title+'" data-v="'+key+'">'+mark9(sym)+'</button>'}
function bars9(n=7){return '<span class=beat9>'+Array.from({length:n},(_,i)=>'<i style="--i:'+i+';--k:'+(450+((i*317)%290))+'ms"></i>').join('')+'</span>'}
function time9(n){n=Math.max(0,Math.floor(n));return Math.floor(n/60)+':'+String(n%60).padStart(2,'0')}
const little9='<span class=little9></span>'
function setup9(){
 const clock=el('clock'),save=D.createElement('aside')
 save.hidden=true;save.id='old9';D.body.append(save)
 while(shell9.firstChild)save.append(shell9.firstChild)
 shell9.innerHTML='<div id=nl9><button id=desktopName data-v="desktop" title="Desktop menu">'+ico('grid9')+'<b>Desktop</b></button><button data-v=file>File</button><button data-v=view>View</button><button data-v=window>Window</button><button data-v=help>Help</button></div><div id=nr9>'+ib9('music','Now Playing','play','roundPlay9')+ib9('devices','Audio devices','phones')+ib9('power','Battery · sample','battery','batt9')+ib9('wifi','Wi-Fi','wifi')+ib9('spot','Search','spot')+ib9('cc','Control Center','cc')+'</div>'
 el('nr9').append(clock)
 start9.className='app';start9.id='windows9';start9.innerHTML='<svg viewBox="0 0 48 48"><defs><linearGradient id="azure9" x1="0" x2=".6" y2="1"><stop stop-color="#42bcff"/><stop offset=".52" stop-color="#0796ff"/><stop offset="1" stop-color="#0870ee"/></linearGradient></defs><path fill="url(#azure9)" d="M4 4h19v19H4zm21 0h19v19H25zM4 25h19v19H4zm21 0h19v19H25z"/></svg>'
 dock.insertBefore(start9,apps[0].b);dock.insertAdjacentHTML('beforeend','<i id=firstSplit></i>')
 el9('<div id=notch><button id=compact9 aria-label="Expand activities" aria-expanded="false"></button><div id=detail9 inert></div></div><button id=bubble9 aria-label="Secondary activity"></button><div id=hint9 class=glass></div><div id=tray9 class="pop glass tide"></div><div id=event9 class="pop glass tide"></div><div id=stack9 class="pop glass tide"></div><div id=library9 class="pop glass tide"></div><div id=recents9 class="pop glass tide"></div><div id=desktop9 class="pop glass tide"></div><div id=touch9></div><div id=runner9></div>')
}
setup9()
const notch=el('notch'),compact=el('compact9'),detail=el('detail9'),bubble=el('bubble9')
const jobs9={download:['get9','Downloading','Eclipse collection','426 MB'],copy:['copy9','Copied to clipboard','Link copied',''],screen:['shot9','Screenshot saved','Desktop',''],usb:['usb9','External drive','Photo library','Ready'],mouse:['mouse9','Mouse connected','Wireless mouse',''],keys:['key9','Keyboard connected','Wireless keyboard',''],pad:['game9','Controller connected','Wireless gamepad',''],post:['file','The Morning Post','Pebblewick','Fresh from the harbour'],low:['battery','Battery low','Power saver','20% remaining'],mic:['mic','Microphone','Microphone muted',''],volume:['speaker','Volume','Speakers',''],light:['sun9','Brightness','Display','']}
let levels9={volume:68,light:82},down9=0,quietTimer9=0,muted9=false,night9=false,rangeLock9=false
function compactMarkup9(){
 if(quiet9||(!showCover9&&current9==='music')||(current9==='music'&&!playing))return '<span class=idle9></span>'
 if(current9==='timer'&&focus)return ico('timer9')+'<b id=smallTime>'+time9(remaining)+'</b>'
 if(current9==='device'&&device9)return glyph(device9.kind)+'<span class=readyDot></span>'
 if(current9==='call'&&callAt9)return ico('tel9')+'<b id=callTime>'+time9((Date.now()-callAt9)/1000)+'</b>'+bars9(5)
 if(current9==='job'&&job9)return mark9(jobs9[kind9][0])+'<b id=compactJob></b>'
 return '<span class=cover9 style="background-image:'+artworks[track]+'"></span>'+bars9(8)
}
function icon9(){
 const alt=callAt9&&current9!=='call'?'call':focus&&current9!=='timer'?'timer':job9&&kind9==='download'&&current9!=='job'?'job':current9!=='music'&&playing?'music':''
 let k=[track,playing,current9,alt,!!device9,focus,quiet9,kind9,job9>0,!!callAt9].join('/')
 if(lastIcon9!==k){
 lastIcon9=k;compact.innerHTML=compactMarkup9();notch.classList.toggle('idle9',!!quiet9&&!wide9)
 bubble.dataset.v=alt;bubble.innerHTML=alt==='timer'?ico('timer9'):alt==='call'?ico('tel9'):alt==='job'?ico('get9'):bars9(4)
 bubble.classList.toggle('show9',!!alt&&!wide9&&!quiet9)
 notch.classList.toggle('paused9',!playing&&current9==='music');notch.dataset.mode=current9
 }
}
function oldLayout9(){
 let width=wide9?Math.min(w-18,380):(quiet9||(!showCover9&&current9==='music'))?90:w<361?116:w<620?133:154
 let height=wide9?Math.min(h-22,detail.scrollHeight):w<620?36:31
 notch.style.width=width+'px';notch.style.height=height+'px';notch.style.setProperty('--cap9',height+'px')
 let two=bubble.classList.contains('show9')&&!wide9
 notch.style.marginLeft=two?'-20px':'0px';bubble.style.marginLeft=width/2-14+'px'
}
function shrink9(){
 landE();visitE(false);const wideBefore9=wide9; hoverE=false;clearTimeout(tHoverE);if(!['music','call','device','timer','job'].includes(current9))current9=primaryE();clearTimeout(close9Timer);wide9=false;detail.inert=true;compact.inert=false
 notch.classList.remove('wide9');compact.setAttribute('aria-expanded','false')
 if(current9==='device'&&wideBefore9)current9=primaryE();if(current9==='job'&&kind9!=='download')current9=primaryE();if(callAt9&&current9!=='call')current9='call'
 lastIcon9='';icon9();layout9()
 detail.querySelector('video')?.pause();cancelAnimationFrame(spin11)
}
function autoclose9(duration){clearTimeout(close9Timer);if(duration)close9Timer=setTimeout(()=>{if(!notch.matches(':hover')||matchMedia('(pointer:coarse)').matches)shrink9();else notch.addEventListener('pointerleave',()=>autoclose9(1250),{once:true})},duration)}
function oldtabs9(){
 const list=[['music','music','Music'],['device','phones','Headphones'],['timer','timer9','Focus'],['job','get9','Transfer'],['call','tel9','Call'],['events','dots9','Activities']]
 return '<div class=apps9>'+list.map(([k,v,n])=>ib9(k,n,v,k===current9?'active9':'')).join('')+'</div>'
}
function baseActivity(){
 if(current9==='device'){
 let d=device9||showcase,name=d.name,st=simulated9?'Demo connection':front10(d)
 return '<div class=equipment9><div id=media9></div><div><small class=signal9>'+st+'</small><b id=product9></b><span>'+d.kind+'</span><button data-v=devices>Audio devices '+ico('right9')+'</button></div></div><div class=volume9>'+mark9('speaker')+range('level9',outputVolume9,'Volume')+ico('phones')+'</div>'
 }
 if(current9==='timer'){
 return '<div class=focusRow9><div class=clock9>'+ico('timer9')+'</div><div><small>Focus session</small><b id=timerBig>'+time9(remaining)+'</b></div>'+ib9('hold','Pause or resume',paused8?'play':'pause')+ib9('end','End session','exit9')+'</div>'
 }
 if(current9==='call'){
 return '<div class=focusRow9><div class=friend9>HA</div><div><small id=callBig>Demo call</small><b>Haris</b></div>'+ib9('mute',mute9?'Unmute':'Mute','mic',mute9?'active9':'')+ib9('hang','End call','tel9','decline9')+'</div>'
 }
 if(current9==='job'){
 let [sym,lab,name,cap]=jobs9[kind9]
 return '<div class=focusRow9><div class=stamp9>'+mark9(sym)+'</div><div><small>'+lab+'</small><b>'+name+'</b></div><span id=percent9>'+cap+'</span></div>'+(kind9==='download'?'<div class=load9><i id=jobLine></i></div>':Object.hasOwn(levels9,kind9)?range('adjust9',levels9[kind9],lab):'')
 }
 return '<div class=track9><button class=album9 data-v=skip title="Next track" style="background-image:'+artworks[track]+'"></button><div><b>'+songs[track]+'</b><span>Pebblewick</span></div>'+bars9(11)+'</div><div id=seek9><small id=past9></small>'+range('seekTime9',progress*100,'Track position')+'<small id=left9></small></div><div class=transport9>'+ib9('shuffle','Shuffle','shuffle9',shuffle9?'active9':'')+ib9('back','Previous track','prev')+ib9('pause',playing?'Pause':'Play',playing?'pause':'play')+ib9('skip','Next track','next')+ib9('route','Choose output','cast9')+'</div>'
}
let shuffle9=false,showCover9=true
function island9(type,wide=true){
 if(wide&&type==='music'&&!wide9&&!notch.classList.contains('hiddenE'))flightE();else landE()
 if(type==='timer'&&!focus)toggleFocus(true)
 if(type==='job'&&(!job9||kind9!=='download')){job9=1;kind9='download';begin9=Date.now()-heldE<12500?heldE:Date.now();heldE=0}
 if(type==='call'&&!callAt9){resumePlayE=playing;playing=false;media();callAt9=Date.now();mute9=false}
 if(type==='device'&&!device9){device9=outs.find(x=>x.route)||outs[0]||showcase;simulated9=device9===showcase}
 if(type==='device')react('look_up',1700)
 if(type==='events'){panel9('event9');return}
 if(quiet9&&type!=='prefs'&&type!=='more'&&['device','call','job','message'].includes(type)&&!activeTour9){notice('Presentation mode · Preview hidden');return}
 if(current9==='device'&&type!=='device'){cancelAnimationFrame(spin11);detail.querySelector('video')?.pause()}
 if(!wide9&&wide) lastPageE=type
 notch.classList.remove('peekE')
 
 clearTimeout(close9Timer)
 if(active)openPanel()
 current9=type;wide9=wide;entered9=Date.now()
 if(!wide){wide9=false;return shrink9()}
 if(!soft)notch.getAnimations().filter(x=>x.id==='press9').forEach(x=>x.cancel())
 compact.inert=true;detail.inert=false;compact.setAttribute('aria-expanded','true')
 notch.classList.add('wide9')
 detail.innerHTML='<div id=body9>'+activity9()+'</div>'+tabs9()
 if(type==='device'){
 el('product9').textContent=device9.name
 let src=clips.get(device9.id),art=el('media9')
 if(src){let vid=D.createElement('video');vid.muted=true;vid.playsInline=true;vid.src=src;art.append(vid);vid.controls=soft;if(!soft)vid.play().catch(()=>{vid.controls=true})}
 else if(device9===showcase){spinProduct(art,true,!soft);art.onclick=()=>spinProduct(art,true,true)}
 else art.innerHTML=glyph(device9.kind)
 }
 bindE(type);visitE(type==='today');detail.scrollTop=0;if(!soft)el('body9').animate([{opacity:.12,transform:'translateY(-6px) scale(.975)'},{opacity:1,transform:'none'}],{duration:290,easing:'cubic-bezier(.19,.78,.19,1)'})
 lastIcon9='';icon9();layout9();last9=-1;sync9(performance.now())
}
function sync9(t){
 if(t-last9<95&&last9>=0)return;last9=t;stepE()
 const label=el('desktopName').querySelector('b'),nowApp=win>=0&&!collapsed&&win!==8?names[win]:'Desktop';if(label.textContent!==nowApp)label.textContent=nowApp;dockLayout9();const prevKey=lastIcon9;icon9();if(prevKey!==lastIcon9)layout9()
 if(el('smallTime'))el('smallTime').textContent=time9(remaining)
 if(el('timerBig'))el('timerBig').textContent=time9(remaining)
 if(callAt9){let r=time9((Date.now()-callAt9)/1000);if(el('callBig'))el('callBig').textContent='Demo call · '+r;if(el('callTime'))el('callTime').textContent=r}
 if(job9){
 let percent=kind9==='download'?clamp((Date.now()-begin9)/12500)*100:0,txt=kind9==='download'?Math.round(percent)+'%':jobs9[kind9][1]
 if(el('compactJob'))el('compactJob').textContent=kind9==='download'?txt:''
 if(kind9==='download'&&el('jobLine')){el('jobLine').style.width=percent+'%';el('percent9').textContent=percent>=100?'Saved':txt}
 if(percent>=100||kind9!=='download'&&Date.now()-begin9>3450){job9=0;if(heldE&&Date.now()-heldE<12500){job9=1;kind9='download';begin9=heldE}heldE=0;if(percent>=100)react('treasure',2000);if(current9==='job'){if(percent>=100)notice('Eclipse collection · Transfer preview complete');island9(primaryE(),false)}}
 }
 if(!wide9||!['music','lyrics'].includes(current9))return
 let q=el('seekTime9');if(!q)return
 el('past9').textContent=time9(progress*212);el('left9').textContent='−'+time9((1-progress)*212)
 if(!q.matches(':active')){q.value=progress*100;q.style.setProperty('--v',progress*100+'%')}
}
function panel9(id){if(wide9)shrink9();openPanel(active===id?'':id)}
let trayName9='desktop'
function row9(k,n,sym,extra=''){return '<button class=row9 data-v="'+k+'">'+(sym?mark9(sym):'')+n+'<small>'+extra+'</small></button>'}
function tray9(){
 let p=el('tray9'),defs={
 desktop:[['prefs','Notch settings','tuneE'],['spaces','Workspaces','grid9','W'],['appearance','Desktop settings','screen'],['finish','Glass finish','dark'],['wall','Pebblewick','town',scene?'On':'Off'],['pet','Volt','volt9',pet?'On':'Off'],null,['events','Try activities','plus9'],['tour','Play tour','play','T']],
 file:[['library','All apps','grid9'],['recent','Recently opened','timer9'],['shelf','File Shelf','stack9'],['spot','Search','spot','Ctrl K']],
 view:[['finish','Glass finish','dark'],['edge','Dock contour','dock',contour?'On':'Off'],['wall','Pebblewick','town'],['pet','Volt','volt9'],['atmos','Living glass','sun9'],['hide','Dock visibility','down9',mode9]],
 window:[['spaces','Workspaces','grid9'],['rewind','Rewind layout','timer9','R'],['fan','Window previews','screen'],['min','Show desktop','down9']],
 help:[['tour','Play tour','play','T'],['events','Try activities','plus9'],['desktop','Desktop menu','grid9']]
 }
 p.innerHTML=defs[trayName9].map(a=>a?row9(...a):'<hr>').join('')
 p.style.left=clamp(menuX9,8,Math.max(8,w-264))+'px'
}
function event9(){
 el('event9').innerHTML='<div class=title8><h3>Activities</h3><small>Preview</small></div><div class=sample9>'+[['music','Music','music'],['device','Headphones','phones'],['timer','Focus','timer9'],['call','Call','tel9'],['download','Download','get9'],['mic','Mic mute','mic'],['volume','Volume','speaker'],['light','Display','sun9'],['copy','Clipboard','copy9'],['screen','Screenshot','shot9'],['usb','USB drive','usb9'],['pad','Controller','game9'],['keys','Keyboard','key9'],['mouse','Mouse','mouse9'],['low','Low battery','battery'],['post','Daily Post','file']].map(([k,n,s])=>'<button data-v="'+k+'">'+mark9(s)+n+'</button>').join('')+'</div><hr>'+row9('devices','Choose a headset','phones','D')+row9('tour','Play motion tour','play','T')
}
function desktop9(){
 let p=el('desktop9')
 p.innerHTML='<div class=title8><h3>Desktop</h3><small>Live preview</small></div>'+row9('prefs','Notch settings','tuneE')+row9('spaces','Workspaces','grid9',workspace)+row9('wall','Pebblewick','town',scene?'On':'Off')+row9('pet','Volt','volt9',pet?'On':'Off')+row9('atmos','Light and weather','sun9')+row9('finish','Glass finish','dark',finishes[styleIndex][0])+'<hr>'+row9('dockset','Dock settings','dock')+row9('edge','Contour','screen',contour?'On':'Off')+row9('hide','Window overlap','down9',mode9)+'<hr>'+row9('events','Try activities','plus9')+row9('tour','Play tour','play','T')
}
function launchRows9(list){return list.map(j=>'<button class=row9 data-v="run'+j+'">'+icon(j)+names[j]+'</button>').join('')}
function recents9(){el('recents9').innerHTML='<div class=title8><h3>Recent apps</h3><small>This session</small></div>'+launchRows9(history9)+row9('menu','Back to Start','win')}
function library9(){el('library9').innerHTML='<div class=title8><h3>All apps</h3><small>Preview</small></div>'+launchRows9(names.map((_,i)=>i).sort((a,b)=>names[a].localeCompare(names[b])))+row9('menu','Back to Start','win')}
function stack9(){el('stack9').innerHTML='<div class=title8><h3>Explorer</h3><small>Folders</small></div><div class=folders9>'+['Desktop','Documents','Downloads','Pictures'].map((n,i)=>'<button data-v="folder'+i+'">'+icon(0)+n+'</button>').join('')+'</div>'+row9('shelf','File Shelf','stack9')}
let dockTimer9,activeDown9=null
function act9(k,e){
 if(commandE(k,e))return
 if(['file','desktop','view','window','help'].includes(k)){
 const same=k===trayName9;trayName9=k;menuX9=e?.target?.closest('button')?.getBoundingClientRect().left||9
 if(active==='tray9'&&!same)tray9();else panel9('tray9');return
 }
 if(k==='music'||k==='device'||k==='timer'||k==='call'||k==='job'){island9(k,true);return}
 if(k==='tour'){play9();return}
 if(k==='hide'){mode9=['Float','Smart hide','Reserved','Auto-hide'][(['Float','Smart hide','Reserved','Auto-hide'].indexOf(mode9)+1)%4];openPanel();if(win>=0&&full)resizeWindow();notice(mode9+' · Dock');dockLayout9();return}
 if(k==='min'){openPanel();minimize();return}
 if(k==='fan'){openPanel();fanOpen(2);return}
 if(k==='wall'||k==='pet'){openPanel();setScene(k==='wall'?scene?0:2:scene,k==='pet'?!pet:!!(!scene));return}
 if(k==='edge'){openPanel();switchEdge();notice(contour?'Contour':'Straight edge');return}
 if(k==='dockset'){launch(9,true);return}
 if(k==='shelf'){startPage=1;openPanel('menu');return}
 if(k==='menu'){startPage=0;openPanel('menu');return}
 if(k==='shuffle'){shuffle9=!shuffle9;e.target.closest('button').classList.toggle('active9',shuffle9);return}
 if(k==='pause'){if(callAt9){notice('End the demo call to resume music');return}playing=!playing;media();let b=detail.querySelector('[data-v=pause]');b.innerHTML=mark9(playing?'pause':'play');b.ariaLabel=b.title=playing?'Pause':'Play';notch.classList.toggle('paused9',!playing);return}
 if(k==='skip'||k==='back'){track=(track+(k==='skip'?(shuffle9?2:1):2))%3;progress=0;media();island9(current9==='lyrics'?'lyrics':'music');return}
 if(k==='hold'){el('hold8').click();island9('timer');return}
 if(k==='end'){toggleFocus(false);island9('music',false);return}
 if(k==='mute'){mute9=!mute9;island9('call');return}
 if(k==='hang'){callAt9=0;resumeE();return}
 if(k.startsWith('run')){launch(+k.slice(3),true);return}
 if(k.startsWith('folder')){launch(0,true);a.querySelector('.hero').textContent=['Desktop','Documents','Downloads','Pictures'][+k.slice(-1)];return}
 if(jobs9[k]){
 if(job9&&kind9==='download'&&k!=='download')heldE=begin9;kind9=k;job9=1;begin9=Date.now();if(k==='download')heldE=0
 if(k==='mic'){muted9=!muted9;jobs9.mic[2]=muted9?'Microphone muted':'Microphone on'}
 if(k==='post')react('read',4200)
 island9('job');autoclose9(k==='download'?2300:2400);return
 }
 if(k==='spaces'||k==='atmos'||k==='rewind'){spaceTab=k==='atmos'?2:k==='rewind'?1:0;panel9('spaces');return}
 const maps={devices:'pods',route:'pods',wifi:'cc',cc:'cc',spot:'spot',finish:'finish',events:'event9',appearance:'desktop9',recent:'recents9',library:'library9',power:'hub',stack:'stack9'}
 if(maps[k])panel9(maps[k])
}
function dockLayout9(){
 let hide=(mode9==='Smart hide'&&win>=0&&full&&!collapsed||mode9==='Auto-hide')&&!active&&py<h-14&&Date.now()-entered9>800
 dock.classList.toggle('tuck9',hide)
 if(hide)volt.style.visibility='hidden';else volt.style.visibility=''
 el('touch9').style.pointerEvents=hide?'auto':'none'
}
let activeTour9=0,tourTasks9=[]
function endTour9(){activeTour9=0;tourTasks9.forEach(clearTimeout);tourTasks9=[];el('runner9').classList.remove('on9');follow(-500,-500)}
function previousTourE(){
 if(activeTour9){endTour9();return}
 openPanel();endTour9();activeTour9=1
 if(focus)toggleFocus(false);if(win>=0)closeWindow()
 job9=0;callAt9=0;quiet9=false;showCover9=true;track=1;playing=true;media();setScene(0,true);island9('music',false)
 el('runner9').classList.add('on9')
 let seq=[[750,()=>island9('music')],[2700,()=>act9('skip')],[3900,()=>{device9=showcase;simulated9=true;island9('device')}],[6950,()=>island9('timer')],[8130,()=>island9('music',false)],[9300,()=>{startPage=0;openPanel('menu')}],[10850,()=>pop9('power')],[12500,()=>{openPanel();toggleFocus(false);setScene(2,true);react('wing_display',2300)}],[14000,()=>{island9('call')}],[15800,()=>{callAt9=0;island9('music',false);setScene(0,true);endTour9()}]]
 for(let [ms,fn] of seq)tourTasks9.push(setTimeout(fn,ms))
}
function ready9(){
 levels9.light=+el('sunBar').value;levels9.volume=outputVolume9=+el('soundBar').value;vready=true;playing=true;track=1;media();running.delete(8);mode9='Float'
 start9.onclick=()=>{if(active!=='menu')startPage=0}
 el('runner9').innerHTML=ib9('tour','Stop tour','exit9')+'<span></span>'
 el('touch9').onclick=()=>{entered9=Date.now();dockLayout9()}
 D.addEventListener('click',e=>{
 if(e.target.closest('#notch')&&ignore9&&e.detail){e.stopImmediatePropagation();ignore9=false;return}const b=e.target.closest('[data-v]');if(!b)return
 e.stopImmediatePropagation();act9(b.dataset.v,e)
 },true)
 D.addEventListener('pointerdown',e=>{
 if(activeTour9&&!e.target.closest('#runner9'))endTour9()
 if(!e.target.closest('#notch,#bubble9,#revealE')&&wide9)shrink9()
 if(!e.target.closest('#dock'))follow(-900,-100)
 },true)
 D.addEventListener('input',e=>{
 if(e.target.id==='seekTime9'){progress=+e.target.value/100;syncProgress()}
 if(e.target.id==='level9'||e.target.id==='soundBar'){outputVolume9=levels9.volume=+e.target.value;el('soundBar').value=outputVolume9;el('soundBar').style.setProperty('--v',outputVolume9+'%')}
 if(e.target.id==='sunBar')levels9.light=+e.target.value
 if(e.target.id==='adjust9'){levels9[kind9]=+e.target.value;begin9=Date.now();let slider=el(kind9==='light'?'sunBar':'soundBar');slider.value=e.target.value;slider.dispatchEvent(new Event('input',{bubbles:true}))}
 },true)
 D.addEventListener('keydown',e=>{if(e.key==='Escape'&&activeTour9){e.stopImmediatePropagation();endTour9();shrink9();openPanel()}},true)
 let finger9=null,hold9,ignore9=false
 notch.onpointerdown=e=>{
 if(e.target.closest('input,video,textarea,select,a,.panE'))return
 clearTimeout(close9Timer);ignore9=false;finger9=[e.clientX,e.clientY,wide9]
 if(!wide9)hold9=setTimeout(()=>{ignore9=true;island9(current9)},390)
 }
 notch.onpointercancel=()=>{clearTimeout(hold9);finger9=null}
 notch.onpointerup=e=>{
 clearTimeout(hold9);if(!finger9)return
 let [x,y,was]=finger9,dx=e.clientX-x,dy=e.clientY-y;finger9=null
 if(Math.abs(dx)>32&&Math.abs(dx)>Math.abs(dy)){ignore9=true;let items=was?[...pageOrderE,'more']:['music','device',...(focus?['timer']:[]),...(job9?['job']:[]),...(callAt9?['call']:[])];island9(items[(items.indexOf(current9)+(dx<0?1:-1)+items.length)%items.length],was)}
 else if(Math.abs(dy)>24){ignore9=true;if(dy<0)shrink9();else island9(current9)}
 }
 notch.addEventListener('click',e=>{if(ignore9&&e.detail){e.stopImmediatePropagation();ignore9=false}},true)
 compact.onclick=()=>island9(current9);detail.onclick=e=>{if(!e.target.closest('button,input,video,#media9,textarea,a,select,.safeE'))shrink9()}
 notch.onwheel=e=>{if(wide9&&(e.target.closest('.panE')||detail.scrollHeight>detail.clientHeight+2))return;if(Math.abs(e.deltaY)>3){e.preventDefault();if(e.deltaY<0)shrink9();else if(!wide9)island9(current9)}}
 for(let i=0;i<apps.length;i++){
 let o=apps[i],b=o.b
 b.onpointerdown=e=>{
 if(e.button!==0)return
 block9=false;activeDown9={i,x:e.clientX,y:e.clientY}
 clearTimeout(dockTimer9)
 dockTimer9=setTimeout(()=>{if(!activeDown9||dragDock9)return;block9=true
 if(i===0)panel9('stack9');else fanOpen(i)
 },420)
 }
 b.addEventListener('click',e=>{if(block9&&e.detail){e.stopImmediatePropagation();block9=false}},true)
 }
 D.addEventListener('pointermove',e=>{
 const v=activeDown9;if(!v)return
 if(Math.abs(e.clientX-v.x)>9){clearTimeout(dockTimer9)
 if(block9&&!dragDock9||v.i===10)return;block9=true;dragDock9=v.i+1
 let p=visible9.find(a=>a.idx>=0&&a.idx!==10&&Math.abs(e.clientX-a.x)<u*.44)
 if(p&&p.idx!==v.i){let from=order9.indexOf(v.i),to=order9.indexOf(p.idx);order9.splice(from,1);order9.splice(to,0,v.i);size()}
 }
 })
 function release9(e){clearTimeout(dockTimer9);activeDown9=null;dragDock9=null;if(e.pointerType!=='mouse')follow(-500,-500)}
 D.addEventListener('pointerup',release9);D.addEventListener('pointercancel',release9)
 el('native8').insertAdjacentHTML('beforebegin','<div class=cc9>'+row9('appearance','Desktop','grid9')+row9('events','Activities','plus9')+'</div>')
 setScene(0,true);island9('music',false);audioKey.title='Audio devices'
}


Object.assign(paths,{
 tuneE:'M3 7h3m6 0h9M9 4a3 3 0 1 0 .1 0M3 17h9m6 0h3m-6-3a3 3 0 1 0 .1 0',
 dateE:'M5 5h14q2 0 2 2v12q0 2-2 2H5q-2 0-2-2V7q0-2 2-2Zm2-3v5m10-5v5M3 10h18M8 15h.1m4 0h.1m4 0h.1',
 lyricsE:'M5 4h14q2 0 2 2v10q0 2-2 2h-8l-5 4v-4H5q-2 0-2-2V6q0-2 2-2ZM7 9h10M7 13h6',
 noteE:'M5 3h14q2 0 2 2v10l-6 6H5q-2 0-2-2V5q0-2 2-2ZM14 21v-7h7M7 8h10M7 12h4',
 tickE:'M4 12l5 5L20 6', musicE:'M9 18V6l11-3v13M9 18a3 2.5 0 1 1-6 0 3 2.5 0 1 1 6 0m11-2a3 2.5 0 1 1-6 0 3 2.5 0 1 1 6 0',
 boxE:'M3 8h18v11q0 2-2 2H5q-2 0-2-2ZM3 8l3-5h12l3 5M9 12h6',
 scanE:'M3 8V4h5m8 0h5v4M3 16v4h5m8 0h5v-4M6 12h12M7 9h8M7 15h6',
 calcE:'M4 3h16v18H4zM8 7h8M8 12h.1m3.9 0h.1m4 0h.1M8 16h.1m3.9 0h.1m4 0h.1',
 upE:'M6 14l6-6 6 6',arrowE:'M19 12H5m6-6-6 6 6 6', pinE:'M9 3h6v6l4 5H5l4-5zM12 14v7',ringE:'M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0', stopE:'M6 6h12v12H6z'
})
let modeE='Notch',hoverE=false,tHoverE,tLeaveE,resumePlayE=false,lastPageE='music',prefHoverE=true,hideE=false,focusQuietE=false,perchE=true,glassE=true,lyricAtE=-1,tipE='',selectionE=0,clippedE=false
const pagesE={music:['Music','musicE'],today:['Today','dateE'],bin:['Shelf','boxE'],device:['Headphones','phones'],timer:['Focus','timer9'],notes:['Notes','noteE'],more:['More','dots9']}
let pageOrderE=['music','today','bin','device','timer'],widgetsE=['Weather','Prayer'],tasksE=[['Review the dock motion','10:00',true],['Call Haris','14:30',false],['Pack for the weekend','18:00',false]],snipsE=['Kuala Lumpur','Meet by the lighthouse at 7'],noteE='Try a softer light along the edge of the dock.',noteTempE='',fullE=false
const versesE=[
['At the foot of the pier','In the hush of the bay','We count every boat','As the light slips away','Low tide on the steps','Salt wind in the air'],
['One last boat on the water','The harbour hums below','Every window holds a sunset','In the afterglow','Meet me where the sky turns gold','And all the clocks run slow'],
['Cold front at the window','A lighthouse out at sea','The rain moves up the valley','And pulls the dark with me','Blue light from the kitchen','A shadow on the stairs']]
function escE(s){return String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;')}
const actionE=(k,s,t='',c='')=>`<button data-v="${k}" class="${c}">${s?mark9(s):''}${t}</button>`
const lineE=(key,icon,label,end='')=>`<button data-v="${key}" class="lineE">${mark9(icon)}<span>${label}</span>${end?`<small>${end}</small>`:ico('right9')}</button>`
function headE(title,sub='',k='more'){return `<div class="headE">${ib9(k,'Back','arrowE')}<b>${title}</b><em>${sub}</em></div>`}
function primaryE(){return callAt9?'call':playing?'music':focus?'timer':job9&&kind9==='download'?'job':'music'}
function tabs9(){
 let k=current9==='lyrics'?'music':current9==='prayer'?'today':current9
 let tabs=pageOrderE.concat('more')
 return `<div class="apps9">${tabs.map(p=>ib9(p,pagesE[p][0],pagesE[p][1],(tabs.includes(k)?k:'more')===p?'active9':'')).join('')}</div><button class="handleE" aria-label="Collapse" data-v="closeE"><i></i></button>`
}
function layout9(){
 let two=bubble.classList.contains('show9')&&!wide9,idle=quiet9||current9==='music'&&(!playing||!showCover9)
 let floating=modeE==='Island'||modeE==='Adaptive'&&!wide9&&(two||!!callAt9||!!job9)
 let hidden=(modeE==='Invisible'||quiet9||fullE||D.fullscreenElement)&&!wide9
 let proposed=w<620?Math.min(w-22,400):422, width=wide9?proposed:idle?88:w<361?112:w<620?136:166
 notch.style.setProperty('--panelE',proposed+'px')
 let height=wide9?Math.min(h-18,detail.scrollHeight):w<620?37:32
 notch.style.width=width+'px';notch.style.height=height+'px'
 notch.style.marginLeft=two?'-21px':'0px';bubble.style.marginLeft=width/2-10+'px'
 notch.classList.toggle('floatE',floating);notch.classList.toggle('hiddenE',!!hidden);notch.classList.toggle('glassE',glassE)
 D.body.classList.toggle('twinE',two&&!hidden)
 bubble.classList.toggle('hideE',!!hidden)
 if(el('revealE'))el('revealE').hidden=!hidden
 if(el('joinE')){el('joinE').style.marginLeft=(width/2-29)+'px';el('joinE').classList.toggle('splitE',two&&!hidden)}
}
function widgetE(name){
 if(name==='Weather')return `<button class="widgetE skyE" data-v="climate"><span>Kuala Lumpur</span><strong>28°</strong><small>Light rain</small>${ico('cloud9')}</button>`
 if(name==='Prayer')return `<button class="widgetE prayerE" data-v="prayer"><span>Next prayer</span><strong>Maghrib</strong><small>7:13 pm</small>${ico('moon')}</button>`
 if(name==='Tasks')return `<button class="widgetE" data-v="tasks"><span>Tasks</span><strong>${tasksE.filter(x=>x[2]).length} of ${tasksE.length}</strong><small>Completed</small></button>`
 if(name==='Focus')return `<button class="widgetE" data-v="timer"><span>Focus</span><strong>${focus?time9(remaining):'25:00'}</strong><small>${focus?'Open timer':'Start session'}</small></button>`
 return `<button class="widgetE" data-v="device"><span>Headphones</span><strong>Tide One</strong><small>Try connection</small></button>`
}
function taskRowsE(limit){
 return `<div class="panE tasksE">`+tasksE.slice(0,limit).map(([label,time,done],i)=>`<div class="taskE ${done?'doneE':''}">${actionE('task:'+i,done?'tickE':'ringE',`<span>${escE(label)}</span><em>${escE(time)}</em>`)}${limit>3?ib9('del:'+i,'Remove','exit9'):''}</div>`).join('')+(!tasksE.length?'<p>No tasks yet.</p>':'')+'</div>'
}
function expandedE(){
 switch(current9){
 case 'today':return `<div class="dailyE safeE"><div class="titleE"><b>${new Date().toLocaleDateString('en-US',{weekday:'long',month:'short',day:'numeric'})}</b><em>Sample day</em>${ib9('agendaE','Calendar','dateE')}</div><div class="pairE">${widgetsE.map(widgetE).join('')}</div>${lineE('tasks','tickE','Today’s tasks',tasksE.filter(x=>x[2]).length+' / '+tasksE.length)}${taskRowsE(3)}</div>`
 case 'tasks':return headE('Today’s tasks','Sample day','today')+`<form id="taskFormE" class="fieldE"><input required id="newTaskE" placeholder="Add a task" aria-label="Task" maxlength="64"><input type="time" aria-label="Time" id="newTimeE" value="16:00"><button aria-label="Add task">${ico('plus9')}</button></form>`+taskRowsE(100)
 case 'prayer':return headE('Prayer times','Sample · Kuala Lumpur','today')+`<div class="curveE safeE"><div></div><strong>Maghrib</strong><span>7:13 pm</span></div><div class="salatE safeE">${['Subuh','Zohor','Asar','Maghrib','Isyak'].map((x,i)=>`<div class="${i===3?'litE':''}">${x}<b>${['06:03','13:12','16:35','19:13','20:28'][i]}</b></div>`).join('')}</div><p class="explE">Illustrative times only. Use your local schedule for prayer.</p>`
 case 'bin':return `<div class="titleE"><b>File Shelf</b><em>This session</em>${ib9('clips','Clipboard','copy9')}</div><button class="dropE" data-v="pickE">${ico('boxE')}<b>Drop files or tap to choose</b><small>Accessible from Start and the notch</small></button><div class="panE">${files.map(({file,url},i)=>`<div class="fileE">${ico('file')}<a download="${escE(file.name)}" href="${url}">${escE(file.name)}</a>${ib9('rm:'+i,'Remove','exit9')}</div>`).join('')}</div>`+lineE('clips','copy9','Clipboard',snipsE.length+' clips')+lineE('notes','noteE','Quick note')
 case 'clips':return headE('Clipboard','Session clips','bin')+`<form class="fieldE" id="clipFormE"><input required id="clipE" maxlength="900" placeholder="Paste a snippet or link" aria-label="Snippet"><button aria-label="Add">${ico('plus9')}</button></form><div class="panE">${snipsE.map((s,i)=>`<div class="taskE">${actionE('cp:'+i,'copy9','<span>'+escE(s)+'</span>')}${ib9('erase:'+i,'Remove','exit9')}</div>`).join('')}</div><p class="explE">Tap a snippet to copy. Only text you add is kept here.</p>`
 case 'notes':return headE('Quick note','This session','bin')+`<textarea id="noteE" rows="5" aria-label="Note" maxlength="4000" placeholder="Jot something down…">${escE(noteE)}</textarea>`+lineE('saveNote','copy9','Add to clipboard')+lineE('clearNote','exit9','Clear note')
 case 'more':return `<div class="titleE"><b>More</b><em>Preview</em>${ib9('prefs','Notch settings','tuneE')}</div><div class="gridE">${[['lyrics','lyricsE','Lyrics'],['tasks','tickE','Tasks'],['prayer','moon','Prayer'],['notes','noteE','Note'],['clips','copy9','Clipboard'],['tools','scanE','Tools'],['call','tel9','Call'],['job','get9','Transfer'],['message','bell9','Message'],['events','grid9','Activities'],['spaces','town','Spaces'],['prefs','tuneE','Settings']].map(([k,s,l])=>actionE(k,s,l)).join('')}</div>${lineE('tour','play','Play motion tour','20 sec')}`
 case 'message':return `<div class="focusRow9 safeE"><div class="friend9">HA</div><div><small>Haris · Sample message</small><b>Meet at the harbour at 7?</b></div>${ib9('closeE','Dismiss','exit9')}</div>`+lineE('saveMsg','noteE','Save to Quick note')
 case 'tools':return headE('Quick tools','Demo')+`<div class="safeE"><form class="fieldE" id="calcE"><input aria-label="Calculation" value="128 × 1.25" id="mathE"><button>=</button></form><div id="resultE">160</div></div>`+lineE('ocr','scanE','Copy text from screen','Example')+lineE('translate','lyricsE','Translate','EN → MS')+lineE('money','calcE','Currency converter','Sample rate')
 case 'ocr':return headE('Screen text','Example','tools')+`<div class="ocrE safeE"><b>Harbour studio</b><span>Meet at 10:30 by Pier 4</span></div>`+lineE('scanSave','copy9','Copy sample selection')
 case 'translate':return headE('Translate','Sample phrases','tools')+`<div class="safeE"><select aria-label="English phrase" id="phraseE">${['See you tomorrow','Good morning','Thank you'].map((l,i)=>`<option value="${i}">${l}</option>`).join('')}</select><div id="resultE">Jumpa esok</div></div>`+lineE('saveResult','copy9','Copy translation')
 case 'money':return headE('USD to MYR','Sample rate','tools')+`<div class="fieldE safeE">USD <input aria-label="US dollars" type="number" id="amountE" min="0" value="15"></div><div id="resultE">RM 67.50</div><p class="explE">Fixed demo rate of 4.50 MYR per USD</p>`
 case 'prefs':return headE('Notch settings','Preview')+`<div class="modesE">${['Notch','Island','Adaptive','Invisible'].map((n,i)=>`<button class="${n===modeE?'chosenE':''}" data-v="mode:${n}"><i class="look${i}"></i>${n}</button>`).join('')}</div><p class="explE">${({Notch:'Attached to the top edge. Tap to expand.',Island:'A floating pill for every activity.',Adaptive:'Floats for two activities. Opens from the top edge.',Invisible:'Tap the centre of the top edge to bring it back.'})[modeE]}</p>`+'<div class=settingsE>'+lineE('order','grid9','Pages & widgets')+lineE('hover','spot','Hover to peek',prefHoverE?'On':'Off')+lineE('glass','dark','Album lighting',glassE?'On':'Off')+lineE('perch','volt9','Volt visits',perchE?'On':'Off')+lineE('present','screen','Presentation mode',quiet9?'On':'Off')+lineE('testFull','down9','Fullscreen preview')+'</div>'
 case 'order':return headE('Pages & widgets','This session','prefs')+`<div class="pairE">${widgetsE.map((v,i)=>`<select id="widget${i}" aria-label="Widget ${i+1}">${['Weather','Prayer','Tasks','Focus','Headset'].map(n=>`<option ${n===v?'selected':''}>${n}</option>`).join('')}</select>`).join('')}</div><div class="panE">${Object.keys(pagesE).filter(k=>k!=='more').sort((a,b)=>(pageOrderE.includes(a)?pageOrderE.indexOf(a):10)-(pageOrderE.includes(b)?pageOrderE.indexOf(b):10)).map(k=>`<div class="taskE">${actionE('page:'+k,pageOrderE.includes(k)?'tickE':'ringE',pagesE[k][0])}${pageOrderE.indexOf(k)>0?ib9('up:'+k,'Move up','upE'):''}</div>`).join('')}</div><p class="explE">Choose up to five shortcuts. The arrow moves a shortcut left.</p>`
 }
}
function activity9(){
 const extra=expandedE()
 if(extra)return extra
 if(current9==='lyrics'||current9==='music'){
 let song=baseActivity()
 let lyrics=current9==='lyrics'
 const line=lyrics?`<div class="verseE"><div id="linesE">${Array.from({length:48},(_,i)=>actionE('seek:'+i,'',versesE[track][i%6])).join('')}</div></div>`:''
 return song.replace('<div id=seek9>',line+'<div id=seek9>').replace(/<button class="[^"]*" aria-label="Shuffle"[\s\S]*?<\/button>/,ib9(lyrics?'music':'lyrics','Lyrics','lyricsE',lyrics?'active9':''))
 }
 let s=baseActivity()
 if(current9==='device'&&device9===showcase)s=s.replace('<span>Headphones</span>',`<span class="batteryE">${mark9('battery')} 84% · Headphones</span>`)
 if(current9==='timer')s=s.replace('Focus session',paused8?'Paused':'Focus session')+`<div class="meterE"><i></i></div>`+actionE('split','musicE','Keep music and timer visible','keepE')
 return s
}


function bindE(k){
 lyricAtE=-1
 if(el('taskFormE'))el('taskFormE').onsubmit=e=>{e.preventDefault();let txt=el('newTaskE').value.trim();if(txt){tasksE.unshift([txt,el('newTimeE').value,false]);island9('tasks')}}
 if(el('clipFormE'))el('clipFormE').onsubmit=e=>{e.preventDefault();let txt=el('clipE').value.trim();if(txt){snipsE.unshift(txt);island9('clips')}}
 if(el('noteE'))el('noteE').oninput=e=>noteE=e.target.value
 if(el('calcE'))el('calcE').onsubmit=e=>{e.preventDefault();let m=el('mathE').value.match(/^\s*(-?\d+(?:\.\d+)?)\s*([+\-*/×÷])\s*(-?\d+(?:\.\d+)?)\s*$/),answer='Try 45 × 2'
 if(m){let a=Number(m[1]),b=Number(m[3]),v=({'+':a+b,'-':a-b,'*':a*b,'×':a*b,'/':a/b,'÷':a/b})[m[2]];answer=Number.isFinite(v)?String(+v.toFixed(8)):'Undefined'}el('resultE').textContent=answer}
 if(el('amountE'))el('amountE').oninput=e=>el('resultE').textContent='RM '+(Math.max(+e.target.value,0)*4.5).toFixed(2)
 if(el('phraseE'))el('phraseE').onchange=e=>el('resultE').textContent=['Jumpa esok','Selamat pagi','Terima kasih'][e.target.value]
 for(let i=0;i<2;i++)if(el('widget'+i))el('widget'+i).onchange=e=>widgetsE[i]=e.target.value
 if(k==='device'&&device9===showcase&&el('media9')&&!clips.get(device9.id)){let a=el('media9'),anchor,handled=false
 a.onpointerdown=e=>{anchor=e.clientX;a.setPointerCapture(e.pointerId);handled=false}
 a.onpointermove=e=>{if(anchor!=null&&Math.abs(e.clientX-anchor)>4){handled=true;cancelAnimationFrame(spin11);frame10(a.firstChild,Math.round((e.clientX-anchor)*.6))}}
 a.onpointerup=a.onpointercancel=()=>anchor=null
 a.onclick=()=>{if(!handled)spinProduct(a,true,true)}
 a.classList.add('panE')}
 if(k==='message')autoclose9(4000)
}
function stepE(){
 if(!wide9)return
 if(current9==='lyrics'&&el('linesE')){
 let i=Math.min(47,Math.floor(progress*48))
 if(i!==lyricAtE){lyricAtE=i;let root=el('linesE');root.style.transform=`translateY(${(1-i)*36}px)`;Array.from(root.children).forEach((l,j)=>{l.classList.toggle('sungE',i===j);l.tabIndex=i===j?0:-1})}
 }
 if(current9==='timer'&&$('.meterE i'))$('.meterE i').style.width=remaining/15+'%'
}
function resumeE(){
 playing=resumePlayE;media();island9(primaryE(),false)
}
async function copyE(txt){
 try{await navigator.clipboard.writeText(txt);notice('Copied')}
 catch{let field=el('copyFieldE');field.value=txt;field.focus();field.select();let ok=false;try{ok=D.execCommand('copy')}catch{}field.blur();notice(ok?'Copied':'Saved in preview clipboard')}
}
function commandE(k,e){
 let [cmd,id]=k.split(':'),i=Number(id)
 if(['lyrics','today','tasks','prayer','bin','clips','notes','more','prefs','order','tools','money','translate','ocr','message'].includes(k)){island9(k);return true}
 switch(cmd){
 case 'closeE':shrink9();break
 case 'split':if(!callAt9){playing=true;media()}island9(callAt9?'call':'music',false);break
 case 'pickE':el('filePickE').click();break
 case 'agendaE':panel9('agenda');break
 case 'climate':setAtmos(weather===2?0:2);shrink9();notice(weather===2?'Rain preview':'Clear skies');break
 case 'task':tasksE[i][2]=!tasksE[i][2];island9(current9);break
 case 'del':tasksE.splice(i,1);island9('tasks');break
 case 'rm':URL.revokeObjectURL(files[i].url);files.splice(i,1);island9('bin');break
 case 'erase':snipsE.splice(i,1);island9('clips');break
 case 'cp':copyE(snipsE[i]);break
 case 'clearNote':noteE='';el('noteE').value='';break
 case 'saveMsg':noteE+='\nMeet at the harbour at 7?';island9('notes');break
 case 'saveResult':case 'saveNote':case 'scanSave':{
 let txt=cmd==='saveResult'?el('resultE').textContent:cmd==='saveNote'?noteE:'Harbour studio\nMeet at 10:30 by Pier 4'
 if(txt.trim()){snipsE.unshift(txt);copyE(txt);island9('clips')}break}
 case 'mode':modeE=id;island9('prefs');if(!soft)notch.animate([{scale:'.97 1'},{scale:'1'}],{duration:360,easing:'ease-out'});break
 case 'page':if(pageOrderE.includes(id)){if(pageOrderE.length>1)pageOrderE=pageOrderE.filter(k=>k!==id);else notice('Keep one shortcut')}else if(pageOrderE.length<5)pageOrderE.push(id);else notice('Remove a shortcut first');island9('order');break
 case 'up':{let n=pageOrderE.indexOf(id);if(n>0)pageOrderE.splice(n-1,0,...pageOrderE.splice(n,1));island9('order');break}
 case 'hover':prefHoverE=!prefHoverE;island9('prefs');break
 case 'perch':perchE=!perchE;island9('prefs');break
 case 'glass':glassE=!glassE;island9('prefs');break
 case 'present':quiet9=!quiet9;D.body.classList.toggle('quiet9',quiet9);if(quiet9){shrink9();notice('Presentation · Reopen from the top edge')}else island9('prefs');break
 case 'testFull':fullE=true;D.body.classList.add('screenE');shrink9();setTimeout(exitFullE,5000);break
 case 'seek':progress=(i+.02)/48;syncProgress();stepE();break
 case 'revealE':if(fullE)exitFullE();else island9(quiet9?'prefs':primaryE());break
 default:return false
 }return true
}
function exitFullE(){fullE=false;D.body.classList.remove('screenE');layout9()}
function storeFilesE(list){
 for(let file of list)if(!files.some(x=>x.file.name===file.name&&x.file.size===file.size))files.push({file,url:URL.createObjectURL(file)})
 react('treasure',1600);island9('bin')
}
function setupE(){
 const skin=D.createElement("div");skin.className="surfaceE";skin.append(compact,detail);notch.append(skin)
 el9('<button id="revealE" data-v="revealE" aria-label="Reveal notch" hidden></button><span id="joinE"></span><input type="file" multiple hidden id="filePickE"><textarea id="copyFieldE" tabindex="-1"></textarea>')
 notch.setAttribute('aria-label','Live activities');compact.title='Open activities';el('clock').title='Calendar'
 D.addEventListener('keydown',e=>{if(!wide9||e.key!=='Tab')return
 let focusables=[...detail.querySelectorAll('button:not([disabled]),input,a[href],textarea,select')].filter(n=>n.getClientRects().length&&(!n.closest('.verseE')||n.classList.contains('sungE')))
 if(!focusables.length)return
 let i=focusables.indexOf(D.activeElement)
 if(i<0||(!e.shiftKey&&i===focusables.length-1)||(e.shiftKey&&i===0)){e.preventDefault();focusables[e.shiftKey?focusables.length-1:0].focus()}
 },true)
 D.addEventListener('keydown',e=>{if(e.key==='Escape'&&wide9){queueMicrotask(()=>{if(!wide9&&!notch.classList.contains('hiddenE'))compact.focus({preventScroll:true})})}},true)
 el('filePickE').onchange=e=>{storeFilesE(e.target.files);e.target.value=''}
 notch.addEventListener('dragover',e=>{if(e.dataTransfer.types.includes('Files')){e.preventDefault();e.stopPropagation();if(!wide9||current9!=='bin')island9('bin')}})
 notch.addEventListener('drop',e=>{e.stopPropagation();e.preventDefault();el('draghint').style.opacity=0;if(e.dataTransfer.files.length)storeFilesE(e.dataTransfer.files)})
 notch.addEventListener('pointerenter',e=>{
 clearTimeout(tLeaveE)
 if(e.pointerType!=='mouse'||wide9||!prefHoverE||active||quiet9||activeTour9)return
 tHoverE=setTimeout(()=>{if(!notch.matches(':hover')||wide9||active||activeTour9)return;hoverE=true;island9(current9);notch.classList.add('peekE')},330)
 })
 notch.addEventListener('pointerleave',()=>{clearTimeout(tHoverE);if(hoverE)tLeaveE=setTimeout(()=>{if(hoverE&&!notch.matches(':hover'))shrink9()},390)})
 notch.addEventListener('pointerdown',e=>{hoverE=false;clearTimeout(tHoverE);clearTimeout(tLeaveE);if(!e.target.closest('input,select,textarea,video,button,a,.panE'))notch.setPointerCapture(e.pointerId)},true)
 D.addEventListener('fullscreenchange',layout9)
 D.addEventListener('keydown',e=>{if(fullE&&e.key==='Escape'){e.stopImmediatePropagation();exitFullE()}if(e.altKey&&e.key==='ArrowDown'){e.preventDefault();wide9?shrink9():island9(primaryE())}},true)
 let observer=new ResizeObserver(()=>{if(wide9)layout9()});observer.observe(detail)
 const cv=el('silk')
 layout9()
}
const movieE=[
 [0,"reset"],[750,"music"],[2550,"lyrics"],[4760,"device"],[7540,"timer"],[8950,"split"],[10330,"today"],[12300,"bin"],[13800,"message"],[15120,"power"],[16900,"town"],[17600,"call"],[19500,"finish"]
]
function showE(k){
 switch(k){
 case 'reset':if(fullE)exitFullE();openPanel();if(focus)toggleFocus(false);if(win>=0)closeWindow();job9=0;callAt9=0;quiet9=false;D.body.classList.remove('quiet9');playing=showCover9=true;track=1;progress=.316;media();setAtmos(0);setScene(0,true);island9('music',false);break
 case 'device':device9=showcase;simulated9=true;island9('device');break
 case 'split':commandE('split');break
 case 'power':openPanel('menu');pop9('power');break
 case 'town':openPanel();toggleFocus(false);setScene(2,true);react('wing_display',3000);break
 case 'finish':callAt9=0;playing=true;media();island9('music',false);setScene(0,true);endTour9();break
 default:island9(k)
 }
}
function play9(){
 if(activeTour9){endTour9();shrink9();return}
 endTour9();activeTour9=1;el('runner9').classList.add('on9');startPage=0
 for(let [ms,k] of movieE)tourTasks9.push(setTimeout(()=>showE(k),ms))
}

let moveArtE,perchedE=false,landingTimerE
function visitE(yes){
 yes=yes&&perchE&&pet&&!voltFree&&!moving&&!quiet9&&!soft&&h>565
 if(perchedE===yes)return
 perchedE=yes;clearTimeout(landingTimerE);volt.classList.add('travelE')
 if(yes){
  let pos=Math.min(w-vs-2,(w+Math.min(w-22,422))/2-vs+6)
  putVolt(pos,Math.min(h-vs-dh-22,detail.scrollHeight-vs*.17));react('fly',720)
  landingTimerE=setTimeout(()=>{if(perchedE)react('curious',2700)},710)
 }else{
  placeCompanion();react('fly',650)
  landingTimerE=setTimeout(()=>{if(!perchedE)volt.classList.remove('travelE')},800)
 }
}
function landE(){
 moveArtE?.cancel();el('coverFlightE')?.remove();notch.classList.remove('isLandingE')
}
function flightE(){
 landE()
 let tile=$('#compact9 .cover9')
 if(soft||!tile||wide9||!playing||current9!=='music'||!showCover9)return
 let from=tile.getBoundingClientRect(),W= Math.min(w-22,w<620?400:422)
 if(from.width<10)return
 let destX=(w-W)/2+(w<620?16:21),destY=(w<620?19:20)+(modeE==='Island'?7:0)
 const copy=D.createElement('span');copy.id='coverFlightE'
 copy.style.backgroundImage=artworks[track];copy.style.width=copy.style.height="66px"
 D.body.append(copy);notch.classList.add('isLandingE')
 moveArtE=copy.animate([{transform:'translate('+from.x+'px,'+from.y+'px) scale('+from.width/66+')'},{transform:'translate('+destX+'px,'+destY+'px) scale(1)'}],{duration:410,fill:'both',easing:'cubic-bezier(.21,.84,.19,1.015)'})
 moveArtE.onfinish=()=>{copy.remove();notch.classList.remove('isLandingE')}
}

W.onresize=init;init();setFinish(0);media();initTide();ready9();setupE();requestAnimationFrame(loop)
el('tideNotice').setAttribute('role','status')
card.inert=true;
scan('initial')
