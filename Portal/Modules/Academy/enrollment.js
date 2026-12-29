(() => {
'use strict'
const admin=document.getElementById('enrollment'),root=admin||document.getElementById('academyDemo')
const $=id=>document.getElementById(id)
const esc=v=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]))
async function call(op,params={},proof){
 const payload=proof?new FormData():new URLSearchParams()
 payload.set('data',JSON.stringify({op,...params}))
 if(proof)payload.append('evidence',proof)
 const res=await fetch('/Modules/Academy/Training.ashx',{method:'POST',headers:{'X-Academy':root.dataset.token},body:payload})
 if(!res.headers.get('Content-Type')?.includes('application/json'))throw Error('انتهت الجلسة. أعد تحميل الصفحة.')
 const body=await res.json()
 if(!res.ok)throw Error(body.error||'تعذّر إتمام الطلب.')
 return body.result
}

async function assessments(){
 const box=$('assessmentArea')
 let queue
 try{queue=await call('queue')}catch(e){box.textContent=e.message;return}
 if(!queue.length){box.replaceChildren();return}
 box.innerHTML='<details class="card p-3 mt-3"><summary class="fw-bold text-primary"><i class="bx bx-task" aria-hidden="true"></i> فحوص عملية بانتظار تقييمك ('+queue.length+')</summary>'+
 queue.map((item,i)=>{
  const p=item.practical
  return '<details class="border-top mt-3 py-3"><summary>'+esc(item.name)+' · '+esc(item.path)+' · '+(p.final?'الفحص النهائي':esc(p.name))+'</summary>'+
  '<p>'+esc(p.instructions)+'</p><div class="py-3">النجاح '+p.pass+'% · الأخطاء الحرجة المسموحة '+p.allowed+(item.previous?.pass===false?' · إعادة الفحص':'')+'</div>'+
  p.checks.map((c,j)=>'<fieldset class="assessment-line"><legend>'+esc([c.groupName,c.name,c.instruction].filter(Boolean).join(' · '))+' · '+c.weight+'%'+(c.critical?' · بند حرج':'')+'</legend>'+
   '<label><input type="radio" name="eval-'+i+'-'+j+'" value="1" '+(c.retained?'checked disabled':'')+'> اجتاز</label><label><input type="radio" name="eval-'+i+'-'+j+'" value="0" '+(c.retained?'disabled':'')+'> لم يجتز</label><input class="form-control mt-1" maxlength="500" placeholder="ملاحظة اختيارية على البند" aria-label="ملاحظة البند '+(j+1)+'"></fieldset>').join('')+
  '<label class="d-block mb-2">صورة إثبات الفحص '+(p.evidenceRequired?'*':'(اختيارية)')+' · JPEG أو PNG حتى 4 ميغابايت<input type="file" class="form-control" accept="image/jpeg,image/png" '+(p.evidenceRequired?'required':'')+'></label><label class="d-block">ملاحظات الفحص<textarea class="form-control" rows="2" maxlength="1000"></textarea></label><div class="my-2" role="status"></div><button type="button" class="btn btn-primary mt-2" data-assess="'+i+'">تسجيل الفحص</button></details>'
 }).join('')+'</details>'
 box.onclick=async event=>{
  const button=event.target.closest('[data-assess]')
  if(!button)return
  const container=button.closest('details'),status=container.querySelector('[role=status]')
  const marks=Array.from(container.querySelectorAll('fieldset'),f=>f.querySelector(':checked')?.value)
  if(marks.includes(undefined)){status.textContent='اختر نتيجة كل بند أولًا.';return}
  const item=queue[button.dataset.assess]
  const proof=container.querySelector('input[type=file]').files[0]
  if(!proof&&item.practical.evidenceRequired){status.textContent='أرفق صورة إثبات الفحص.';return}
  if(proof&&(!['image/png','image/jpeg'].includes(proof.type)||proof.size>4194304)){status.textContent='اختر صورة PNG أو JPEG حتى 4 ميغابايت.';return}
  const p=item.practical,passed=p.checks.reduce((n,c,i)=>n+(marks[i]==='1'?c.weight:0),0)>=p.pass&&p.checks.filter((c,i)=>c.critical&&marks[i]==='0').length<=p.allowed
  if(item.practical.reasonRequired&&!container.querySelector('textarea').value.trim()&&!passed){status.textContent='أدخل ملاحظة حول البنود غير المجتازة.';return}
  if(!confirm('تسجيل نتيجة الفحص للموظف «'+item.name+'»؟'))return
  button.disabled=true
  try{
   const result=await call('evaluate',{employee:item.employee,id:item.id,version:item.version,note:container.querySelector('textarea').value,notes:Array.from(container.querySelectorAll('fieldset .form-control'),x=>x.value),marks:marks.map(x=>x==='1')},proof)
   container.innerHTML='<p role="status">'+esc(item.name)+' · '+result.score+'% · '+(result.pass?'اجتاز الفحص':'لم يجتز الفحص')+' · الأخطاء الحرجة '+result.errors+'</p>'
   if(admin)await loadRoster()
  }catch(e){status.textContent=e.message;button.disabled=false}
 }
}

const phase={limit:'استنفد المحاولات',new:'تحديد المستوى',pre:'اختبار قبلي',watch:'المشاهدة',quick:'اختبار المادة',post:'اختبار المرحلة',pending:'فحص المرحلة',final:'الفحص النهائي',done:'مكتمل'}
let ready=false,staff=[],paths=[],page=0,seq=0,selected,action,brand=0
const size=20
function select(el,options,placeholder,parent){
 const target=window.jQuery(el)
 if(target.hasClass('select2-hidden-accessible'))target.select2('destroy')
 el.replaceChildren(new Option(placeholder,''),...options.map(x=>new Option(x.name,x.id)))
 target.select2({dir:'rtl',width:'100%',minimumResultsForSearch:0,dropdownParent:window.jQuery(parent||document.body)})
}
const picked=new Set()
let group=[]
async function loadRoster(){
 picked.clear()
 group=[]
 const stamp=++seq
 brand=Number($('trainBrand').value)
 const notice=$('trainNotice')
 $('trainRoster').replaceChildren()
 ready=false;staff=[];paths=[];page=0
 if(!brand){notice.textContent='اختر علامة تجارية لعرض الموظفين.';return}
 notice.textContent='جارٍ تحميل الموظفين…'
 try{
  const response=await call('roster',{brand})
  if(stamp!==seq)return
  staff=response.staff;paths=response.paths;ready=true
  roster()
 }catch(e){if(stamp===seq)notice.textContent=e.message}
}
function roster(){
 if(!brand||!ready)return
 const filter=$('trainSearch').value.trim().toLowerCase(),unlinked=$('trainFilter').getAttribute('aria-pressed')==='true'
 const matches=staff.filter(s=>(!unlinked||!s.id||s.changed||s.paused||s.phase==='limit')&&[s.name,s.number,s.branch,s.job,s.grade].join(' ').toLowerCase().includes(filter))
 if(filter)matches.sort((a,b)=>Number(String(b.number)===filter)-Number(String(a.number)===filter))
 const pages=Math.max(1,Math.ceil(matches.length/size))
 page=Math.max(0,Math.min(page,pages-1))
 $('trainNotice').textContent=(paths.length?'':'لا توجد مسارات منشورة متاحة لهذه العلامة. ')+(matches.length?'عدد الموظفين '+matches.length:'لم نجد موظفين مطابقين.')
 const pageRows=matches.slice(page*size,page*size+size)
 const selectedPage=pageRows.length&&pageRows.every(s=>picked.has(s.employee))
 const actions='<div class="d-flex flex-wrap gap-2 align-items-center my-3"><button type="button" data-batch="page" class="btn btn-sm btn-label-secondary">'+(selectedPage?'إلغاء تحديد الصفحة':'تحديد الصفحة')+'</button><button type="button" data-batch="assign" class="btn btn-sm btn-primary" '+(!picked.size?'disabled':'')+'>معاينة الربط الجماعي ('+picked.size+')</button><button type="button" data-batch="clear" class="btn btn-sm btn-link">مسح التحديد</button><small>حتى 50 موظفًا من العلامة نفسها</small></div>'
 $('trainRoster').innerHTML=actions+(matches.length?'<div class="table-responsive"><table class="table table-hover align-middle"><thead><tr><th>الموظف والفرع</th><th>الوظيفة والدرجة</th><th>المسار والإصدار</th><th>الحالة</th><th>الإجراءات</th></tr></thead><tbody>'+
 pageRows.map(s=>{
  const current=paths.find(p=>p.id===s.path)
  const state=s.changed?'تغيّرت الوظيفة أو العلامة':s.paused?'المسار موقوف':!s.id?'غير مرتبط':phase[s.phase]
  const btn=(op,label)=>'<button type="button" data-op="'+op+'" class="btn btn-sm btn-label-primary">'+label+'</button>'
  const canAssign=paths.some(p=>s.changed||p.id!==s.path||p.rev!==s.rev)
  return '<tr data-employee="'+s.employee+'"><td><input class="form-check-input me-2" type="checkbox" data-pick="'+s.employee+'" aria-label="تحديد '+esc(s.name)+'" '+(picked.has(s.employee)?'checked':'')+'><a href="Tracking.aspx?employee='+s.employee+'">'+esc(s.name)+'</a>'+' <bdi>'+esc(s.number)+'</bdi><small class="d-block text-muted">'+esc(s.branch)+'</small></td><td>'+esc([s.job,s.grade].filter(Boolean).join(' · ')||'—')+'</td>'+
   '<td>'+esc(current?.name||'—')+(s.rev?' · '+s.rev:'')+'</td><td>'+esc(state)+'</td><td><div class="d-flex flex-wrap gap-1">'+
   (canAssign?btn('assign',s.id?'تغيير الربط':'ربط المسار'):'')+(s.id?btn('release','فك الربط'):'')+
   (s.id&&!s.changed&&!s.paused&&s.phase==='limit'?btn('grant','محاولة إضافية'):'')+'</div></td></tr>'
 }).join('')+'</tbody></table></div>'+
 (pages>1?'<div class="p-3 d-flex align-items-center gap-3"><button type="button" data-page="-1" class="btn btn-label-primary" '+(!page?'disabled':'')+'>السابق</button>'+(page+1)+' / '+pages+'<button type="button" class="btn btn-label-primary" data-page="1" '+(page+1===pages?'disabled':'')+'>التالي</button></div>':''):'')
}
async function manager(){
 const dialog=$('trainDialog')
 const brandSelect=$('trainBrand')
 try{
  select(brandSelect,await call('brands'),'اختر العلامة التجارية')
  window.jQuery(brandSelect).on('change',loadRoster)
  const query=new URLSearchParams(location.search)
  if(query.get('brand')&&[...brandSelect.options].some(o=>o.value===query.get('brand'))){
   $('trainSearch').value=query.get('number')||''
   window.jQuery(brandSelect).val(query.get('brand')).trigger('change.select2')
  }
  await loadRoster()
 }catch(e){$('trainNotice').textContent=e.message;return}
 $('trainFilter').onclick=e=>{
  const pressed=e.currentTarget.getAttribute('aria-pressed')!=='true'
  e.currentTarget.setAttribute('aria-pressed',String(pressed))
  e.currentTarget.classList.toggle('active',pressed)
  page=0;roster()
 }
 $('trainSearch').oninput=()=>{page=0;roster()}
 $('trainSearch').onkeydown=e=>{if(e.key==='Enter')e.preventDefault()}
 $('trainRoster').onchange=e=>{
  const el=e.target
  if(!el.dataset.pick)return
  const n=Number(el.dataset.pick)
  if(el.checked&&picked.size>=50){el.checked=false;$('trainNotice').textContent='الحد الأقصى 50 موظفًا.';return}
  if(el.checked)picked.add(n);else picked.delete(n)
  roster()
  $('trainRoster').querySelector('[data-pick="'+n+'"]')?.focus()
 }
 $('trainRoster').onclick=e=>{
  const btn=e.target.closest('button')
  if(!btn)return
  if(btn.dataset.page){page+=Number(btn.dataset.page);roster();return}
  if(btn.dataset.batch==='clear'){picked.clear();roster();return}
  if(btn.dataset.batch==='page'){
   const ids=[...$('trainRoster').querySelectorAll('[data-pick]')].map(el=>+el.dataset.pick)
   const clear=ids.every(n=>picked.has(n))
   if(!clear&&new Set([...picked,...ids]).size>50){$('trainNotice').textContent='الحد الأقصى 50 موظفًا.';return}
   ids.forEach(n=>clear?picked.delete(n):picked.add(n));roster();return
  }
  group=[]
  if(btn.dataset.batch==='assign'){
   group=staff.filter(s=>picked.has(s.employee))
   const choices=paths.filter(p=>group.every(s=>s.changed||p.id!==s.path||p.rev!==s.rev))
   if(!choices.length){$('trainNotice').textContent='لا يوجد مسار منشور جديد مشترك للمحدّدين.';return}
   action='assignGroup'
   $('trainTitle').textContent='معاينة ربط '+group.length+' موظفًا'
   $('trainContext').innerHTML='سيُحفظ السجل السابق ويبدأ كل موظف من تحديد المستوى. إذا تعذّر ربط أحد الموظفين فلن يتم تغيير أي ربط.<span class="d-block my-2" style="max-height:30vh;overflow:auto">'+group.map(s=>'<span class="d-block py-1 border-bottom">'+esc(s.number)+' · '+esc(s.name)+' · '+esc(s.branch)+' — '+esc(paths.find(p=>p.id===s.path)?.name||(s.id?'مسار سابق':'غير مرتبط'))+'</span>').join('')+'</span>'
   $('pathOptions').hidden=false;$('trainError').textContent='';dialog.showModal()
   select($('trainPath'),choices.map(p=>({...p,name:p.name+' · الإصدار '+p.rev})),'اختر المسار الجديد',dialog)
   return
  }
  action=btn.dataset.op
  selected=staff.find(s=>s.employee===Number(btn.closest('tr').dataset.employee))
  $('trainTitle').textContent=btn.textContent+' · '+selected.name
  $('trainContext').textContent=action==='grant'?'تُتاح محاولة واحدة بعد استنفاد المحاولات.':selected.id?'سيُغلق الربط الحالي مع حفظ السجل. يبدأ أي ربط جديد من تحديد المستوى.':'اختر مسارًا واحدًا لتثبيت الإصدار المنشور للموظف.'
  $('pathOptions').hidden=action!=='assign'
  $('trainError').textContent=''
  dialog.showModal()
  if(action==='assign')select($('trainPath'),paths.filter(p=>selected.changed||p.id!==selected.path||p.rev!==selected.rev).map(p=>({...p,name:p.name+' · الإصدار '+p.rev})),'اختر مسارًا تعليميًا',dialog)
 }
 window.jQuery($('trainPath')).on('change',()=>{$('trainError').textContent=''})
 const confirmButton=$('trainConfirm')
 dialog.oncancel=e=>{if(confirmButton.disabled)e.preventDefault()}
 $('trainCancel').onclick=()=>dialog.close()
 confirmButton.onclick=async()=>{
  const path=paths.find(p=>p.id===$('trainPath').value)
  if((action==='assign'||action==='assignGroup')&&!path){$('trainError').textContent='اختر المسار أولًا.';return}
  confirmButton.disabled=$('trainCancel').disabled=true
  try{
   if(action==='assignGroup')await call(action,{brand,path:path.id,rev:path.rev,members:group.map(({employee,id,version})=>({employee,id,version}))})
   else await call(action,{brand,employee:selected.employee,id:selected.id,version:selected.version,path:path?.id,rev:path?.rev})
   dialog.close()
   await loadRoster()
   if(ready)$('trainNotice').textContent='تم حفظ التغيير. '+$('trainNotice').textContent
   assessments()
  }catch(e){$('trainError').textContent=e.message}
  finally{confirmButton.disabled=$('trainCancel').disabled=false}
 }
}
assessments()
if(admin)manager()
})()
