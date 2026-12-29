(()=>{
'use strict'
const $=id=>document.getElementById(id),root=$('splashCms'),work=$('spWork')
const en=(new URLSearchParams(location.search).get('lang')||document.documentElement.lang).startsWith('en')
root.dir=en?'ltr':'rtl'
root.lang=en?'en':'ar'
const t=(ar,english)=>en?english:ar
const h=v=>String(v??'').replace(/[&<>"']/g,k=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[k]))
const title=t('الشاشات الترحيبية','Splash screens'),cancel=t('إلغاء','Cancel'),del=t('حذف','Delete'),save=t('حفظ','Save')
$('spArea').textContent=t('إدارة النظام','System management')
$('spTrail').textContent=title
const statuses={active:t('فعّالة','Active'),scheduled:t('مجدولة','Scheduled'),expired:t('منتهية','Expired'),off:t('موقوفة','Disabled')}
const frequencies={login:t('عند كل تسجيل دخول','Every login'),daily:t('مرة يوميًا','Once daily'),once:t('مرة طوال فترة النشر','Once per publication')}
const placements={prelogin:t('قبل تسجيل الدخول','Before sign-in'),postlogin:t('بعد تسجيل الدخول','After sign-in')}
const placement=freq=>freq==='prelogin'?'prelogin':'postlogin'
const colors={active:'success',scheduled:'info',expired:'secondary',off:'warning'}
const label=x=>en?x.en||x.ar:x.ar
const btn=(action,text,icon,cls='primary',mini=false)=>'<button type="button" data-sp="'+action+'" class="btn '+(mini?'btn-icon btn-sm ':'')+'btn-'+cls+'" title="'+text+'" aria-label="'+text+'"><i aria-hidden="true" class="bx bx-'+icon+(mini?'':' me-1')+'"></i>'+(mini?'':text)+'</button>'
const opt=(id,name)=>'<option value="'+h(id)+'">'+h(name)+'</option>'
const opts=xs=>xs.map(x=>opt(x.id,label(x))).join('')
const pairs=d=>Object.entries(d).map(([k,v])=>opt(k,v)).join('')
const field=(id,text,body,n=6)=>'<div class="col-md-'+n+'"><label class="form-label" for="'+id+'">'+text+'</label>'+body+'</div>'
const input=(id,type,value='',rest='')=>'<input class="form-control" type="'+type+'" id="'+id+'" value="'+h(value)+'" '+rest+'>'
const select=(id,body,multi=false)=>'<select class="form-select" id="'+id+'" '+(multi?'multiple':'')+'>'+body+'</select>'
const initSelect=(id,val)=>jQuery($(id)).val(val).select2({width:'100%',minimumResultsForSearch:0,placeholder:$(id).multiple?t('اختر من القائمة','Select'):undefined,dir:root.dir,closeOnSelect:!$(id).multiple})
const audience=[{id:'employee',ar:'موظف',en:'Employee'},{id:'customer',ar:'عميل',en:'Customer'}]
const image=x=>'Splash.ashx?op=image&id='+x.id+'&rev='+x.rev
const msg=(m='',kind='danger')=>{const box=$('spMessage');box.hidden=!m;box.textContent=m;box.className='alert alert-'+kind;if(m)box.focus()}
let db,edit=null,upload='',pending=false,filters={text:'',brand:'',status:'',page:0}
const errors={400:t('راجع الحقول المطلوبة والفترة والرابط.','Check the required fields, dates and URL.'),403:t('انتهت الجلسة أو لا تملك الصلاحية.','Session expired or access denied.'),409:t('تغيّرت البيانات. حدّث القائمة قبل المتابعة.','Data changed. Refresh the list.'),415:t('اختر صورة JPEG أو PNG حتى 4 ميغابايت و16 ميغابكسل.','Choose JPEG or PNG up to 4 MB and 16 megapixels.'),422:t('فترة النشر تتداخل مع شاشة مفعّلة. عدّل الفترة أو أوقف الشاشة الأخرى أولًا.','Another screen overlaps these dates. Change the dates or disable it first.')}
async function api(op,x={},form=new FormData()){
 form.set('id',x.id||0);form.set('rev',x.rev||0)
 const r=await fetch('Splash.ashx?op='+op,{method:'POST',headers:{'X-Splash':root.dataset.token},body:form})
 if(!r.ok||!r.headers.get('content-type')?.includes('application/json'))throw Error(errors[r.status]||t('تعذّر تنفيذ الطلب. حدّث الصفحة.','Request failed. Refresh the page.'))
 return (await r.json()).result
}
const previews=new Map()
function thumbnail(x){
 const url=image(x)+'&thumb=1'
 return previews.get(url)||url
}
async function hydrate(){
 await Promise.all(Array.from(work.querySelectorAll('[data-thumb]'),async img=>{
  const key=img.dataset.thumb
  if(previews.has(key)){img.src=previews.get(key);return}
  try{
   const response=await fetch(key)
   if(!response.ok)return
   const blob=await response.blob()
   if(!img.isConnected)return
   if(!previews.has(key))previews.set(key,URL.createObjectURL(blob))
   img.src=previews.get(key)
   if(previews.size>20){const first=previews.keys().next().value;URL.revokeObjectURL(previews.get(first));previews.delete(first)}
  }catch{/* Optional preview. The form remains usable. */}
 }))
}
async function load(){
 db=await api('list')
 refresh(db.items)
}
function refresh(items,notice){
 db.items=items
 for(const x of db.items){
  const roles=JSON.parse(x.roles)
  x.roles=roles.some(r=>typeof r==='number')?(roles.some(r=>r!==1&&r!==7)?['employee']:[]):roles
  x.brands=JSON.parse(x.brands)
 }
 for(const [key,url] of previews){
  if(!items.some(x=>image(x)+'&thumb=1'===key)){
   URL.revokeObjectURL(url);previews.delete(key)
  }
 }
 list()
 if(notice)msg(notice,'success')
}
function release(){if(upload)URL.revokeObjectURL(upload);upload='';jQuery(work).find('.select2-hidden-accessible').select2('destroy')}
function list(){
 release();edit=null;msg()
 $('spTitle').textContent=title
 const all=opt('',t('الكل','All'))
 work.innerHTML='<section class="card mb-4"><div class="card-body row g-3 align-items-end">'+
 field('spQ',t('اسم الشاشة','Screen name'),input('spQ','search',filters.text),4)+
 field('spBrand',t('العلامة التجارية','Brand'),select('spBrand',all+opts(db.brands)),3)+
 field('spStatus',t('الحالة','Status'),select('spStatus',all+pairs(statuses)),2)+
 '<div class="col-md-3 d-flex gap-2 justify-content-end">'+btn('reset',t('مسح الفلاتر','Reset filters'),'reset','label-secondary',true)+btn('new',t('إضافة شاشة ترحيبية','Add splash screen'),'plus')+'</div></div></section>'+
 '<section class="card"><div class="table-responsive"><table class="table table-hover align-middle"><thead><tr>'+[t('الشاشة','Screen'),t('العلامات والجمهور','Brands and audience'),t('فترة النشر · عمّان','Schedule · Amman'),t('مكان الظهور','Display location'),t('الحالة','Status'),t('الإجراءات','Actions')].map(v=>'<th>'+v+'</th>').join('')+'</tr></thead><tbody id="spRows"></tbody></table></div><div class="card-footer d-flex align-items-center justify-content-between flex-wrap gap-2"><span id="spCount" role="status"></span><div id="spPages" class="d-flex gap-2"></div></div></section>'
 const filter=()=>{filters={text:$('spQ').value,brand:$('spBrand').value,status:$('spStatus').value,page:0};rows()}
 $('spQ').oninput=filter
 for(const k of ['brand','status'])initSelect(k==='brand'?'spBrand':'spStatus',filters[k]).on('change',filter)
 rows()
}
function rows(){
 const {brand,status,text}=filters
 const results=db.items.filter(x=>(!brand||x.frequency==='prelogin'||x.brands.includes(+brand))&&(!status||x.status===status)&&(x.ar+' '+x.en).toLowerCase().includes(text.trim().toLowerCase()))
 filters.page=Math.min(filters.page,Math.max(0,Math.ceil(results.length/10)-1))
 const i=filters.page*10
 const names=(all,ids)=>h(ids.map(id=>{const a=all.find(x=>x.id===id);return a?label(a):'#'+id}).join(t('، ',', ')))
 $('spRows').innerHTML=results.slice(i,i+10).map(x=>{
 const act=(k,text,icon,color='primary')=>btn(k+':'+x.id,text,icon,'label-'+color,true)
 return '<tr><td class="sp-info"><div class="d-flex align-items-center gap-2"><img class="sp-thumb" alt="" data-thumb="'+image(x)+'&thumb=1"><div><strong dir="auto">'+h(label(x))+'</strong><small dir="auto">'+h(en?x.ar:x.en)+'</small></div></div></td>'+
 '<td data-label="'+t('الجمهور','Audience')+'" class="sp-info">'+(x.frequency==='prelogin'?t('جميع الزوّار','All visitors')+'<small>'+t('مرة لكل جلسة متصفّح','Once per browser session')+'</small>':names(db.brands,x.brands)+'<small>'+(names(audience,x.roles)||t('حدّد الجمهور','Select audience'))+'</small>')+'</td><td data-label="'+t('فترة النشر · عمّان','Schedule · Amman')+'">'+(x.starts?'<bdi dir="ltr">'+x.starts.replace('T',' ')+'</bdi><br><bdi dir="ltr">'+x.ends.replace('T',' ')+'</bdi>':t('دائمة','Always'))+'</td><td data-label="'+t('مكان الظهور','Display location')+'">'+placements[placement(x.frequency)]+(x.frequency==='prelogin'?'':'<small class="d-block">'+frequencies[x.frequency]+'</small>')+'</td>'+
 '<td><span class="badge bg-label-'+colors[x.status]+'">'+statuses[x.status]+'</span></td><td><div class="sp-actions">'+act('preview',t('معاينة','Preview'),'show','info')+act('edit',t('تعديل','Edit'),'edit-alt')+act('toggle',x.enabled?t('إيقاف','Disable'):t('تفعيل','Enable'),x.enabled?'pause':'play',x.enabled?'warning':'success')+act('delete',del,'trash','danger')+'</div></td></tr>'
 }).join('')||'<tr><td colspan="6" class="text-center py-5">'+t('لا توجد شاشات مطابقة.','No matching screens.')+'</td></tr>'
 hydrate()
 $('spCount').textContent=t('عدد الشاشات ','Screens ')+results.length
 $('spPages').innerHTML=(i?btn('prev',t('السابق','Previous'),'chevron-'+(en?'left':'right'),'label-primary'):'')+(i+10<results.length?btn('next',t('التالي','Next'),'chevron-'+(en?'right':'left'),'label-primary'):'')
}
function editor(x){
 release();msg();edit=x
 $('spTitle').textContent=x.id?t('تعديل الشاشة الترحيبية','Edit splash screen'):t('إضافة شاشة ترحيبية','Add splash screen')
 const check=(id,caption,value)=>'<div class="form-check form-switch"><input type="checkbox" role="switch" id="'+id+'" class="form-check-input" '+(value?'checked':'')+'><label for="'+id+'" class="form-check-label">'+caption+'</label></div>'
 const card=(name,body)=>'<section class="card mb-4"><h2 class="h5 card-header">'+name+'</h2><div class="card-body"><div class="row g-3">'+body+'</div></div></section>'
 work.innerHTML='<div class="row"><div class="col-lg-8">'+card(t('بيانات الشاشة','Screen details'),
 field('spAr',t('الاسم بالعربية *','Arabic name *'),input('spAr','text',x.ar,'required maxlength="150" dir="rtl"'))+
 field('spEn',t('الاسم بالإنجليزية *','English name *'),input('spEn','text',x.en,'required maxlength="150" dir="ltr"'))+
 field('spLink',t('الرابط (اختياري) · يفتح في تبويب جديد','Optional link · opens in a new tab'),input('spLink','url',x.link||'','placeholder="https://" maxlength="1500" dir="ltr"'),12))+
 card(t('الجمهور والنشر','Audience and publishing'),
 field('spPlacement',t('مكان الظهور *','Display location *'),select('spPlacement',pairs(placements)))+
 field('spFrequency',t('عدد مرات العرض','Display frequency'),select('spFrequency',pairs(frequencies)))+
 '<div class="col-12" id="spPublic" hidden><div class="alert alert-info mb-0">'+t('تظهر لجميع الزوّار قبل تسجيل الدخول فقط، مرة واحدة في كل جلسة متصفّح.','All visitors see this before signing in only, once per browser session.')+'</div></div>'+
 field('spBrands',t('العلامات التجارية *','Brands *'),select('spBrands',opts(db.brands),true))+
 '<fieldset id="spRoles" class="col-md-6"><legend class="form-label">'+t('الفئة المستهدفة *','Audience *')+'</legend><div class="d-flex flex-wrap gap-2">'+
 audience.map(v=>'<label class="sp-choice"><input class="form-check-input m-0" type="checkbox" value="'+v.id+'" '+(x.roles.includes(v.id)?'checked':'')+'>'+label(v)+'</label>').join('')+
 '</div><small>'+t('يمكن اختيار الفئتين معًا.','You can select both.')+'</small></fieldset>'+
 '<div class="col-md-6 align-self-end">'+check('spPeriod',t('النشر خلال فترة محددة','Publish on a schedule'),x.starts)+'</div>'+
 '<div id="spDates" class="col-12"><div class="row g-3">'+field('spStart',t('البداية · توقيت عمّان','Start · Amman time'),input('spStart','datetime-local',x.starts||''))+
 field('spEnd',t('النهاية · توقيت عمّان','End · Amman time'),input('spEnd','datetime-local',x.ends||''))+'</div></div>'+
 '<div class="col-12">'+check('spEnabled',t('تفعيل النشر','Enable publication'),x.enabled)+'<small>'+t('يمكن نشر شاشة واحدة فقط في أي وقت، حتى لو اختلف الجمهور.','Only one screen can run at a time, across all audiences.')+'</small></div>')+
 '</div><div class="col-lg-4">'+card(t('الصورة والمعاينة','Image and preview'),
 '<div class="col-12"><img id="spArt" class="sp-image" alt="" '+(x.id?'src="'+thumbnail(x)+'"':'hidden')+'></div>'+
 field('spPhoto',t('صورة واحدة للغتين *','One image for both languages *'),input('spPhoto','file','','accept="image/jpeg,image/png"')+'<small>'+t('يُفضّل 1200 × 900 بكسل. حتى 4 ميغابايت.','Recommended 1200 × 900 px. Up to 4 MB.')+' JPEG / PNG</small>',12)+
 '<div class="col-12 d-flex gap-2 flex-wrap">'+btn('preview',t('كمبيوتر','Desktop'),'desktop','label-primary')+btn('phone',t('هاتف','Phone'),'mobile-alt','label-primary')+'</div><small>'+t('تختفي بعد 5 ثوانٍ، ويمكن إغلاقها قبل ذلك.','Closes after 5 seconds or on dismissal.')+'</small>')+'</div></div>'+
 '<div class="d-flex justify-content-end gap-2 mb-3">'+btn('cancel',cancel,'x','label-secondary')+btn('save',save,'save')+'</div>'
 initSelect('spBrands',x.brands.map(String))
 const updateAudience=()=>{
  const publicMode=$('spPlacement').value==='prelogin'
  $('spFrequency').parentElement.hidden=publicMode
  $('spPlacement').parentElement.className=publicMode?'col-12':'col-md-6'
  $('spBrands').parentElement.hidden=publicMode
  $('spRoles').hidden=publicMode
  $('spPublic').hidden=!publicMode
 }
 initSelect('spFrequency',x.frequency==='prelogin'?'login':x.frequency)
 initSelect('spPlacement',placement(x.frequency)).on('change',updateAudience)
 updateAudience()
 const dates=()=>{$('spDates').hidden=!$('spPeriod').checked}
 $('spPeriod').onchange=dates;dates()
 $('spPhoto').onchange=()=>{
  msg()
  if(upload)URL.revokeObjectURL(upload)
  upload=''
  const f=$('spPhoto').files[0],art=$('spArt')
  if(f&&(!['image/png','image/jpeg'].includes(f.type)||f.size>4194304)){$('spPhoto').value='';msg(errors[415])}
  else if(f)upload=URL.createObjectURL(f)
  art.hidden=!upload&&!x.id
  if(!art.hidden)art.src=upload||thumbnail(x)
 }
 $('spTitle').focus({preventScroll:true});if(root.getBoundingClientRect().top<0)root.scrollIntoView({block:'start',behavior:'instant'})
}
function values(){
 const ar=$('spAr').value.trim(),en=$('spEn').value.trim(),link=$('spLink').value.trim()
 if(link&&(!/^https?:\/\//i.test(link)||!$('spLink').checkValidity()))throw Error(t('أدخل رابط HTTP أو HTTPS كاملًا.','Enter a full HTTP or HTTPS link.'))
 if(!upload&&!edit.id)throw Error(t('ارفع صورة الشاشة أولًا.','Select an image first.'))
 return {ar,en,link,image:upload||image(edit)}
}
async function storeScreen(){
 const v=values(),fd=new FormData()
 if(!v.ar||!v.en)throw Error(t('أدخل الاسم بالعربية والإنجليزية.','Both names are required.'))
 for(const key of ['ar','en','link'])fd.set(key,v[key])
 const beforeLogin=$('spPlacement').value==='prelogin'
 if(!beforeLogin)for(const key of ['Brands','Roles']){
  const ids=key==='Roles'?Array.from($('spRoles').querySelectorAll(':checked'),el=>el.value):jQuery($('spBrands')).val()
  if(!ids?.length)throw Error(t('حدّد علامة تجارية وفئة مستهدفة واحدة على الأقل.','Choose at least one brand and user type.'))
  fd.set(key,ids.join(','))
 }
 if($('spPeriod').checked){
  const a=$('spStart').value,b=$('spEnd').value
  if(!a||!b||b<=a)throw Error(t('حدّد بداية ونهاية، على أن تكون النهاية بعد البداية.','Choose an end after the start.'))
  fd.set('starts',a);fd.set('ends',b)
 }
 fd.set('frequency',beforeLogin?'prelogin':$('spFrequency').value)
 fd.set('enabled',$('spEnabled').checked?'1':'0')
 if(upload)fd.set('photo',$('spPhoto').files[0])
 const items=await api('save',edit,fd)
 filters={page:0,brand:'',status:'',text:''}
 refresh(items,t('تم حفظ الشاشة الترحيبية.','Splash screen saved.'))
}
function confirmRemoval(x){
 const d=$('spConfirm')
 $('spQuestion').textContent=t('حذف الشاشة الترحيبية؟','Delete splash screen?')
 $('spItem').textContent=label(x)
 $('spCancel').textContent=cancel;$('spRemove').textContent=del
 return new Promise(resolve=>{
  d.hidden=false
  d.returnValue=''
  $('spCancel').onclick=()=>d.close()
  $('spRemove').onclick=()=>d.close('yes')
  d.onclose=()=>{d.hidden=true;resolve(d.returnValue==='yes')}
  d.showModal()
 })
}
work.addEventListener('click',async e=>{
 const b=e.target.closest('[data-sp]')
 if(!b||pending)return
 pending=true;msg()
 try{
  const [action,id]=b.dataset.sp.split(':'),x=id?db.items.find(v=>v.id===+id):edit
  switch(action){
   case 'reset':filters={page:0,brand:'',status:'',text:''};list();break
   case 'prev':filters.page--;rows();break
   case 'next':filters.page++;rows();break
   case 'new':editor({id:0,brands:[],roles:[],frequency:'login',enabled:true});break
   case 'edit':editor(x);break
   case 'phone':case 'preview':await showWelcome(edit?values():{...x,image:image(x)},action==='phone');break
   case 'cancel':list();break
   case 'save':{
    const previous=b.innerHTML
    b.disabled=true;b.textContent=t('جارٍ الحفظ…','Saving…')
    try{await storeScreen()}finally{b.innerHTML=previous}
    break
   }
   case 'delete':case 'toggle':
    if(action==='delete'&&!await confirmRemoval(x))return
    refresh(await api(action,x),t('تم تحديث القائمة.','List updated.'));break
  }
 }catch(err){msg(err.message)}finally{pending=false;b.disabled=false}
})
root.addEventListener('keydown',e=>{if(e.key==='Enter'&&e.target.matches('input:not([type=file])')&&!e.target.closest('.select2-container'))e.preventDefault()})
load().catch(e=>msg(e.message))
})()

