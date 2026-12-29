(()=>{
'use strict'
let active
window.showWelcome=async({image,ar,en,link},phone=false)=>{
 const started=performance.now()
 const english=document.documentElement.lang.startsWith('en')||new URLSearchParams(location.search).get('lang')==='en'
 const title=english?en:ar
 const photo=new Image()
 photo.alt=title|| (english?'Welcome':'أهلًا وسهلًا')
 photo.src=image
 await photo.decode()
 active?.close()
 const dialog=document.createElement('dialog')
 dialog.className='splashViewer'+(phone?' splashPhone':'')
 dialog.setAttribute('aria-label',photo.alt)
 const dismiss=document.createElement('button')
 dismiss.type='button'
 dismiss.className='splashDismiss'
 dismiss.setAttribute('aria-label',english?'Close':'إغلاق')
 dismiss.textContent='×'
 dismiss.onclick=()=>dialog.close()
 const progress=document.createElement('span')
 progress.className='splashTime'
 let content=photo
 if(link&&/^https?:\/\//i.test(link)){
  content=document.createElement('a')
  content.href=link
  content.target='_blank'
  content.rel='noopener noreferrer'
  content.append(photo)
  content.addEventListener('click',()=>setTimeout(()=>dialog.close(),0))
 }
 dialog.append(dismiss,content,progress)
 dialog.addEventListener('click',e=>{if(e.target===dialog)dialog.close()})
 document.body.append(dialog)
 active=dialog
 dialog.showModal()
 performance.measure('splash:preview-ready',{start:started})
 const timeout=setTimeout(()=>dialog.close(),5000)
 dialog.onclose=()=>{clearTimeout(timeout);dialog.remove();if(active===dialog)active=null}
 return dialog
}
const entry=document.getElementById('splashEntry')
if(entry){
 const next=()=>location.replace(entry.href)
 const startEntry=async()=>{
  if(document.hidden)return
  document.removeEventListener('visibilitychange',ready)
  const dialog=await window.showWelcome(entry.dataset)
  dialog.addEventListener('close',next,{once:true})
  entry.hidden=true
  // Let supporting browsers prepare the authenticated homepage during the five seconds.
  if(HTMLScriptElement.supports?.('speculationrules')){
   const rules=document.createElement('script')
   rules.type='speculationrules'
   rules.textContent=JSON.stringify({prerender:[{source:'list',urls:[entry.href]}]})
   document.head.append(rules)
  }
 }
 const ready=()=>startEntry().catch(next)
 document.addEventListener('visibilitychange',ready)
 ready()
 return
}
const launch=document.getElementById('splashLaunch')
const beforeLogin=!!document.getElementById('splashBeforeLogin')
if(beforeLogin||launch?.dataset.login){
 // A session cookie covers other tabs and disappears with the browser session.
 const seen=()=>document.cookie.split(';').some(v=>v.trim()==='erpWelcomeSeen=1')
 const start=async()=>{
  if(beforeLogin&&seen())return
  const started=performance.now()
  const headers={'X-Splash-Format':'image'}
  if(!beforeLogin)headers['X-Splash']=launch.dataset.login
  const r=await fetch('/Modules/Splash/Splash.ashx?op='+(beforeLogin?'prelogin':'claim'),{method:beforeLogin?'GET':'POST',headers,cache:'no-store'})
  if(!r.ok||r.status===204||!/^image\/(png|jpeg)$/i.test(r.headers.get('content-type')))return
  const value=k=>decodeURIComponent(r.headers.get('X-Splash-'+k)||'')
  const blob=await r.blob()
  if(beforeLogin&&seen())return
  const image=URL.createObjectURL(blob)
  try{
   const d=await window.showWelcome({image,ar:value('Ar'),en:value('En'),link:value('Link')})
   if(beforeLogin)document.cookie='erpWelcomeSeen=1; Path=/; SameSite=Lax'+(location.protocol==='https:'?'; Secure':'')
   performance.measure(beforeLogin?'splash:login-page-ready':'splash:portal-ready',{start:started})
   d.addEventListener('close',()=>URL.revokeObjectURL(image),{once:true})
  }catch(e){URL.revokeObjectURL(image);throw e}
 }
 const visible=()=>{
  if(document.hidden)return
  document.removeEventListener('visibilitychange',visible)
  const display=beforeLogin&&navigator.locks?navigator.locks.request('erpWelcomeSeen',start):start()
  display.catch(()=>console.warn('Welcome screen unavailable'))
 }
 document.addEventListener('visibilitychange',visible)
 visible()
}
})()

