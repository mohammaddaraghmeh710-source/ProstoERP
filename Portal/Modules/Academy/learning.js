document.addEventListener('DOMContentLoaded',()=>{
'use strict';

const $=id=>document.getElementById(id), root=$('learning'),body=$('learnBody'), tools=$('learnTools'),brand=$('learnBrand'), notice=$('learnNotice')
const catalog=new URLSearchParams(location.search).get('view'),levelMode=catalog==='levels'
const id=()=>crypto.randomUUID(), esc=v=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]))
const bankMode=catalog==='questions'
const settingsMode=catalog==='settings'
const choices=[['required','إلزامي'],['optional','اختياري'],['off','غير مفعّل']]
const defaultValues={count:1,pass:70,tries:3,minutes:15,wait:30,preMode:'required',postMode:'required',quickMode:'required',shuffle:true,show:true,showAfterPass:true}
let defaults={...defaultValues},settingsRev=0
function examFields(o){
 return num(o,'count','عدد الأسئلة',4,500,1)+num(o,'pass','علامة النجاح %',4,100,1)+num(o,'tries','المحاولات',4,100,1)+num(o,'minutes','مدة الاختبار بالدقائق · 0 بلا حد',4,1440)+num(o,'wait','الانتظار بالدقائق',4,525600)+
 field(o,'bestScore','اعتماد أعلى علامة بدل آخر محاولة','check',4)+field(o,'shuffle','خلط الإجابات','check',4)+field(o,'show','عرض الإجابات الصحيحة','check',4)+field(o,'showAfterPass','حصر عرض الإجابات بالناجحين','check',4)
}
function stageOptions(o){
 return field(o,'preMode','الاختبار القبلي',choices,4)+field(o,'postMode','الاختبار البعدي',choices,4)+field(o,'quickMode','الاختبار السريع',choices,4)+field(o,'noStagePractical','تعطيل الفحص العملي للمرحلة','check',6)+field(o,'noDownload','حجب تنزيل المرفقات','check',6)
}
function generalOptions(o){
 return field(o,'noPlacement','البدء من مستوى ثابت دون اختبار تحديد المستوى','check',6)+field(o,'noPractical','تعطيل الفحص العملي النهائي','check',6)
}
function settingsPage(){
 const saveSettings=async()=>{
  settingsRev=await api('defaults',{rev:settingsRev,settings:defaults})
  dirty=false;msg('تم حفظ الإعدادات. تطبّق على المسارات الجديدة فقط.','success')
 }
 tools.innerHTML=btn('حفظ الإعدادات',saveSettings,'btn-primary','save')
 body.innerHTML=card('إعدادات المسارات الجديدة','<p>تُنسخ الإعدادات عند إنشاء المسار. يمكنك تخصيصها دون تغيير المسارات السابقة.</p>'+grid(generalOptions(defaults)+stageOptions(defaults)))+
 card('إعدادات الاختبارات',grid(examFields(defaults)))+
 card('مشاهدة المواد','<i class="bx bx-lock-alt"></i> يجب مشاهدة كل فيديو بالكامل. لا يمكن تقديم الفيديو للأمام.')
}
function nodeOptions(x){
 const material=mi>=0,unit=si>=0&&!material
 let content=''
 if(material)content=field(x.post,'mode','الاختبار السريع',choices)+field(x,'noDownload','حجب تنزيل المرفقات','check')+field(x,'allowSpeed','السماح بتغيير سرعة المشاهدة حتى الضعف','check')+pair(x,'summary','ملخص المادة','long').replaceAll(' *','')+upload(x,'image','غلاف الفيديو')
 else if(unit)content=field(x.pre,'mode','الاختبار القبلي',choices)+field(x.post,'mode','الاختبار البعدي',choices)+field(x,'noPractical','تعطيل الفحص العملي','check')+field(x,'mandatory','لا يمكن تجاوز المرحلة بتحديد المستوى','check')+field(x,'freeOrder','السماح باختيار ترتيب المواد · كل المواد مطلوبة','check')+field(x,'quickMode','الاختبار السريع للمواد الجديدة',choices)+field(x,'noDownload','حجب مرفقات المواد الجديدة','check')
 else content=generalOptions(x)+(x.noPlacement?field(x,'startLevel','مستوى البداية *',[['','اختر مستوى'],...levels.map(l=>[l.id,l.ar])]):'')+
 field(x,'privateCatalog','إخفاء المسار عن غير المرتبطين','check')+field(x,'noReview','إيقاف المراجعة بعد الإنجاز','check')+field(x,'certificate','شهادة إتمام','check')+num(x,'validDays','صلاحية الإنجاز بالأيام · 0 دائمة',6,36500)+
 '<h4 class="h6 mt-4">القيم الافتراضية للمراحل والمواد الجديدة</h4>'+stageOptions(x)+examFields(x)
 return '<div class="learn-row mt-3"><h4 class="h6">إعدادات '+(material?'المادة':unit?'المرحلة':'المسار')+'</h4>'+grid(content)+'<small>مشاهدة الفيديو كاملة إلزامية. الاختبار الاختياري يمكن تجاوزه، والمعطّل لا يحتاج أسئلة.</small></div>'
}
function disabledSteps(o){
 if(o.stages)return o.noPractical?[3]:[]
 if(o.materials)return [o.pre.mode==='off'?3:-1,o.post.mode==='off'?5:-1,o.noPractical?6:-1].filter(k=>k>=0)
 return o.post.mode==='off'?[2]:[]
}
const visible=(o,i)=>!disabledSteps(o).includes(i)
function lastTab(o){
 let t=o.stages?3:o.materials?6:2
 while(!visible(o,t))t--
 return t
}
const title=settingsMode?'إعدادات الأكاديمية التعليمية':bankMode?'بنك الأسئلة':catalog==='stages'?'مراحل المسار التعليمي':catalog==='materials'?'المواد التعليمية':levelMode?'تعريف المستويات':'المسارات التعليمية'
$('learnTitle').textContent=$('learnTrail').textContent=title
document.title=title+' | الأكاديمية التعليمية'
let brands=[],roles=[],levels=[],paths=[],levelRev=0,p=null,pid,rev,pub,paused,view='list',si=-1,mi=-1,tab=0,mode='',qi=-1
let newEntry=false,dirty=false,busy=false,timer,seq=0,controls=[],actions=[],orders=[],drag,pending=Promise.resolve(),rich=[],preview=false,focusAfter=''
const nextId=()=>`learnField${controls.length}`
function msg(text='',type='danger'){
 notice.innerHTML=text?`<div class="alert alert-${type}">${esc(text)}</div>`:''
 if(text)notice.focus()
}
async function api(op,params={},file,progress){
 const form=new FormData()
 form.append('data',JSON.stringify({op,brand:+brand.value,id:pid,rev,...params}))
 if(file)form.append('file',file)
 const r=await new Promise((ok,fail)=>{
  const xhr=new XMLHttpRequest()
  xhr.open('POST','Learning.ashx')
  xhr.setRequestHeader('X-Academy',root.dataset.token)
  xhr.responseType='json'
  xhr.upload.onprogress=e=>{if(progress&&e.lengthComputable)progress.value=e.loaded/e.total*100}
  xhr.onload=()=>ok(xhr.response)
  xhr.onerror=()=>fail(Error('تعذّر الاتصال. لم نفقد التعديلات، حاول مجددًا.'))
  xhr.send(form)
 })
 if(!r||r.error)throw Error(r?.error||'تعذّر إتمام الطلب. تحقق من الجلسة وحجم الملف.')
 return r.result
}
function status(t){if($('learnStatus'))$('learnStatus').textContent=t}
function change(){
 dirty=true;seq++;clearTimeout(timer)
 clearTimeout(meterTimer);if(p&&!nested)meterTimer=setTimeout(refreshMeter,300)
 if(notice.querySelector('.alert-success'))notice.replaceChildren()
 status('تعديلات غير محفوظة')
 if(p)timer=setTimeout(()=>save().catch(e=>msg(e.message)),2400)
}
function sync(){
 for(const [node,o,k] of rich){
  if(guideEditor.hasPendingImages(node))throw Error('انتظر اكتمال رفع الصور.')
  guideEditor.sync(node)
  if(node.value!==o[k]){o[k]=node.value;change()}
 }
}
function save(publish=false){
 sync()
 const task=pending.then(async()=>{
  if(!p||(!dirty&&rev&&!publish))return
  const gen=seq
  status('جارٍ الحفظ…')
  try{
   rev=await api(publish?'publish':'save',{body:p,levelRev})
   if(publish){pub=rev;paused=false}
   if(gen===seq){newEntry=false;dirty=false;refreshMeter();status((publish?'تم النشر':'المسودة محفوظة')+' · '+new Date().toLocaleTimeString('ar'))}
  }catch(e){status('تعذّر الحفظ');throw e}
 })
 pending=task.catch(()=>{})
 return task
}
function btn(label,fn,css='btn-label-primary',icon='',disabled=false){
 const ix=actions.push(fn)-1
 return `<button type="button" class="btn ${css}" data-action="${ix}" ${disabled?'disabled':''} aria-label="${esc(label)}" title="${esc(label)}">${icon?`<i aria-hidden="true" class="bx bx-${icon}"></i>`:''}${css.includes('icon')?'':esc(label)}</button>`
}
function opts(list,v){return list.map(([key,name])=>`<option value="${esc(key)}" ${String(key)===String(v)?'selected':''}>${esc(name)}</option>`).join('')}
function field(o,k,label,type='text',width=6,extra=''){
 const fid=nextId(),v=o[k]??''
 controls.push([o,k,type,fid])
 const dir=k.endsWith('en')?'ltr':k.endsWith('ar')?'rtl':'auto'
 const base=`id="${fid}" dir="${dir}" ${extra}`
 const el=Array.isArray(type)?`<select ${base} class="form-select">${opts(type,v)}</select>`:
 type==='rich'||type==='long'?`<textarea ${base} class="form-control" rows="4" ${type==='rich'?`data-guide-rich-text="${dir==='rtl'?'ar':'en'}"`:''}>${esc(v)}</textarea>`:
 type==='check'?`<label class="form-check form-switch py-2"><input id="${fid}" class="form-check-input" type="checkbox" ${v?'checked':''}> ${esc(label)}</label>`:
 `<input ${base} class="form-control" type="${type}" value="${esc(v)}">`
 return `<div class="col-md-${width}">${type==='check'?'':`<label for="${fid}" class="form-label">${esc(label)}</label>`}${el}</div>`
}
const num=(o,k,label,w=4,max=100,min=0)=>field(o,k,label,'number',w,`min="${min}" max="${max}" step="1"`)
const pair=(o,k='',name='الاسم',type='text')=>['ar','en'].map((l,i)=>field(o,k+l,name+(i?' بالإنجليزية *':' بالعربية *'),type,type==='rich'?12:6,type==='text'?'maxlength="200"':'')).join('')
const grid=s=>`<div class="row g-3">${s}</div>`, bar=s=>`<div class="learn-bar">${s}</div>`
const card=(name,content,buttons='')=>`<section class="card card-body mb-3"><div class="learn-bar mb-3"><h2 class="h5 mb-0 me-auto">${esc(name)}</h2>${buttons}</div>${content}</section>`
function bind(){
 controls.forEach(([o,k,t,fid])=>{
  const el=$(fid)
  if(!el)return
  const read=()=>{
   o[k]=t==='number'?(el.value===''?'':+el.value):t==='check'?el.checked:el.value
   change()
   if(k==='rank'){move(o.items,o.index,+el.value-1);return}
   if(k==='critical'||k==='allowedCriticalErrors')criticalInfo(current())
   if(t==='color')el.style.background=el.value
   if(k==='position'){const a=mi>=0?p.stages[si].materials:p.stages;const index=mi>=0?mi:si;a.splice(+el.value-1,0,a.splice(index,1)[0]);if(mi>=0)mi=+el.value-1;else si=+el.value-1}
   if(k==='min'||k==='max')ranges()
   if(['kind','mix','assessor','noPlacement','mode','noPractical','quickMode','noStagePractical','postMode','preMode'].includes(k)){sync();
    if(k==='assessor')delete o.trainer
    if(k==='kind'){o.options=o.kind==='boolean'?['صح','خطأ'].map((ar,i)=>({ar,en:i?'False':'True',correct:!i})):['',''].map(()=>({ar:'',en:'',correct:false}))}
    render()
   }
   if(k==='weight'&&$('weightSum'))weightInfo(current())
  }
  if(Array.isArray(t)){window.erpSearchSelect(el);jQuery(el).on('change.learn',read)}
  else if(t==='rich'){el.dataset.compactToolbar='';rich.push([el,o,k]);guideEditor.initialize(el,change)}
  else el.addEventListener('input',read)
 })
}
root.addEventListener('input',e=>{if(e.target.closest('.guide-ckeditor'))change()})
async function run(fn){
 if(busy)return
 busy=true;root.inert=true
 try{msg();sync();await fn()}catch(e){msg(e.message)}finally{
  busy=false;root.inert=false
  if(notice.textContent)notice.focus()
  else if(focusAfter){
   const target=body.querySelector(focusAfter)
   if(target){target.focus({preventScroll:true});target.scrollIntoView({block:'nearest'})}
  }
  focusAfter=''
 }
}
root.addEventListener('click',e=>{
 const b=e.target.closest('[data-action]')
 if(b){e.preventDefault();run(actions[b.dataset.action])}
})
window.addEventListener('beforeunload',e=>{if(dirty||busy){e.preventDefault();e.returnValue=''}})
root.addEventListener('keydown',e=>{if(e.key==='Enter'&&e.target.matches('input.form-control'))e.preventDefault()})
function arrange(arr,i,remove=true){
 const index=orders.push([arr,i])-1
 return `<span class="learn-move" draggable="true" data-move="${index}" title="اسحب للترتيب"><i class="bx bx-grid-vertical"></i></span>`+
 btn('للأعلى',()=>move(arr,i,i-1),'btn-sm btn-icon btn-label-secondary','up-arrow-alt',!i)+btn('للأسفل',()=>move(arr,i,i+1),'btn-sm btn-icon btn-label-secondary','down-arrow-alt',i===arr.length-1)+
 (remove?btn('إزالة',()=>{if(confirm('إزالة العنصر ومحتوياته من هذه المسودة؟')){arr.splice(i,1);change();render()}},'btn-icon btn-sm btn-label-danger','trash'):'')
}
async function move(arr,i,j){
 if(i===j||j<0||j>=arr.length)return
 const bounds=arr===levels?levels.map(l=>[l.min,l.max]):null
 arr.splice(j,0,arr.splice(i,1)[0])
 if(bounds)arr.forEach((l,n)=>{[l.min,l.max]=bounds[n]})
 if(arr===paths){
  try{await api('order',{paths:arr.map(({id,rev})=>({id,rev}))})}finally{await load()}
 }else{change();render()}
}
root.addEventListener('dragstart',e=>{
 const el=e.target.closest('[data-move]')
 if(el){drag=orders[el.dataset.move];e.dataTransfer.setData('text/plain',el.dataset.move)}
})
root.addEventListener('dragover',e=>{if(drag&&e.target.closest('.learn-row'))e.preventDefault()})
root.addEventListener('drop',e=>{
 const el=e.target.closest('.learn-row')?.querySelector('[data-move]')
 if(el&&drag){e.preventDefault();const [a,i]=drag,[b,j]=orders[el.dataset.move];if(a===b)run(()=>move(a,i,j))}
 drag=null
})
root.addEventListener('dragend',()=>drag=null)

function ranges(){
 let previous=-1,invalid=false
 levels.forEach((l,i)=>{
  const valid=v=>Number.isInteger(v)&&v>=0&&v<=100
  const problem=!valid(l.min)||!valid(l.max)?'أدخل عددين صحيحين بين 0 و100.':
    l.min>l.max?'يجب ألا تتجاوز البداية النهاية.':
    !i&&l.min!==0?'ابدأ المستوى الأول من 0%.':
    previous===100?'المستوى السابق ينتهي عند 100%. عدّل نهايته أولًا.':
    previous>=0&&l.min!==previous+1?`${l.min<=previous?'تداخل':'فجوة'} مع المستوى السابق. ابدأ من ${previous+1}%.`:
    i===levels.length-1&&l.max!==100?'أضف مستوى آخر أو اجعل نهاية المستوى الأخير 100%.':''
  $('range'+i).textContent=problem
  invalid=invalid||!!problem
  previous=valid(l.max)?l.max:-1
 })
 return !invalid
}
function levelPage(){
 tools.innerHTML=btn('إضافة مستوى',()=>{
  const last=levels.at(-1)?.max
  focusAfter='#learnField'+levels.length*9
  levels.push({id:id(),ar:'',en:'',min:!levels.length?0:Number.isInteger(last)&&last<100?last+1:'',max:'',color:'#3868cc'})
  change();render()
 },'btn-label-primary','plus')+btn('حفظ المستويات',async()=>{
  if(!ranges())throw Error('راجع نطاقات العلامات المبيّنة أسفل المستويات قبل الحفظ.')
  levelRev=await api('levels',{levels,rev:levelRev});dirty=false;msg('تم حفظ المستويات.','success')
 },'btn-primary','save')
 body.innerHTML=card('نطاقات تحديد المستوى',`<p>أدخل العلامات بأعداد صحيحة من 0 إلى 100. يشمل كل مستوى علامتَي البداية والنهاية.</p>
 <p class="text-muted">مثال: مبتدئ من 0 إلى 50، متوسط من 51 إلى 70، متقدم من 71 إلى 100.</p>`+
 levels.map((l,i)=>`<div class="learn-row">${grid(
 field(l,'ar','اسم المستوى بالعربية *','text',3)+field(l,'en','اسم المستوى بالإنجليزية *','text',3)+
 ['min','max'].map((k,j)=>field(l,k,(j?'إلى':'من')+' (%) *','number',2,`min="0" max="100" step="1" aria-describedby="range${i}"`)).join('')+
 field(l,'color','اللون' ,'color',1)+`<div class="col-md-1">${btn('حذف المستوى',()=>{if(confirm('حذف هذا المستوى عند الحفظ؟')){levels.splice(i,1);change();render()}},'btn-icon btn-label-danger','trash')}</div>`)}
 ${grid(pair(l,'desc','وصف المستوى','long').replaceAll(' *','')+field(l,'symbol','الرمز',[['','بدون رمز'],['⭐','⭐ نجمة'],['🏅','🏅 ميدالية'],['🏆','🏆 كأس']])+field(l,'mandatory','إلزامي · لا يمكن تجاوزه','check'))}${arrange(levels,i,false)}
 <div class="text-danger mt-1" aria-live="polite" id="range${i}"></div></div>`).join(''))
 ranges()
}
const bank=(mode='required')=>({mode,bestScore:p?.bestScore??false,count:p?.count??1,pass:p?.pass??70,tries:p?.tries??3,minutes:p?.minutes??0,wait:p?.wait??0,shuffle:p?.shuffle??true,show:p?.show??false,showAfterPass:p?.showAfterPass??false,criticalLimit:0,mix:false,easy:0,medium:0,hard:0,questions:[]})
const base=()=>({id:id(),ar:'',en:'',descar:'',descen:'',goals:[],outcomes:[],allowedCriticalErrors:0,days:1,checks:[],assessor:'',pass:70,notesar:'',notesen:''})
const mat=(unit=p?.stages?.[si])=>({id:id(),ar:'',en:'',files:[],noDownload:unit?.noDownload??p?.noDownload,post:bank(unit?.quickMode??p?.quickMode)})
const stage=()=>({...base(),level:'',pre:bank(p?.preMode),post:bank(p?.postMode),quickMode:p?.quickMode??'required',noDownload:p?.noDownload,noPractical:p?.noStagePractical,pass:p?.pass??70,materials:[]})
function clone(item){
 const x=structuredClone(item)
 x.id=id()
 if(x.stages)x.stages=x.stages.map(clone)
 if(x.materials)x.materials=x.materials.map(clone)
 return x
}
async function load(){
 clearTable()
 clearTimeout(timer)
 newEntry=false;p=null;view='list';preview=false;si=mi=qi=-1;tab=0;dirty=false;pid=null;rev=0
 body.innerHTML='';tools.innerHTML=''
 if(brand.value){
  const r=await api('list',{catalog})
  defaults={...defaultValues,...r.settings};settingsRev=r.settingsRev||0;levels=r.levels;paths=r.paths;for(const x of paths)x.stages=JSON.parse(x.outline||"[]");roles=r.roles;levelRev=r.rev
 }
 render()
}
function current(){return mi>=0?p.stages[si].materials[mi]:si>=0?p.stages[si]:p}
function go(to,s=-1,m=-1,t=0,b='',q=-1){
 if(m>=0&&mi<0)enteredFromStage=view==='edit'&&si>=0&&tab===4
 view=to;si=s;mi=m;tab=t;mode=b;qi=q
 render();root.scrollIntoView({block:'start'})
}
function start(doc){
 p=doc;pid=p.id;rev=0;pub=null;paused=false;if(doc.ar)change();go('edit')
}
function openStages(key){
 sessionStorage.setItem('learn-brand',brand.value)
 // Allow run() to release its busy guard before internal navigation.
 setTimeout(()=>location.assign('Learning.aspx?view=stages&path='+encodeURIComponent(key)),0)
}
let statusGroup='all'
let fromTree=false,enteredFromStage=false
async function openPath(row){
 fromTree=nested
 pathFilter=row.id
 const r=await api('get',{id:row.id})
 p=upgrade(r.body);pid=row.id;rev=r.rev;pub=r.pub;paused=r.paused
 const last=!nested&&resumePoint()
 if(last)go('edit',...last);else go(nested?'tree':'edit')
}
let pathFilter=new URLSearchParams(location.search).get('path')||'',stageFilter='',listTable=null,tableState=null
const isLesson=catalog==='materials',nested=bankMode||isLesson||catalog==='stages'
let qFilters={},qPage=0
function questionDirectory(){
 const banks=[]
 for(const x of paths)for(const [i,s] of x.stages.entries()){
  const add=(kind,list,j=-1)=>banks.push({key:String(banks.length),x,s,i,j,kind,list,m:s.materials[j],
   title:[x.ar,s.ar,s.materials[j]?.ar,kind].filter(Boolean).join(' / ')})
  add('قبلي',s.before)
  add('بعدي',s.after)
  s.materials.forEach((m,j)=>add('سريع',m.quick,j))
 }
 fromTree=false
 if(!banks.length){body.innerHTML=card('بنك الأسئلة','أضف مراحل لمسارات هذه العلامة أولًا.');return}
 const rows=banks.flatMap(b=>b.list.map((q,n)=>({b,q,n})))
 const options=banks.map(b=>[b.key,b.title])
 const select=(k,title,items)=>`<label class="form-label">${title}<select id="qb-${k}" class="form-select">${opts([['','الكل'],...items],qFilters[k])}</select></label>`
 const counts=['قبلي','بعدي','سريع'].map(k=>'<span class="badge bg-label-primary">'+k+' · '+rows.filter(r=>r.b.kind===k).length+'</span>').join('')
 body.innerHTML=card('أسئلة العلامة · '+rows.length,
 '<div class="bank-search"><label class="form-label">البحث بالعربية أو الإنجليزية<input id="qb-search" class="form-control" type="search" placeholder="السؤال أو المرحلة أو المادة"></label>'+
 select('path','المسار',paths.map(x=>[x.id,x.ar]))+select('kind','الاختبار',['قبلي','بعدي','سريع'].map(v=>[v,v]))+select('level','الصعوبة',difficulties)+select('status','الحالة',[['on','فعّال'],['off','غير فعّال']])+select('type','نوع السؤال',[['single','اختيار واحد'],['boolean','صح أو خطأ'],['order','ترتيب الخطوات'],['match','المطابقة']])+'</div>',counts)+
 card('إدارة البنوك',`<div class="learn-bar"><label class="form-label flex-grow-1">البنك المستهدف<select class="form-select" id="qb-target">${opts([['','اختر المرحلة أو المادة'],...options],qFilters.target)}</select></label>
 <button type="button" class="btn btn-primary" id="qb-open">فتح البنك وإضافة أسئلة</button>
 <button type="button" class="btn btn-label-primary" id="qb-copy">نسخ المحدّد إلى البنك</button></div>
 <div class="learn-bar my-2"><span id="qb-total" role="status" class="me-auto"></span><button type="button" id="qb-prev" class="btn btn-label-secondary">السابق</button><button type="button" id="qb-next" class="btn btn-label-secondary">التالي</button></div>
 <div class="table-responsive"><table class="table table-hover type-table"><thead><tr><th>تحديد</th><th>السؤال</th><th>المصدر</th><th>النوع</th><th>الصعوبة</th><th>الوزن</th><th>الخيارات</th><th>الإجراء</th></tr></thead><tbody id="qb-rows"></tbody></table></div>`)
 const picked=new Set(),size=20
 const query=$('qb-search')
 query.value=qFilters.search||''
 function refresh(){
  const matches=rows.filter(({q,b})=>(!qFilters.path||b.x.id===qFilters.path)&&(!qFilters.kind||b.kind===qFilters.kind)&&(!qFilters.level||q.difficulty===qFilters.level)&&(!qFilters.type||q.kind===qFilters.type)&&(!qFilters.status||qFilters.status===(q.inactive?'off':'on'))&&[q.category,q.ar,q.en,b.title,b.x.en,b.s.en,b.m?.en].join(' ').toLowerCase().includes(query.value.trim().toLowerCase()))
  qPage=Math.min(qPage,Math.max(0,Math.ceil(matches.length/size)-1))
  $('qb-total').textContent='النتائج '+matches.length+' · صفحة '+(qPage+1)+' · المحدّد '+picked.size
  $('qb-prev').disabled=!qPage
  $('qb-next').disabled=(qPage+1)*size>=matches.length
  $('qb-copy').disabled=!picked.size
  const page=matches.slice(qPage*size,(qPage+1)*size)
  $('qb-rows').innerHTML=page.map(({q,b},i)=>`<tr><td><input class="form-check-input" type="checkbox" aria-label="تحديد ${esc(q.ar)}" ${picked.has(page[i])?'checked':''}></td><td>${esc(q.ar)} ${q.inactive?'· غير فعّال':''}<small dir="ltr" class="text-muted d-block">${esc(q.en)}</small></td><td>${esc(b.title)}</td><td>${({single:'اختيار واحد',boolean:'صح أو خطأ',order:'ترتيب الخطوات',match:'المطابقة'})[q.kind]||'—'}</td><td>${difficulties.find(d=>d[0]===q.difficulty)?.[1]||'—'}</td><td>${esc(q.weight)}</td><td>${q.answers}</td><td><button class="btn btn-sm btn-label-primary" type="button">تعديل</button></td></tr>`).join('')||'<tr><td colspan="8">لا توجد أسئلة مطابقة.</td></tr>'
  $('qb-rows').querySelectorAll('input').forEach((el,i)=>el.onchange=()=>{if(el.checked)picked.add(page[i]);else picked.delete(page[i]);refresh();$('qb-rows').querySelectorAll('input')[i].focus()})
  $('qb-rows').querySelectorAll('button').forEach((el,i)=>el.onclick=()=>run(()=>open(page[i].b,page[i].n)))
 }
 function pool(doc,b){
  const s=doc.stages[b.i]
  return (b.j>=0?s.materials[b.j].post:b.kind==='قبلي'?s.pre:s.post).questions
 }
 async function open(b,n=-1,copy=false){
  if(!b)throw Error('اختر البنك المستهدف أولًا.')
  const cache=new Map()
  async function get(x){
   if(!cache.has(x.id)){
    const r=await api('get',{id:x.id})
    if(x.rev!==r.rev)throw Error('تغيّر المحتوى. حدّث الصفحة لتجنّب تعديل سؤال آخر.')
    cache.set(x.id,r)
   }
   return cache.get(x.id)
  }
  const r=await get(b.x)
  if(copy){
   if([...picked].some(v=>v.b===b))throw Error('اختر بنكًا مختلفًا عن المصدر.')
   if(!confirm('نسخ '+picked.size+' سؤال إلى مسودة '+b.title+'؟'))return
   const copies=[]
   for(const source of picked)copies.push(structuredClone(pool((await get(source.b.x)).body,source.b)[source.n]))
   pool(r.body,b).push(...copies)
  }
  p=upgrade(r.body);pid=b.x.id;rev=r.rev;pub=r.pub;paused=r.paused
  go('edit',b.i,b.j,b.j>=0?2:b.kind==='قبلي'?3:5,'',n)
  if(copy){change();await save();msg('تم النسخ إلى المسودة.','success')}
 }
 for(const k of ['path','kind','level','type','status','target']){
  const el=$('qb-'+k)
  window.erpSearchSelect(el)
  jQuery(el).on('change.learn',()=>{qFilters[k]=el.value;if(k!=='target'){qPage=0;refresh()}})
 }
 query.oninput=()=>{qFilters.search=query.value;qPage=0;refresh()}
 $('qb-open').onclick=()=>run(()=>open(banks[$('qb-target').value]))
 $('qb-copy').onclick=()=>run(()=>open(banks[$('qb-target').value],-1,true))
 $('qb-prev').onclick=()=>{qPage--;refresh()}
 $('qb-next').onclick=()=>{qPage++;refresh()}
 refresh()
}
function listing(){
 const selected=paths.find(x=>x.id===pathFilter)
 if(!selected)pathFilter=''
 const stages=selected?.stages||[]
 if(!stages.some(s=>s.id===stageFilter))stageFilter=''
 const name=(x,f)=>x.ar||x.en||f
 const picker=(key,label,items,val,placeholder)=>`<div class="col-md-4"><label class="form-label" for="${key}">${label}</label><select id="${key}" class="form-select">${opts([['',placeholder],...items.map((x,i)=>[x.id,[x.ar,x.en].filter(Boolean).join(' · ')||'بدون اسم '+(i+1)])],val)}</select></div>`
 async function child(x,s,m,copy=false,t=0){
  fromTree=false
  const r=await api('get',{id:x.id}),doc=upgrade(r.body)
  let i=doc.stages.findIndex(v=>v.id===s?.id),j=doc.stages[i]?.materials.findIndex(v=>v.id===m?.id)??-1
  if(s&&i<0||m&&j<0)throw Error('تغيّرت البيانات. حدّث الصفحة وحاول مجددًا.')
  p=doc;pid=x.id;rev=r.rev;pub=r.pub;paused=r.paused
  if(isLesson&&!m)j=p.stages[i].materials.push(mat(p.stages[i]))-1
  else if(!s)i=p.stages.push(stage())-1
  if(copy){
   const a=isLesson?p.stages[i].materials:p.stages
   const c=clone(a[isLesson?j:i])
   c.ar+=' (نسخة)';c.en+=' (copy)'
   if(isLesson)j=a.push(c)-1
   else i=a.push(c)-1
  }
  newEntry=!copy&&(isLesson?!m:!s)
  if(copy)change()
  go('edit',i,j,t)
 }
 const add=()=>{
  if(!nested)return start({...base(),...defaults,validDays:0,stages:[],pos:paths.length+1})
  if(!selected||isLesson&&!stageFilter){
   if(!paths.length)return msg('أضف مسارًا تعليميًا أولًا.','warning')
   const draw=(x)=>{
    clearTable()
    $('learnFilters').querySelectorAll('.learn-extra').forEach(el=>el.hidden=true)
    $('learnFilters').firstElementChild.className='col-md-5'
    const units=x?.stages||[]
    tools.innerHTML='<span class="text-muted">'+(isLesson?'اختر المسار ثم المرحلة، وتابع لإدخال بيانات المادة.':'اختر المسار الذي تريد إضافة المرحلة إليه.')+'</span>'
    body.innerHTML=card(isLesson?'إضافة مادة تعليمية':'إضافة مرحلة',grid(
     picker('newPath','المسار التعليمي *',paths,x?.id||'','اختر المسار')+
     (isLesson&&x?picker('newStage','المرحلة *',units,'','اختر المرحلة'):''))+
     (isLesson&&x&&!units.length?'<p class="mt-3">أضف مرحلة لهذا المسار أولًا.</p>':'')+
     '<div class="mt-4">'+bar(btn('متابعة',()=>{
      const unit=units.find(v=>v.id===$('newStage')?.value)
      if(!x||isLesson&&!unit)return msg('أكمل اختيار البيانات المطلوبة.')
      pathFilter=x.id;stageFilter=unit?.id||''
      return child(x,unit)
     },'btn-primary','',!x||isLesson)+btn('إلغاء',render,'btn-label-secondary'))+'</div>')
    window.erpSearchSelect($('newPath'))
    jQuery('#newPath').on('change.learn',()=>draw(paths.find(v=>v.id===$('newPath').value)))
    if($('newStage')){
     window.erpSearchSelect($('newStage'))
     jQuery('#newStage').on('change.learn',()=>{body.querySelector('button.btn-primary').disabled=!$('newStage').value})
    }
   }
   return draw(selected)
  }
  return child(selected,isLesson?stages.find(s=>s.id===stageFilter):null)
 }
 const entity=isLesson?'المادة':nested?'المرحلة':'المسار'
 tools.innerHTML=btn(isLesson?'إضافة مادة تعليمية':nested?'إضافة مرحلة':'إضافة مسار تعليمي',add,'btn-primary','plus')
 tools.firstElementChild.classList.add('w-100')
 tools.className='col-md-3 d-flex align-items-end'
 $('learnFilters').firstElementChild.className=isLesson?'col-md-3':nested?'col-md-4':'col-md-9'
 const filters=(nested?picker('pathFilter','المسار التعليمي',paths,pathFilter,'جميع المسارات').replace('col-md-4',isLesson?'learn-extra col-md-3':'learn-extra col-md-5'):'')+
 (isLesson?picker('stageFilter','المرحلة',stages,stageFilter,selected?'جميع المراحل':'اختر المسار أولًا').replace('col-md-4','learn-extra col-md-3'):'')
 tools.insertAdjacentHTML('beforebegin',filters)
 const headers=isLesson?['المادة التعليمية','المسار','المرحلة','الترتيب','الفيديو','المرفقات','أسئلة']:nested?['المرحلة','المسار','المستوى','الترتيب','الأيام','المواد','قبلي / بعدي']:['الاسم','العلامة','الترتيب','المراحل','المواد','الأسئلة','الأيام','الحالة']
 function filter(key,fn){
  const el=$(key)
  window.erpSearchSelect(el)
  jQuery(el).on('change.learn',()=>run(()=>{fn(el.value);clearTable();tableState=null;render()}))
 }
 if(nested)filter('pathFilter',v=>{pathFilter=v;stageFilter=''})
 if(isLesson){$('stageFilter').disabled=!selected;filter('stageFilter',v=>stageFilter=v)}
 const all=[]
 paths.forEach((x,i)=>{
  if(!nested)return all.push({x,i,item:x})
  if(pathFilter&&x!==selected)return
  x.stages.forEach((s,k)=>{
   if(stageFilter&&s.id!==stageFilter)return
   if(!isLesson)return all.push({x,s,i:k,item:s})
   s.materials.forEach((m,j)=>all.push({x,s,m,i:j,item:m}))
  })
 })
 const stat=(label,value,color,icon,group)=>`<div class="${nested?'col-4':'col-6 col-lg-3'}"><div role="button" tabindex="0" data-stat="${group}" aria-pressed="${group===statusGroup}" class="card type-stat-card h-100 ${group===statusGroup?'border border-primary':''}"><div class="card-body d-flex justify-content-between align-items-start"><div><span>${label}</span><div class="type-stat-count">${value}</div></div><span class="badge rounded type-stat-icon bg-label-${color}"><i class="bx bx-${icon}"></i></span></div></div></div>`
 const grouped=isLesson?all.filter(r=>r.m.video).length:nested?all.filter(r=>r.s.materials.length).length:paths.filter(x=>x.pub&&!x.paused).length
 const stats=stat('الإجمالي',all.length,'primary','grid-alt','all')+
  stat(isLesson?'بفيديو':nested?'تحتوي على مواد':'منشور',grouped,'success','check-circle','ready')+
  stat(isLesson?'بدون فيديو':nested?'بدون مواد':'مسودة',nested?all.length-grouped:paths.filter(x=>!x.pub&&!x.paused).length,'warning','edit','draft')+
  (nested?'':stat('موقوف',paths.filter(x=>x.paused).length,'danger','pause-circle','paused'))
 const visible=all.filter(({x,s,m})=>{
  if(statusGroup==='all')return true
  if(!nested&&x.paused)return statusGroup==='paused'
  return Boolean(isLesson?m.video:nested?s.materials.length:x.pub)===(statusGroup==='ready')
 })
 const help=isLesson?'اختر المسار والمرحلة لإضافة مادة تعليمية أو تصفية المواد.':nested?'اختر المسار لإدارة محتواه ومراجعة جاهزيته للنشر.':'أضف مسارًا لإعداد بياناته ومراحله ومواده خطوة بخطوة، أو اختر تعديل للعودة إلى آخر خطوة على هذا المتصفح.'
 body.innerHTML=`<div id="stats" class="row g-3 mb-4">${stats}</div>
 <section id="listing"><div class="card"><div class="card-header type-flex align-items-center flex-wrap gap-2"><p class="mb-0 me-auto">${help}</p>
 ${selected&&!isLesson?btn('إدارة المحتوى',()=>openPath(selected),'btn-primary','folder-open'):''}</div>
 <div class="table-responsive"><table id="ERPTable" class="table type-table w-100" data-enhanced="1" data-number-visible-rows="1">
 <thead><tr><th class="admin-serial">#</th>${[...headers,'الإجراءات'].map(h=>'<th scope="col">'+h+'</th>').join('')}</tr></thead><tbody></tbody></table></div></div></section>`
 function remove(x,s,m,item){
  const el=$('learnDelete'),modal=bootstrap.Modal.getOrCreateInstance(el)
  $('learnDeleteText').textContent='هل تريد حذف '+entity+' «'+name(item,'بدون اسم')+'»؟'+(nested?' سيُحذف من المسودة فقط.':'')
  $('learnConfirm').onclick=()=>{
   $('learnConfirm').onclick=null
   el.addEventListener('hidden.bs.modal',()=>run(async()=>{
    if(!nested)await api('delete',{id:x.id,rev:x.rev})
    else{
     const r=await api('get',{id:x.id})
     const parent=m?r.body.stages.find(v=>v.id===s.id):r.body
     const items=m?parent?.materials:parent.stages
     const index=items?.findIndex(v=>v.id===item.id)??-1
     if(index<0||r.rev!==x.rev)throw Error('تغيّرت البيانات. حدّث الصفحة قبل الحذف.')
     if(!m&&items[index].materials.length)throw Error('لا يمكن حذف مرحلة مرتبطة بمواد تعليمية.')
     items.splice(index,1)
     await api('save',{id:x.id,rev:r.rev,body:r.body,levelRev})
    }
    await load();msg('تم حذف '+entity+'.','success')
   }),{once:true})
   modal.hide()
  }
  modal.show()
 }
 body.querySelectorAll('[data-stat]').forEach(el=>{
  el.onclick=()=>run(()=>{statusGroup=el.dataset.stat;clearTable();tableState=null;render();focusAfter='[data-stat="'+statusGroup+'"]'})
  el.onkeydown=e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();el.click()}}
 })
 $('ERPTable').tBodies[0].innerHTML=visible.map(({x,s,m,i,item})=>{
   const action=(text,icon,fn,color='secondary')=>{
    const key=actions.push(fn)-1
    return `<button type="button" data-action="${key}" class="btn btn-icon text-${color}" title="${text}" aria-label="${text} ${esc(name(item,'بدون اسم'))}"><i class="fa-solid fa-${icon}" aria-hidden="true"></i></button>`
   }
   let ops=action('تعديل '+entity,'pen-to-square',()=>nested?child(x,s,m):openPath(x))+
    action('نسخ '+entity,'copy',()=>nested?child(x,s,m,true):copyPath(x))
   if(!nested){
    if(x.pub)ops+=action('سجل الإصدارات','clock-rotate-left',async()=>{
     const history=await api('versions',{id:x.id})
     clearTable();tools.innerHTML=''
     body.innerHTML=card('إصدارات '+x.ar,history.map(h=>bar('<strong>الإصدار '+esc(h.rev)+'</strong><span class="me-auto">'+esc(h.title)+'</span><bdi>'+esc(new Date(h.created+'Z').toLocaleString('ar-JO'))+'</bdi> · '+esc(h.actor)+btn('مقارنة واستعادة',()=>compareVersion(x,h),'btn-sm btn-label-primary'))).join(''),btn('العودة للمسارات',render))
    })
    ops+=action('إدارة المراحل والمحتوى','layer-group',()=>openStages(x.id),'primary')
    if(x.pub&&!x.paused)ops+=action('إيقاف','pause',async()=>{if(confirm('إيقاف نشر المسار؟')){await api('pause',{id:x.id,rev:x.rev});await load()}},'warning')
   }else ops+=action(isLesson?'الاختبار السريع':'مواد المرحلة',isLesson?'list-check':'video',()=>child(x,s,m,false,isLesson?2:4))
   ops+=action('حذف '+entity,'trash-can',()=>remove(x,s,m,item),'danger')
   const cells=[esc(item.ar||'بدون اسم')+'<small class="d-block text-muted" dir="ltr">'+esc(item.en)+'</small>']
   if(isLesson)cells.push(esc(name(x,'بدون اسم')),esc(name(s,'بدون اسم')),i+1,m.video?'مرفوع':'مطلوب',m.files,m.questions)
   else if(nested)cells.push(esc(name(x,'بدون اسم')),esc(levels.find(l=>l.id===s.level)?.ar||'غير محدد'),i+1,esc(s.days),s.materials.length,'<bdi>'+s.pre+' / '+s.post+'</bdi>')
   else cells.push(esc(brand.selectedOptions[0].text),esc(x.pos),x.stages.length,x.stages.flatMap(a=>a.materials).length,x.stages.reduce((n,a)=>n+a.pre+a.post+a.materials.reduce((k,v)=>k+v.questions,0),0),esc(x.days),`<span class="badge bg-label-${x.pub&&!x.paused?'success':'secondary'}">${x.paused?'موقوف':!x.pub?'مسودة':x.pub===x.rev?'منشور':'منشور مع مسودة'}</span>`)
   return '<tr><td data-title="#" data-row-number="1"></td>'+cells.map((c,n)=>`<td data-title="${headers[n]}">${c}</td>`).join('')+'<td data-title="الإجراءات"><div class="type-flex type-row-actions">'+ops+'</div></td></tr>'
 }).join('')
 CRMList.initializeTable()
 listTable=jQuery('#ERPTable').DataTable()
 if(tableState){
  listTable.search(tableState.search).order(tableState.order).page.len(tableState.length).draw()
  listTable.page(Math.min(tableState.page,Math.max(0,listTable.page.info().pages-1))).draw('page')
 }
}
function clearTable(){
 if(!listTable)return
 tableState={search:listTable.search(),order:listTable.order(),length:listTable.page.len(),page:listTable.page()}
 listTable.destroy()
 listTable=null
}
function copyPath(x){
 clearTable();tools.innerHTML=''
 const target={brand:brand.value}
 body.innerHTML=card('نسخ المسار كمسودة',grid(field(target,'brand','العلامة المستهدفة',brands.map(b=>[b.id,b.ar])))+'<p class="mt-3">عند النسخ لعلامة أخرى، أعد اختيار مستويات المراحل قبل النشر.</p>'+bar(btn('نسخ المسار',async()=>{
  const doc=clone(upgrade((await api('get',{id:x.id})).body))
  if(target.brand!==brand.value){doc.stages.forEach(s=>s.level='');for(const o of [doc,...doc.stages])delete o.trainer;brand.value=target.brand;previous=brand.value;sessionStorage.setItem('learn-brand',previous);jQuery(brand).trigger('change.select2');await load()}
  doc.ar+=' (نسخة)';doc.en+=' (copy)';doc.pos=paths.length+1;start(doc)
 },'btn-primary')+btn('رجوع',render)))
 bind()
}

const sum=items=>items.reduce((s,x)=>s+Number(x.weight||0),0)
const validPair=(x,k='')=>/[ء-ي]/.test(x[k+'ar'])&&/[a-z]/i.test(String(x[k+'en']).replace(/<[^>]*>/g,''))

function upgrade(doc){
 for(const o of [doc,...doc.stages]){
  for(const [key,old] of [['goals','goal'],['outcomes','out']]){
   if(Array.isArray(o[key]))continue
   const texts=['ar','en'].map(lang=>{
    const fragment=DOMPurify.sanitize(o[old+lang]||'',{RETURN_DOM_FRAGMENT:true})
    fragment.querySelectorAll('br,p,li,div').forEach(n=>n.after('\n'))
    return fragment.textContent.trim().split(/\n+/).map(s=>s.trim()).filter(Boolean)
   })
   o[key]=Array.from({length:Math.max(...texts.map(a=>a.length))},(_,i)=>({ar:texts[0][i]||'',en:texts[1][i]||''}))
  }
  o.allowedCriticalErrors??=0
  o.assessor=({branch:'2',department:'6'})[o.assessor]??String(o.assessor||'')
  if(!roles.some(r=>String(r.id)===o.assessor))o.assessor=''
  delete o.trainer
 }
 return doc
}
function available(x){return roles.some(r=>String(r.id)===x.assessor&&r.available)}
function criticalCount(o){return o.checks.filter(c=>c.critical).length}
function allowed(o){return Number.isInteger(o.allowedCriticalErrors)&&o.allowedCriticalErrors>=0&&o.allowedCriticalErrors<=criticalCount(o)}
function criticalInfo(o){
 const el=$('criticalInfo')
 if(!el)return
 const n=criticalCount(o)
 el.classList.toggle('text-danger',!allowed(o))
 el.textContent=!allowed(o)?`أدخل عددًا صحيحًا من 0 إلى ${n}، وهو عدد البنود الحرجة.`:
  !n?'حدّد البنود الحرجة أولًا لتتمكن من السماح بأخطاء فيها.':
  !Number(o.allowedCriticalErrors)?'أي خطأ في بند حرج يمنع الاجتياز حتى مع بلوغ علامة النجاح.':
  `عدد البنود الحرجة ${n}. الحد الأقصى للأخطاء فيها ${o.allowedCriticalErrors}. تبقى علامة النجاح مطلوبة.`
 $('learnField2').max=n
}
function entries(o,key){
 const a=o[key],label=key==='goals'?'هدف':'نتيجة',plural=key==='goals'?'الأهداف':'النتائج'
 function add(){
  focusAfter='#learnField'+controls.length
  a.push({ar:'',en:''});change();render()
 }
 const rows=a.map((row,i)=>{
  const order={rank:i+1,items:a,index:i}
  const commit=async()=>{
   if(!validPair(row))throw Error('أدخل الاسم بالعربية والإنجليزية.')
   await save();msg('تم حفظ '+(key==='goals'?'الهدف':'النتيجة')+' في المسودة.','success')
  }
  return `<div class="learn-row learn-entry">${grid(field(row,'ar','الاسم بالعربية *','text',5)+field(row,'en','الاسم بالإنجليزية *','text',5)+field(order,'rank','الترتيب *',a.map((_,j)=>[j+1,j+1]),2))}
  ${bar(`<span class="badge bg-label-secondary">${i+1}</span>`+arrange(a,i)+btn('حفظ وإضافة آخر',async()=>{await commit();msg();add()},'btn-sm btn-label-primary','plus')+btn('حفظ '+(key==='goals'?'الهدف':'النتيجة'),commit,'btn-sm btn-primary ms-auto','save'))}</div>`
 })
 return `<p>أضف ${plural} باللغتين. لتعديل الترتيب اختر رقمًا أو اسحب بالمقبض أو استخدم الأسهم.</p>`+
 rows.join('')+btn('إضافة '+label,add,'btn-label-primary mt-3','plus')
}
function answerTable(q){
 if(['order','match'].includes(q.kind)){
  const match=q.kind==='match'
  return '<p class="alert alert-info">'+(match?'ضع كل عنصر والعبارة المطابقة له في الصف نفسه.':'أدخل العناصر بالترتيب الصحيح.')+' يختار الموظف المجموعة الصحيحة من بين مجموعات مختلفة.</p>'+
  q.options.map((o,i)=>'<div class="learn-row">'+bar('<strong>'+(i+1)+'</strong>'+arrange(q.options,i,false)+btn('حذف العنصر',()=>{q.options.splice(i,1);change();render()},'btn-label-danger btn-sm','trash',q.options.length<=2))+grid(pair(o,'','العنصر')+(match?pair(o,'match','المطابقة'):''))+'</div>').join('')
 }
 const fixed=q.kind==='boolean'
 function input(o,k,i){
  const fid=nextId()
  controls.push([o,k,'text',fid])
  const label=k==='ar'?'بالعربية':'بالإنجليزية'
  return `<input id="${fid}" dir="${k==='ar'?'rtl':'ltr'}" class="form-control" aria-label="الإجابة ${i+1} ${label}" placeholder="${label}" value="${esc(o[k])}" ${fixed?'readonly':''}>`
 }
 return `<div class="learn-bar mt-4 mb-2"><h3 class="h6 mb-0 me-auto">الإجابات</h3><span>حدّد إجابة صحيحة واحدة</span></div>
 <table class="table align-middle learn-answers"><thead><tr><th scope="col">الإجابة بالعربية</th><th scope="col">الإجابة بالإنجليزية</th><th scope="col">صحيحة</th><th scope="col">حذف</th></tr></thead><tbody>`+
 q.options.map((opt,i)=>`<tr><td>${input(opt,'ar',i)}</td><td>${input(opt,'en',i)}<details><summary>صورة الإجابة</summary>${grid(upload(opt,'image','صورة اختيارية'))}</details></td>
 <td><input class="form-check-input" type="radio" name="learnAnswer" data-choice="${i}" aria-label="تحديد الإجابة ${i+1} كإجابة صحيحة" ${opt.correct?'checked':''}></td>
 <td>${btn('حذف الإجابة '+(i+1),()=>{q.options.splice(i,1);change();render()},'btn-sm btn-icon btn-label-danger','trash',fixed||q.options.length<=2)}</td></tr>`).join('')+
 '</tbody></table>'
}
root.addEventListener('change',e=>{
 if(!e.target.matches('[data-choice]'))return
 const q=current()[mi<0&&tab===3?'pre':'post'].questions[qi]
 q.options.forEach((o,i)=>o.correct=i===+e.target.dataset.choice)
 change()
})
const problems=()=>{
 const errors=[]
 const need=(ok,txt,s,m,t)=>{if(!ok)errors.push([txt,()=>go('edit',s,m,t),s,m,t])}
 let prev=-1
 for(const [i,x] of [p,...p.stages].entries()){
  const s=i-1, name=x.ar||(i?'المرحلة '+i:'المسار')
  need(validPair(x)&&validPair(x,'desc')&&x.days>0&&(i?x.level:p.video&&p.pos>0),name+' — استكمل البيانات الأساسية',s,-1,0)
  need(x.goals.length&&x.goals.every(v=>validPair(v)),name+' — الأهداف',s,-1,1)
  need(x.outcomes.length&&x.outcomes.every(v=>validPair(v)),name+' — النتائج المتوقعة',s,-1,2)
  if(!x.noPractical)need(available(x)&&x.pass>0&&allowed(x)&&sum(x.checks)===100&&x.checks.every(item=>validPair(item)),name+' — مسؤول الفحص وبنوده والأخطاء الحرجة ومجموع الأوزان 100',s,-1,i?6:3)
  if(!i)continue
  const rank=levels.findIndex(l=>l.id===x.level)
  need(rank>=0&&rank>=prev&&rank<=prev+1,name+(rank<0?' — اختر مستوى من مستويات العلامة الحالية':' — راجع تسلسل المستويات'),s,-1,0)
  prev=rank
  need(x.materials.length>0,name+' — أضف مادة تعليمية واحدة على الأقل',s,-1,4)
  const check=(b,m,t,label)=>{
   if(b.mode==='off')return
   const qs=b.questions.filter(q=>!q.inactive)
   const sufficient=['easy','medium','hard'].every(k=>qs.filter(q=>q.difficulty===k).length>=b[k])
   const total =['easy','medium','hard'].reduce((a,d)=>a+Number(b[d]),0)
   need(b.count>0&&qs.length>=b.count&&qs.every(questionOK)&&qs.some(q=>q.weight>0)&&new Set(qs.map(q=>q.ar.trim())).size===qs.length&&(!b.mix||total===b.count&&sufficient),name+' — '+label,s,m,t)
  }
  check(x.pre,-1,3,'أسئلة الاختبار القبلي')
  check(x.post,-1,5,'أسئلة الاختبار البعدي')
  x.materials.forEach((m,j)=>{
   need(validPair(m),name+' — اسم المادة '+(j+1),s,j,0)
   need(m.video,name+' — فيديو المادة '+(j+1),s,j,1)
   check(m.post,j,2,'اختبار المادة '+(j+1))
  })
 }
 if(p.noPlacement)need(levels.some(l=>l.id===p.startLevel),'حدّد مستوى البداية',-1,-1,0)
 else if(p.stages.length)need(p.stages.some(s=>s.pre.mode!=='off'),'فعّل بنكًا قبليًا أو اختر مستوى بداية ثابتًا',-1,-1,0)
 if(!p.stages.length||prev!==levels.length-1)errors.push(['أضف مرحلة لكل مستوى من مستويات العلامة.',()=>{go('tree');focusAfter='[aria-label="إضافة مرحلة"]'}])
 return errors
}
const url=(f,download=false)=>'Learning.ashx?asset='+encodeURIComponent(f.id)+(download?'&download=1':'')
const media=(f,k)=>!f?'':k==='image'?`<img src="${url(f)}" alt="${esc(f.name)}">`:k==='video'?`<video preload="metadata" controls src="${url(f)}" aria-label="${esc(f.name)}"></video>`:`<a href="${url(f,true)}">${esc(f.name)}</a>`
function upload(o,k,label){
 const multi=k==='files',accept=multi?'.pdf,.docx,.pptx,.xlsx,.jpg,.jpeg,.png':k==='video'?'.mp4':'.jpg,.jpeg,.png'
 const list=multi?o[k]:o[k]?[o[k]]:[]
 const ix=actions.push(async el=>{
  const files=[...el.files],progress=el.nextElementSibling
  progress.hidden=false
  try{
   for(const f of files){
    progress.value=0
    status('جارٍ رفع '+f.name)
    if(!accept.split(',').includes('.'+f.name.split('.').pop().toLowerCase()))throw Error('اختر ملفًا من الأنواع المحددة.')
    const result=await api('upload',{},f,progress)
    if(multi)o[k].push(result);else o[k]=result
    change()
   }
  }finally{render()}
 })-1
 return `<div class="col-lg-${multi||o.options?12:6}"><label class="form-label" for="up${ix}">${label}</label><input class="form-control" type="file" id="up${ix}" accept="${accept}" data-upload="${ix}" ${multi?'multiple':''}><progress max="100" value="0" hidden></progress>
 <small class="text-muted" dir="ltr">${accept} · ${k==='video'?512:20} MB</small>`+
 list.map((file,i)=>`<div class="learn-media">${media(file,k)}${bar((multi?'':esc(file.name))+btn('إزالة الملف',()=>{if(multi)o[k].splice(i,1);else delete o[k];change();render()},'btn-icon btn-sm btn-label-danger','x'))}</div>`).join('')+'</div>'
}
root.addEventListener('change',e=>{if(e.target.dataset.upload&&e.target.files.length)run(()=>actions[e.target.dataset.upload](e.target))})
function basics(o){
 const material=mi>=0,st=si>=0&&!material
 const list=material?p.stages[si].materials:p.stages
 const i=material?mi:si
 return grid(pair(o)+
 (st?field(o,'level','المستوى *',[['','اختر المستوى'],...levels.map(l=>[l.id,l.ar+' · '+l.en])],4):'')+
 (material?'':num(o,'days','مدة الإنجاز بالأيام التقويمية *',4,36500,1))+
 (i<0?num(o,'pos','ترتيب المسار *',4,1000000,1):field({position:i+1},'position','الترتيب *',list.map((_,n)=>[n+1,n+1]),material?6:4))+
 (material?'':upload(o,'image','صورة اختيارية')+upload(o,'video',st?'فيديو تعريفي اختياري':'الفيديو التعريفي للمسار *')+
 pair(o,'desc',st?'الملخص':'الوصف','rich')))
}
function weightInfo(o){
 const total=sum(o.checks)
 $('weightSum').textContent=total
 $('weightBar').value=total
 $('remainingWeight').textContent=total>100?'تجاوزت الحد بـ '+(total-100):total===100?'اكتمل توزيع الأوزان':'المتبقي '+(100-total)
}
function practical(o){
 const sources=[p,...p.stages].filter(x=>x!==o&&x.checks.length)
 const copy=sources.length?bar('<select class="form-select w-auto" id="copyChecks" aria-label="مصدر بنود الفحص">'+opts([['','اختر مصدر البنود'],...sources.map((x,i)=>[i,x.ar||x.en])],'')+'</select>'+btn('نسخ بنود الفحص',()=>{
  const source=sources[$('copyChecks').value]
  if(!source)throw Error('اختر مصدر البنود أولًا.')
  if(o.checks.length&&!confirm('استبدال البنود الحالية في المسودة؟'))return
  o.checks=structuredClone(source.checks);o.allowedCriticalErrors=source.allowedCriticalErrors;change();render()
 },'btn-label-secondary','copy')):''
 return grid(field(o,'assessor','المسؤول عن الفحص *',[['','اختر نوع المستخدم'],...roles.map(r=>[r.id,r.ar])],4)+
 num(o,'pass','علامة النجاح % *',4,100,1)+num(o,'allowedCriticalErrors','عدد الأخطاء الحرجة المسموح بها *',4,criticalCount(o))+
 '<div id="criticalInfo" role="status" class="col-12 small"></div>'+
 (o.assessor&&!available(o)?'<div class="col-12 text-danger">لا يوجد مسؤول فعّال بهذا الدور للعلامة المحددة.</div>':'')+
 num(o,'practicalTries','محاولات الفحص · 0 بلا حد',4,100)+num(o,'practicalWait','انتظار الإعادة بالدقائق',4,525600)+field(o,'retryFailed','إعادة فحص البنود غير المجتازة فقط','check',4)+field(o,'evidenceRequired','إلزام المقيّم بإرفاق صورة إثبات','check')+field(o,'reasonRequired','إلزام المقيّم بذكر سبب عدم الاجتياز','check')+pair(o,'notes','تعليمات المقيّم','long').replaceAll(' *',''))+
 `<div class="learn-bar mt-4"><h3 class="h6 mb-0 me-auto">بنود الفحص العملي</h3><span class="badge bg-label-primary">المجموع <b id="weightSum">${sum(o.checks)}</b> / 100</span></div>`+
 bar(`<span>${o.checks.length} بنود · ${criticalCount(o)} حرجة</span><progress class="flex-grow-1" aria-label="توزيع الأوزان" max="100" id="weightBar"></progress><strong id="remainingWeight" role="status"></strong>`)+copy+
 o.checks.map((c,i)=>`<div class="learn-row">${bar(`<strong class="me-auto">البند ${i+1}</strong>`+arrange(o.checks,i))}${grid(field(c,'groupName','المجموعة')+field(c,'instruction','تعليمات المقيّم')+pair(c)+num(c,'weight','الوزن من 100 *')+field(c,'critical','بند حرج','check'))}</div>`).join('')+
 btn('إضافة بند',()=>{focusAfter='#learnField'+controls.length;o.checks.push({ar:'',en:'',weight:Math.max(0,100-sum(o.checks)),critical:false});change();render()},'btn-label-primary mt-3','plus')
}
function library(unit){
 const rows=paths.flatMap(x=>x.stages.flatMap(s=>s.materials.map(m=>({x,s,m}))))
 if(!rows.length)return ''
 const add=async()=>{
  const choices=Array.from($('libraryItems').selectedOptions,o=>rows[+o.value])
  if(!choices.length)throw Error('اختر مادة من المكتبة.')
  const docs=new Map([[p.id,p]])
  for(const {x} of choices)if(!docs.has(x.id))docs.set(x.id,upgrade((await api('get',{id:x.id})).body))
  const copies=choices.map(({x,s,m})=>{
   const item=docs.get(x.id).stages.find(v=>v.id===s.id)?.materials.find(v=>v.id===m.id)
   if(!item)throw Error('تغيّر محتوى المكتبة. حدّث الصفحة.')
   const copy=clone(item)
   copy.origin=item.origin||item.id
   return copy
  })
  unit.materials.push(...copies);change();render();msg('أضيفت المواد مع أسئلتها دون إعادة رفع الفيديو.','success')
 }
 return '<div class="learn-row mb-3"><label class="form-label" for="libraryItems">مكتبة المواد التعليمية · اختر مادة أو أكثر لنسخها مع أسئلتها</label><select class="form-select" id="libraryItems" multiple>'+rows.map(({x,s,m},i)=>'<option value="'+i+'">'+esc([x.ar,s.ar,m.ar].join(' / '))+'</option>').join('')+'</select>'+btn('إضافة المحدد',add,'btn-sm btn-label-primary mt-2','copy')+'</div>'
}
function quickSetup(unit){
 if(!unit.materials.length)return ''
 return btn('تطبيق إعدادات الاختبار الأول على بقية المواد',()=>{
  if(!confirm('تطبيق إعدادات الاختبار السريع مع الاحتفاظ بأسئلة كل مادة؟'))return
  for(const m of unit.materials.slice(1))m.post={...structuredClone(unit.materials[0].post),questions:m.post.questions}
  change();render()
 },'btn-sm btn-label-secondary mb-2','copy',unit.materials.length<2)
}
function nodePercent(s,m=-1){
 const errors=problems().filter(e=>e[2]===s&&(m<0||e[3]===m))
 const unit=p.stages[s]
 const total=m<0?stageWeight(unit):lessonWeight(unit.materials[m])
 const missing=new Set(errors.map(e=>e.slice(3).join('/'))).size+(m<0&&!unit.materials.length?lessonWeight(mat(unit))-1:0)
 return Math.floor(100*(total-missing)/total)+'%'
}
async function compareVersion(x,h){
 const prior=await api('release',{id:x.id,rev:h.rev})
 const current=await api('get',{id:x.id})
 const compare=(a,b)=>JSON.stringify(a)===JSON.stringify(b)?'مطابق':'مختلف'
 const groups=doc=>[doc, ...doc.stages,...doc.stages.flatMap(s=>s.materials)]
 const before=groups(prior),after=groups(current.body)
 body.innerHTML=card('مقارنة الإصدار '+h.rev+' بالمسودة',before.map(item=>{
  const other=after.find(o=>o.id===item.id)
  return '<div class="learn-row">'+esc(item.ar)+' · '+(!other?'محذوف من المسودة':compare(item,other)+' · الأسئلة '+compare([item.pre,item.post],[other.pre,other.post]))+'</div>'
 }).join('')+after.filter(v=>!before.some(o=>o.id===v.id)).map(item=>'<div class="learn-row">'+esc(item.ar)+' · جديد</div>').join(''),btn('استعادة كمسودة',async()=>{
  if(!confirm('استبدال المسودة الحالية بهذا الإصدار؟ لن تتغيّر ارتباطات الموظفين.'))return
  await api('save',{id:x.id,rev:current.rev,body:{...prior,pos:current.body.pos},levelRev})
  await load();msg('تمت الاستعادة كمسودة.','success')
 },'btn-label-primary','history')+btn('عودة',render))
}
function materials(x){
 return library(x)+quickSetup(x)+x.materials.map((m,j)=>`<div class="learn-row learn-bar">${arrange(x.materials,j)}
 <strong class="me-auto">${j+1}. ${esc(m.ar||'مادة جديدة')}</strong><small>${nodePercent(si,j)} · ${m.video?'فيديو مرفوع':'الفيديو مطلوب'} · ${m.post.questions.length} سؤال</small>
 ${btn('تحرير المادة',()=>go('edit',si,j),'btn-sm btn-label-primary','edit')+btn('نسخ المادة',()=>{x.materials.splice(j+1,0,clone(m));change();render()},'btn-sm btn-icon btn-label-secondary','copy')}</div>`).join('')+btn('إضافة مادة تعليمية',()=>{x.materials.push(mat());change();go('edit',si,x.materials.length-1)},'btn-primary mt-3','plus')
}
const blankQ=()=>({ar:'',en:'',kind:'single',weight:10,difficulty:'medium',options:[{ar:'',en:'',correct:true},{ar:'',en:'',correct:false}]})
function questionOK(q){
 const n=q.options.filter(o=>o.correct).length
 return validPair(q)&&q.weight!==''&&Number.isInteger(q.weight)&&q.weight>=0&&q.weight<=100&&['easy','medium','hard'].includes(q.difficulty)&&['single','boolean','order','match'].includes(q.kind)&&q.options.length>=2&&q.options.every(o=>validPair(o))&&(['order','match'].includes(q.kind)?q.options.length<=10&&(q.kind!=='match'||q.options.every(o=>validPair(o,'match'))):n===1)&&(q.kind!=='boolean'||q.options.length===2)
}
async function excel(el,b){
 const data=await api('import',{},el.files[0])
 const rows=data.map((r,i)=>{
  const [ar,en,kind,difficulty,weight]=r,q={ar,en,kind,difficulty,weight:+weight,options:[]}
  const keys=r[13].split(/[,،]/).map(Number)
  for(let j=0;j<4;j++)if(r[5+2*j]||r[6+2*j])q.options.push({ar:r[5+2*j],en:r[6+2*j],correct:keys.includes(j+1)})
  if(keys.length!==1||!weight||!questionOK(q)||keys.some(k=>!Number.isInteger(k)||k<1||k>q.options.length)||kind==='boolean'&&q.options.length!==2)throw Error('راجع السؤال والإجابات في الصف '+(i+2))
  return q
 })
 if(confirm('إضافة '+rows.length+' سؤالًا إلى البنك؟')){b.questions.push(...rows);change();render();msg('تم استيراد الأسئلة.','success')}
}
const difficulties=[['easy','سهل'],['medium','متوسط'],['hard','صعب']]
function previewQ(){
 const q=current()[mi<0&&tab===3?'pre':'post'].questions[qi]
 $('sampleQ').innerHTML='<strong>'+esc(q.ar)+'</strong><p dir="ltr">'+esc(q.en)+'</p>'+media(q.image,'image')+q.options.map(a=>'<div class="border rounded p-2 mt-2"><i class="bx bx-radio-circle"></i> '+esc(a.ar)+' · <bdi>'+esc(a.en)+'</bdi>'+media(a.image,'image')+'</div>').join('')
}
root.addEventListener('input',()=>{if($('sampleQ'))previewQ()})
function questions(b,pre){
 const items=b.questions
 const editQ=i=>{qi=i;render();root.scrollIntoView();focusAfter=i<0?'#qFind':'#learnField0'}
 const addQ=()=>{const q=blankQ();if(qi>=0&&items[qi]){q.difficulty=items[qi].difficulty;q.weight=items[qi].weight}items.push(q);change();editQ(items.length-1)}
 if(qi>=0&&items[qi]){
  const q=items[qi]
  const done=async another=>{
   if(!q.inactive&&items.some(o=>o!==q&&!o.inactive&&o.ar.trim()===q.ar.trim()))throw Error('يوجد سؤال مطابق في هذا البنك.')
   if(!questionOK(q))throw Error('استكمل نص السؤال والخيارات باللغتين والوزن وحدّد الإجابات الصحيحة.')
   await save();if(another)addQ();else editQ(-1)
  }
  return bar(`<h3 class="h6 me-auto">السؤال ${qi+1}</h3>`+btn('العودة للبنك',()=>editQ(-1)))+
  grid(pair(q,'','السؤال','long')+field(q,'kind','النوع',[['single','اختيار إجابة واحدة'],['boolean','صح أو خطأ'],['order','ترتيب الخطوات'],['match','المطابقة']],4)+field(q,'difficulty','الصعوبة',difficulties,4)+num(q,'weight','الوزن من 0 إلى 100 *'))+
  grid(field(q,'category','تصنيف السؤال')+field(q,'critical','سؤال حرج','check',3)+field(q,'inactive','غير فعّال','check',3)+pair(q,'explain','شرح الإجابة الصحيحة','long').replaceAll(' *','')+upload(q,'image','إرفاق صورة للسؤال (اختياري)'))+
  answerTable(q)+
  '<details class="learn-row mb-3"><summary>معاينة السؤال كما يظهر للمتدرّب</summary><div id="sampleQ" class="learn-media p-3"></div></details>'+
  bar((q.kind!=='boolean'&&(!['order','match'].includes(q.kind)||q.options.length<10)?btn('إضافة إجابة',()=>{focusAfter='#learnField'+controls.length;q.options.push({ar:'',en:'',correct:false});change();render()}):'')+btn('حفظ السؤال',()=>done(false),'btn-primary')+btn('حفظ وإضافة آخر',()=>done(true)))
 }
 const ix=actions.push(el=>excel(el,b))-1
 const exportBank=btn('تصدير الأسئلة',async()=>{
  await save()
  const search=new URLSearchParams({bank:pid,brand:brand.value,rev,s:si,m:mi,pre:pre?1:0})
  const response=await fetch('Learning.ashx?'+search)
  if(!response.ok||!response.headers.get('content-type')?.includes('spreadsheetml'))throw Error('تعذّر تصدير الأسئلة. حدّث الصفحة وحاول مجددًا.')
  const a=document.createElement('a')
  a.href=URL.createObjectURL(await response.blob());a.download='Questions.xlsx';a.click()
  setTimeout(()=>URL.revokeObjectURL(a.href),30000)
 },'btn-label-secondary','download',!items.length)
 return `<p>${pre?'يُسحب هذا العدد عشوائيًا من المرحلة لتحديد المستوى.':'تُحسب النتيجة من مجموع أوزان الأسئلة المسحوبة عشوائيًا.'}</p>`+
 grid((pre?'':num(b,'criticalLimit','الأخطاء الحرجة المسموحة',4,500))+(pre?'':field(b,'bestScore','اعتماد أعلى علامة بدل آخر محاولة','check',4))+field(b,'noBack','منع العودة للسؤال السابق','check',4)+field(b,'fixedOrder','الحفاظ على ترتيب الأسئلة المسحوبة','check',4)+field(b,'showAfterPass','حصر عرض الإجابات بالناجحين','check',4)+num(b,'count','عدد الأسئلة *',3,500,1)+(pre?'':num(b,'pass','علامة النجاح % *',3,100,1))+num(b,'tries','المحاولات *',3,100,1)+num(b,'minutes','المدة بالدقائق (0 بلا حد)',3,1440)+num(b,'wait','انتظار الإعادة بالدقائق',4,525600)+field(b,'shuffle','خلط ترتيب الإجابات','check',4)+field(b,'show','عرض الإجابات بعد الاختبار','check',4)+field(b,'mix','تحديد عدد الأسئلة حسب الصعوبة','check',12)+(b.mix?difficulties.map(([d,l])=>num(b,d,l,4,500)).join(''):''))+
 `<hr>${bar(`<h3 class="h6 me-auto mb-0">بنك الأسئلة (${items.length})</h3>`+btn('إضافة سؤال',addQ,'btn-primary','plus')+exportBank+'<a class="btn btn-label-secondary" href="Learning.ashx?template=1">قالب Excel</a>')}
 <label class="form-label mt-3" for="learnExcel">استيراد أسئلة من Excel (حتى 500 سؤال)</label><input id="learnExcel" class="form-control" type="file" accept=".xlsx" data-upload="${ix}">
 <input type="search" class="form-control mt-3" id="qFind" aria-label="بحث في البنك" placeholder="ابحث في الأسئلة">`+
 items.map((q,i)=>`<div class="learn-row learn-bar bank-row"><span class="me-auto">${i+1}. ${esc(q.ar||'سؤال غير مكتمل')}</span><small>${q.inactive?'غير فعّال · ':''}${esc(q.category)} · ${esc(q.weight)} نقطة</small>`+
 btn('تعديل السؤال',()=>editQ(i),'btn-sm btn-label-primary','edit')+btn('نسخ السؤال',()=>{items.push(structuredClone(q));change();editQ(items.length-1)},'btn-sm btn-icon btn-label-secondary','copy')+btn('حذف السؤال',()=>{if(confirm('حذف السؤال من المسودة؟')){items.splice(i,1);change();render()}},'btn-sm btn-icon btn-label-danger','trash')+'</div>').join('')
}

function review(pathOnly=false){
 const errors=problems().filter(e=>!pathOnly||e[2]===-1),days=p.stages.reduce((a,x)=>a+Number(x.days),0)
 return `<div class="alert alert-${errors.length?'warning':'success'}">${errors.length?'عدد البنود المتبقية قبل النشر '+errors.length+'. اختر بندًا للانتقال إليه.':'مكتمل مبدئيًا. عند النشر يتحقق الخادم من البيانات والملفات.'}</div>
 ${!pathOnly&&days>p.days?`<div class="alert alert-warning">مجموع مدد المراحل ${days} يومًا ويتجاوز مدة المسار ${esc(p.days)} يومًا.</div>`:''}`+
 errors.map(([t,fn])=>`<div>${btn(t,fn,'btn-link text-start','edit')}</div>`).join('')
}
// A single editing session uses the existing draft and publication checks.
let meterTimer
const lessonWeight=m=>3-disabledSteps(m).length
const stageWeight=s=>6-disabledSteps(s).length+(s.materials.length?s.materials.reduce((a,m)=>a+lessonWeight(m),0):lessonWeight(mat(s)))
function progress(errors=problems()){
 const missing=new Set(errors.filter(e=>e.length>=5).map(e=>e.slice(2).join('/')))
 const absent=Math.max(0,Math.max(1,levels.length)-p.stages.length)
 const pending=absent*stageWeight(stage())
 const total=4-disabledSteps(p).length+pending+p.stages.reduce((n,s)=>n+stageWeight(s),0)
 let left=missing.size+pending+p.stages.filter(s=>!s.materials.length).reduce((n,s)=>n+lessonWeight(mat(s))-1,0)
 if(errors.length&&!left)left=1
 const done=total-left
 return [Math.floor(100*done/total),done,total]
}
function refreshMeter(){
 if(!p||!$('pathMeter'))return
 const [percent,done,total]=progress()
 $('pathMeter').value=percent
 $('pathPercent').textContent=percent+'% · '+done+' من '+total+' خطوة'
}
function bookmark(){
 return 'academy-position:'+brand.value+':'+pid
}
function resumePoint(){
 try{
  const [stageId,lessonId,t]=JSON.parse(localStorage.getItem(bookmark()))
  const i=p.stages.findIndex(s=>s.id===stageId)
  const j=i<0?-1:p.stages[i].materials.findIndex(m=>m.id===lessonId)
  if(stageId&&i<0||lessonId&&j<0||!Number.isInteger(t)||t<0||t>(j>=0?2:i>=0?6:3))return
  return [i,j,t]
 }catch{}
}
function guide(){
 const overview=view==='tree'
 const activeUnit=p.stages[si],lesson=activeUnit?.materials[mi]
 const here=overview?'مراجعة المسار والنشر':activeUnit?'المرحلة '+(si+1)+' من '+p.stages.length+(lesson?' · المادة '+(mi+1)+' من '+activeUnit.materials.length:''):'إعداد المسار'
 const [percent,done,total]=progress()
 const last=resumePoint()
 const absent=Math.max(0,Math.max(1,levels.length)-p.stages.length)
 const hint=absent?'يشمل الحساب '+(absent*stageWeight(stage()))+' خطوات لمراحل لم تُضف بعد، بافتراض مادة واحدة لكل مرحلة مطلوبة.':'تتحدّث النسبة عند إضافة مراحل أو مواد.'
 const resume=overview&&last?btn('العودة لآخر خطوة',()=>go('edit',...last),'btn-sm btn-label-primary','history'):''
 if(!overview)try{localStorage.setItem(bookmark(),JSON.stringify([activeUnit?.id,lesson?.id,tab]))}catch{}
 return `<section class="card mb-3 p-3" aria-label="تقدّم إعداد المسار">
 <div class="learn-bar"><strong class="me-auto text-primary">${esc(p.ar||'مسار جديد')} · ${here}</strong>
 <span>اكتمال البيانات <b id="pathPercent">${percent}% · ${done} من ${total} خطوة</b></span>
 ${resume}${overview?'':btn('المراحل والمراجعة',async()=>{await save();go('tree')},'btn-sm btn-label-secondary','list-ul')}</div>
 <progress id="pathMeter" aria-label="اكتمال بيانات المسار" style="width:100%;height:12px;accent-color:var(--bs-primary)" max="100" value="${percent}"></progress>
 <small class="text-muted">بيانات المسار ← المراحل وموادها واختباراتها ← المراجعة والنشر. ${hint}</small></section>`
}
function guidedFooter(saveItem,after,before,tabs){
 const unit=p.stages[si],material=mi>=0
 const previous=()=>{
  if(unit&&!material&&tab===5&&unit.materials.length)return go('edit',si,unit.materials.length-1,lastTab(unit.materials.at(-1)))
  if(tab)return go('edit',si,mi,before)
  if(material)return mi?go('edit',si,mi-1,lastTab(unit.materials[mi-1])):go('edit',si,-1,4)
  if(unit)return si?go('edit',si-1,-1,lastTab(p.stages[si-1])):go('edit',-1,-1,lastTab(p))
 }
 const addStage=()=>{p.stages.push(stage());change();go('edit',p.stages.length-1)}
 const addMaterial=()=>{unit.materials.push(mat());change();go('edit',si,unit.materials.length-1)}
 const button=(label,fn,style='btn-primary')=>btn(label,async()=>{await saveItem();fn()},style)
 let forward=''
 if(material&&after==null){
  forward=mi+1<unit.materials.length?button('التالي · المادة التالية',()=>go('edit',si,mi+1)):button(visible(unit,5)?'التالي · الاختبار البعدي للمرحلة':visible(unit,6)?'التالي · الفحص العملي':'العودة إلى مواد المرحلة',()=>go('edit',si,-1,visible(unit,5)?5:visible(unit,6)?6:4))
  forward+=button('حفظ وإضافة مادة أخرى',addMaterial,'btn-label-primary')
 }else if(!unit&&after==null){
  forward=p.stages.length?button('التالي · المرحلة الأولى',()=>go('edit',0)):button('التالي · إنشاء المرحلة الأولى',addStage)
 }else if(unit&&!material&&tab===4&&after!=null){
  forward=unit.materials.length?button('التالي · إعداد المواد',()=>go('edit',si,0)):''
  if(unit.materials.length)forward+=button('الانتقال إلى '+tabs[after],()=>go('edit',si,-1,after),'btn-label-primary')
 }else if(unit&&!material&&after==null){
  forward=si+1<p.stages.length?button('التالي · المرحلة التالية',()=>go('edit',si+1)):button('حفظ وإضافة مرحلة أخرى',addStage)
  forward+=button('مراجعة المسار والنشر',()=>go('tree'),'btn-label-primary')
 }else{
  forward=btn('التالي · '+tabs[after],async()=>{await save();go('edit',si,mi,after)},'btn-primary')
 }
 return bar((unit||tab?btn('السابق',previous,'btn-label-secondary'):'')+forward)
}
function edit(){
 const x=current(),material=mi>=0,st=si>=0&&!material
 const tabs=material?['بيانات المادة','الفيديو والمرفقات','الاختبار السريع']:st?['بيانات المرحلة','الأهداف','النتائج المتوقعة','الاختبار القبلي','المواد التعليمية','الاختبار البعدي','الفحص العملي']:['بيانات المسار','الأهداف','النتائج المتوقعة','الفحص العملي']
 if(!tabs[tab]||!visible(x,tab)){tab=0;qi=-1;msg('هذه الخطوة معطّلة. يمكنك تفعيلها من الإعدادات.','warning')}
 const enabled=tabs.map((_,i)=>i).filter(i=>visible(x,i))
 const before=enabled[enabled.indexOf(tab)-1],after=enabled[enabled.indexOf(tab)+1]
 const step=i=>go('edit',si,mi,i)
 const runBack=async()=>{await save();await load()}
 const home=()=>bankMode?runBack():fromTree?(material&&enteredFromStage?go('edit',si,-1,4):go('tree')):!nested||nested&&(isLesson?material:st)?runBack():material?go('edit',si,-1,4):go('tree')
 const context=material?[p.ar,p.stages[si].ar]:st?[p.ar]:[]
 const nav=!nested?(material?esc(p.stages[si].ar):''):bar(bankMode?esc(context.join(' / ')):fromTree?btn('العودة للمحتوى',async()=>{await save();go('tree')},'btn-label-secondary','arrow-back')+esc(context.join(' / ')):(!nested||nested&&(isLesson?material:st)?'':btn(material?'مواد المرحلة':'إدارة المسار',home,'btn-label-secondary','arrow-back'))+`<span class="text-muted">${esc(context.filter(Boolean).join(' / '))}</span>`)
 const group=material?'post':tab===3?'pre':'post'
 const pane=tab===0?basics(x)+nodeOptions(x):material?(tab===1?grid(upload(x,'video','فيديو المادة *')+upload(x,'files','مرفقات اختيارية · يمكنك تحديد عدة ملفات')):questions(x.post,false)):tab===1?entries(x,'goals'):tab===2?entries(x,'outcomes'):st&&[3,5].includes(tab)?questions(x[group],group==='pre'):st&&tab===4?materials(x):!st&&tab===4?summary(p)+review(!nested):practical(x)
 const saveItem=async()=>{
  if(material&&(!validPair(x)||!x.video)){
   step(validPair(x)?1:0)
   throw Error('أدخل اسم المادة بالعربية والإنجليزية وارفع فيديو المادة. يمكنك حفظ مسودة غير مكتملة.')
  }
  await save()
 }
 const finish=async()=>{await saveItem();await home()}
 const footer=qi>=0?'':!nested?guidedFooter(saveItem,after,before,tabs):bar(''+(tab?btn('السابق',()=>step(before),'btn-label-secondary'):'')+(after!=null?btn('التالي · '+tabs[after],async()=>{await save();step(after)},'btn-primary'):btn(st?'حفظ المرحلة':material?'حفظ المادة':'حفظ المسار',finish,'btn-primary','save'))+(material||st?btn('حفظ وإضافة '+(material?'مادة أخرى':'مرحلة أخرى'),async()=>{await saveItem();const a=material?p.stages[si].materials:p.stages;a.push(material?mat():stage());if(isLesson&&material)newEntry=true;else change();go('edit',material?si:a.length-1,material?a.length-1:-1)}):''))
 const captions=material?['الاسم والترتيب','الفيديو والملفات','الأسئلة والإعدادات']:st?['التعريف والمستوى','ما سيتعلمه','ما سيحققه','تحديد المستوى','الدروس والملفات','قياس التحصيل','تقييم الأداء']:['التعريف والمدة','ما سيتعلمه','ما سيحققه','تقييم الأداء','بيانات المسار']
 const missing=problems()
 const steps=enabled.map((i,ordinal)=>{
  const t=tabs[i]
  const action=actions.push(()=>step(i))-1
  const pendingStep=missing.some(err=>err[2]===si&&(err[3]===mi&&err[4]===i||st&&i===4&&err[3]>=0))
  const badge=i===tab?'':pendingStep?'text-warning bx bx-error-circle':'text-success bx bx-check-circle'
  return `<div class="step ${i===tab?'active':''}"><button type="button" class="step-trigger" data-action="${action}" ${i===tab?'aria-current="step"':''}>
   <span class="bs-stepper-circle">${ordinal+1}</span><span class="bs-stepper-label"><span class="bs-stepper-title">${t} <i class="${badge}" aria-label="${i===tab?'الحالية':pendingStep?'تحتاج استكمال':'مكتملة'}"></i></span><span class="bs-stepper-subtitle">${captions[i]}</span></span>
  </button></div>`
 }).join('<div class="line" aria-hidden="true"><i class="bx bx-chevron-right"></i></div>')
 body.innerHTML=`<section class="card mb-3"><div class="card-header learn-bar"><h2 class="h5 me-auto mb-0">${esc(x.ar||(material?'مادة جديدة':st?'مرحلة جديدة':'مسار جديد'))}</h2>${nav}</div>
 <div class="bs-stepper wizard-numbered learn-wizard ${st?'learn-seven':''}"><nav class="bs-stepper-header" aria-label="خطوات الإدخال">${steps}</nav>
 <div class="bs-stepper-content"><h3 class="h5 mb-3">${tabs[tab]}</h3>${pane}<div class="mt-4 learn-footer">${footer}</div></div></div></section>`
 const active=body.querySelector('[aria-current="step"]')
 const rail=active.closest('nav')
 rail.scrollLeft+=(active.getBoundingClientRect().left-rail.getBoundingClientRect().left)-(rail.clientWidth-active.offsetWidth)/2
 if($('qFind'))$('qFind').oninput=e=>{body.querySelectorAll('.bank-row').forEach((r,i)=>{const q=x[group].questions[i];r.hidden=!`${q.ar} ${q.en} ${q.category||''}`.toLowerCase().includes(e.target.value.toLowerCase())})}
}
function summary(x){
 return `<div class="learn-preview">${media(x.image,'image')}${media(x.video,'video')}<h3>${esc(x.ar)} <small dir="ltr">${esc(x.en)}</small></h3><p>${esc(x.days)} يومًا تقويميًا</p>`+['desc'].map((k,i)=>`<h4 class="h6">${['نبذة','الأهداف','النتائج المتوقعة'][i]}</h4>`+
 ['ar','en'].map(l=>`<div dir="${l==='ar'?'rtl':'ltr'}" class="guide-rich-content">${DOMPurify.sanitize(x[k+l],{USE_PROFILES:{html:true},FORBID_TAGS:['style','form','input','button','textarea','select'],FORBID_ATTR:['id','name']})}</div>`).join('')).join('')+
 ['goals','outcomes'].map((key,i)=>`<h4 class="h6">${i?'النتائج المتوقعة':'الأهداف'}</h4><ol>${x[key].map(v=>`<li>${esc(v.ar)}<div dir="ltr">${esc(v.en)}</div></li>`).join('')}</ol>`).join('')+'</div>'
}
const expanded=new Set()
body.addEventListener('toggle',ev=>{
 const id=ev.target.dataset.stage
 if(id&&ev.target.isConnected){if(ev.target.open)expanded.add(id);else expanded.delete(id)}
},true)
function tree(){
 if(!nested)fromTree=false
 const errors=problems()
 const lessons=p.stages.flatMap(s=>s.materials)
 const count=p.stages.reduce((n,s)=>n+s.pre.questions.length+s.post.questions.length,0)+lessons.reduce((n,m)=>n+m.post.questions.length,0)
 const ready=p.stages.filter((_,i)=>!errors.some(e=>e[2]===i)).length
 const missingLevels=p.stages.filter(s=>!levels.some(l=>l.id===s.level)).length
 const add=()=>{p.stages.push(stage());newEntry=true;go('edit',p.stages.length-1)}
 const publish=async()=>{if(confirm('نشر النسخة الحالية من المسار؟')){await save(true);render();msg('تم نشر نسخة مستقلة من المسار.','success')}}
 body.innerHTML=card(p.ar||'مسار جديد',bar(`<span class="badge bg-label-primary">${ready} من ${p.stages.length} مراحل مكتملة</span><span>${lessons.length} مواد</span><span>${count} سؤالًا</span><span>${esc(p.days)} يومًا تقويميًا</span><span>${paused?'موقوف':pub?(pub===rev&&!dirty?'منشور':'نسخة منشورة ومسودة'):'مسودة'}</span>`),btn('تعديل المسار',()=>go('edit'),'btn-label-primary','edit')+btn('معاينة',()=>{preview=true;render()},'btn-label-secondary','show'))+
 card('المراحل والمواد التعليمية',(missingLevels&&levels.length?'<div class="alert alert-warning">عدد المراحل التي تحتاج تحديد المستوى في المسودة · '+missingLevels+'. افتح «تعديل المرحلة» واختر المستوى من بيانات المرحلة قبل النشر. يبقى الإصدار المنشور كما هو.</div>':'')+(!levels.length?'<a href="Learning.aspx?view=levels">عرّف مستويات العلامة أولًا</a>':'')+p.stages.map((s,i)=>{
 const l=levels.find(l=>l.id===s.level)
 const levelHead=(!i||s.level!==p.stages[i-1].level)?'<h3 class="h6 bg-label-primary rounded p-3 mt-3">'+esc(l?.ar||'بحاجة لتحديد المستوى')+'</h3>':''
 return levelHead+`<div class="learn-row"><div class="learn-bar">${arrange(p.stages,i)}<strong class="me-auto">${i+1}. ${esc(s.ar||'مرحلة جديدة')}</strong>
 <span class="badge bg-label-secondary">${esc(l?.ar||'بحاجة لتحديد المستوى')}</span><small>${nodePercent(i)} · ${s.materials.length} مواد · ${esc(s.days)} أيام</small>
 ${errors.some(e=>e[2]===i)?'<span class="badge bg-label-warning">غير مكتملة</span>':'<span class="badge bg-label-success">مكتملة</span>'}`+
 btn('تعديل المرحلة',()=>go('edit',i),'btn-sm btn-label-primary','edit')+btn('نسخ المرحلة',()=>{p.stages.splice(i+1,0,clone(s));change();render()},'btn-icon btn-sm btn-label-secondary','copy')+
 `</div><details ${expanded.has(s.id)?'open':''} data-stage="${esc(s.id)}"><summary class="my-2">المحتوى · ${s.pre.questions.length} قبلي · ${s.post.questions.length} بعدي · ${s.checks.length} بنود فحص</summary>`+
 bar(['البيانات','الأهداف','النتائج','الاختبار القبلي','المواد','الاختبار البعدي','الفحص العملي'].map((label,t)=>{
 if(!visible(s,t))return ''
 const needs=errors.some(e=>e[2]===i&&(e[3]===-1?e[4]===t:t===4))
 return btn(label,()=>go('edit',i,-1,t),'btn-sm btn-label-'+(needs?'warning':'success'),needs?'error-circle':'check-circle')
 }).join(''))+
 s.materials.map((m,j)=>bar(arrange(s.materials,j,false)+btn(`${j+1}. ${m.ar||'مادة جديدة'}`,()=>go('edit',i,j),'btn-link')+
 '<small class="me-auto">'+(m.video?'فيديو مرفوع':'الفيديو مطلوب')+' · '+m.files.length+' مرفقات · '+m.post.questions.length+' أسئلة</small>'+
 (visible(m,2)?btn('الاختبار السريع',()=>go('edit',i,j,2),'btn-sm btn-label-secondary'):''))).join('')+
 btn('إضافة مادة تعليمية',()=>{s.materials.push(mat(s));newEntry=true;go('edit',i,s.materials.length-1)},'btn-sm btn-primary mt-2','plus')+
 '</details></div>'
 }).join(''),btn('إضافة مرحلة',add,'btn-primary','plus'))+card('جاهزية النشر',review(),btn('نشر المسار',publish,'btn-success','check',!!errors.length))
}
function showPreview(){
 body.innerHTML=card('معاينة محتوى الموظف',summary(p)+p.stages.map((s,i)=>`<details class="learn-row"><summary>${esc(i+1+'. '+s.ar)}</summary>${summary(s)}${s.materials.map((m,j)=>`<details><summary>${esc(j+1+'. '+m.ar)} · ${esc(m.en)}</summary><div class="learn-media">${media(m.video,'video')}${m.files.map(f=>media(f,'files')).join(' ')}</div></details>`).join('')}</details>`).join(''),btn('إنهاء المعاينة',()=>{preview=false;render()}))
}
function render(){
 clearTable()
 document.querySelectorAll('#learnFilters .learn-extra').forEach(el=>{jQuery(el.querySelector('select')).select2('destroy');el.remove()})
 $('learnFilters').firstElementChild.className='col-md-5'
 tools.className='col-md-7 d-flex flex-wrap gap-2 justify-content-md-end align-items-center'
 
 for(const [el] of rich)guideEditor.release?.(el)
 rich=[];actions=[];controls=[];orders=[]
 tools.innerHTML='';body.innerHTML=''
 brand.disabled=!!p
 jQuery(brand).trigger('change.select2')
 if(!brand.value){body.innerHTML=card('اختر العلامة التجارية','اختر علامة لعرض بياناتها.');return}
 if(settingsMode)settingsPage()
 else if(levelMode)levelPage()
 else if(!p&&bankMode)questionDirectory()
 else if(!p)listing()
 else{
  tools.innerHTML=`<small role="status" id="learnStatus">${dirty?'تعديلات غير محفوظة':newEntry?'لم يُحفظ بعد':rev?'محفوظ':''}</small>`+
  btn('حفظ المسودة',async()=>{if(newEntry&&!dirty)throw Error('أدخل البيانات قبل حفظ المسودة.');await save();msg('التغييرات محفوظة.','success')},'btn-primary','save')+
  btn(title,async()=>{if(dirty||rev)await save();await load()},'btn-label-secondary','list-ul')

  if(preview)showPreview()
  else if(view==='tree')tree()
  else edit()
  if(!nested&&!preview)body.insertAdjacentHTML('afterbegin',guide())
 }
 bind()
 if($('criticalInfo'))criticalInfo(current())
 if($('libraryItems'))window.erpSearchSelect($('libraryItems'))
 if($('copyChecks'))window.erpSearchSelect($('copyChecks'))
 if($('weightBar'))weightInfo(current())
 if($('sampleQ'))previewQ()
 body.querySelectorAll('.learn-media video').forEach(video=>{
  const show=()=>{
   if(!Number.isFinite(video.duration)||video.parentElement.querySelector('.learn-time'))return
   const time=document.createElement('small')
   time.className='learn-time d-block text-muted'
   time.textContent='مدة الفيديو · '+Math.floor(video.duration/60)+':'+String(Math.floor(video.duration%60)).padStart(2,'0')
   video.after(time)
  }
  if(video.readyState)show();else video.addEventListener('loadedmetadata',show,{once:true})
 })
}
let previous=''
jQuery(brand).on('change.learn',()=>{
 if(dirty&&!confirm('الانتقال دون حفظ التغييرات؟')){brand.value=previous;jQuery(brand).trigger('change.select2');return}
 previous=brand.value;statusGroup='all';qFilters={};qPage=0;pathFilter=stageFilter='';clearTable();tableState=null
 sessionStorage.setItem('learn-brand',previous)
 run(load)
})
run(async()=>{
 brands=await api('brands')
 brand.innerHTML=opts([['','اختر العلامة التجارية'],...brands.map(b=>[b.id,b.ar+' · '+b.en])],sessionStorage.getItem('learn-brand')||'')
 window.erpSearchSelect(brand)
 previous=brand.value
 await load()
 const linked=paths.find(x=>x.id===pathFilter)
 if(linked&&catalog==='stages')await openPath(linked)
})
})
