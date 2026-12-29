(()=>{
'use strict'
const root=document.getElementById('learnTrack'),$=id=>document.getElementById('tr'+id)
const query=new URLSearchParams(location.search),employee=query.get('employee')
const en=query.has('lang')?query.get('lang')==='en':document.documentElement.lang==='en'&&document.documentElement.dir==='ltr'
const t=(ar,eng)=>en?eng:ar,dir=t('rtl','ltr')
root.dir=dir
root.lang=t('ar','en')
const e=v=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]))
const ic=n=>'<i aria-hidden="true" class="bx bx-'+n+'"></i>'
const pill=(label,c='secondary')=>'<span class="badge bg-label-'+c+'">'+e(label)+'</span>'
const button=(id,title,icon,style='label-primary')=>'<button type="button" id="tr'+id+'" class="btn btn-'+style+'">'+ic(icon)+e(title)+'</button>'
const link=(url,label,icon,style='label-primary')=>'<a href="'+e(url)+'" class="btn btn-'+style+'">'+ic(icon)+e(label)+'</a>'
const date=(v,time=false)=>v?new Intl.DateTimeFormat(t('ar-JO-u-nu-latn','en-GB'),{timeZone:'Asia/Amman',year:'numeric',month:'short',day:'numeric',...(time?{hour:'2-digit',minute:'2-digit'}:{})}).format(new Date(typeof v==='number'?v*1000:v)):'—'
const dur=s=>s==null?'—':new Date(Math.floor(s)*1000).toISOString().slice(11,19)
const span=s=>s==null?'—':Math.floor(Math.max(0,s)/86400)+t(' يوم ','d ')+dur(Math.max(0,s))
const pct=n=>n==null?'—':n+'%'
const bar=n=>'<div class="progress"><div class="progress-bar" style="width:'+Math.max(0,Math.min(100,+n||0))+'%"></div></div>'
const table=(heads,rows)=>'<div class="table-responsive" tabindex="0"><table class="table table-hover align-middle type-table w-100" data-enhanced="1"><thead><tr>'+heads.map(h=>'<th scope="col">'+e(h)+'</th>').join('')+'</tr></thead><tbody>'+rows.map(row=>'<tr>'+row.map(cell=>'<td>'+cell+'</td>').join('')+'</tr>').join('')+'</tbody></table></div>'
const empty=(text=t('لا توجد سجلات بعد','No records yet'))=>'<p class="text-muted p-4 text-center">'+e(text)+'</p>'
const avatar=x=>{let src=(x.photo||'').replace(/^~\//,'/');if(!/^\/[a-z0-9_/-]+\.(png|jpg|jpeg|webp)$/i.test(src))src='/assets/img/Prosto/avatar-male.png';return '<img class="tr-avatar" alt="" loading="lazy" src="'+e(src)+'">'}
const status={unlinked:t('غير مرتبط','Unassigned'),new:t('تحديد المستوى','Placement'),pre:t('اختبار قبلي','Pre-test'),quick:t('اختبار سريع','Quiz'),watch:t('المشاهدة','Watching'),post:t('اختبار بعدي','Post-test'),pending:t('فحص المرحلة','Stage assessment'),final:t('الفحص النهائي','Final assessment'),done:t('مكتمل','Completed'),limit:t('استنفد المحاولات','Attempts exhausted'),changed:t('بحاجة لمراجعة الربط','Review assignment'),paused:t('موقوف','Paused'),closed:t('انتهى الربط','Closed'),skipped:t('تجاوزها بتحديد المستوى','Waived by placement'),passed:t('مجتاز','Passed'),current:t('الحالية','Current'),locked:t('مقفلة','Locked')}
const badge=k=>pill(status[k]||k,({done:'success',passed:'success',current:'success',limit:'danger',changed:'danger',pending:'warning',final:'warning',unlinked:'secondary',paused:'secondary',locked:'secondary'})[k]||'primary')
const timing={late:t('متأخر','Overdue'),onTime:t('ضمن المدة','On time'),soon:t('قارب الموعد','Due soon'),waiting:t('بانتظار المقيّم','Awaiting assessor')}
const labels={brand:t('العلامة التجارية','Brand'),branch:t('الفرع','Branch'),department:t('القسم','Department'),path:t('المسار التعليمي','Learning path'),status:t('حالة التعلّم','Learning status'),linked:t('الارتباط بالمسار','Assignment'),q:t('الاسم أو الرقم الوظيفي','Name or employee number'),region:t('المنطقة','Region'),branchType:t('نوع الفرع','Branch type'),family:t('العائلة الوظيفية','Job family'),job:t('المسمّى الوظيفي','Job title'),grade:t('الدرجة','Grade'),level:t('المستوى الحالي','Current level'),stage:t('المرحلة الحالية','Current stage'),timing:t('الالتزام بالمدة','Schedule'),min:t('الإنجاز من %','Progress from %'),max:t('الإنجاز إلى %','Progress to %'),from:t('الربط من','Assigned from'),to:t('الربط إلى','Assigned to')}
const metrics={all:[t('إجمالي الموظفين','All employees'),'group','primary'],unlinked:[t('غير مرتبطين','Unassigned'),'unlink','secondary'],new:[t('لم يبدأوا','Not started'),'time-five','info'],active:[t('قيد التعلّم','In progress'),'book-reader','primary'],waiting:[t('بانتظار الفحص','Awaiting assessment'),'task','warning'],late:[t('متأخّرون','Overdue'),'alarm','danger'],done:[t('أتمّوا المسار','Completed'),'award','success'],limit:[status.limit,'error-circle','danger']}
const filters={linked:{yes:t('مرتبطون','Assigned'),no:t('غير مرتبطين','Unassigned')},status:Object.fromEntries(Object.entries(status).slice(0,12)),timing}
const storeKey='academy-track-'+root.dataset.user+dir
let state={filters:{},sort:'name',desc:false,page:0},token=0,debounce,report,mode='overview'
const val=k=>state.filters[k]||''
const url=(id,tab='overview',enrollment='')=>'Tracking.aspx?'+new URLSearchParams({lang:root.lang,...(id?{employee:id,tab,enrollment}:{})})
const profileUrl=(x,tab)=>url(x.employee,tab)
const title=employee?t('الملف التعليمي','Learning profile'):t('متابعة الموظفين','Employee progress')
document.title=title
globalThis.Sys?.Application?.add_load(()=>{document.title=title})
function notice(msg='',bad=false){
 $('Notice').className=bad?'alert alert-danger':'text-muted my-2'
 $('Notice').textContent=msg
 if(bad)$('Notice').insertAdjacentHTML('beforeend',button('Retry',t('إعادة المحاولة','Retry'),'refresh'))
}
async function api(op,params){
 const res=await fetch('Training.ashx',{method:'POST',headers:{'X-Academy':root.dataset.token},body:new URLSearchParams({data:JSON.stringify({op,lang:root.lang,...params})})})
 if(res.ok&&op==='exportTracking'&&res.headers.get('content-type')?.includes('spreadsheetml'))return res.blob()
 if(!res.headers.get('content-type')?.includes('application/json'))throw Error(t('أعد تسجيل الدخول.','Please sign in again.'))
 const body=await res.json()
 if(!res.ok)throw Error(en?'Check your access or reload the page.':body.error)
 return body.result
}
function header(actions){
 const change=new URL(location.href);change.searchParams.set('lang',t('en','ar'))
 $('Header').innerHTML='<div><small class="text-muted">'+t('الأكاديمية التعليمية','Academy')+'</small><h1 class="h4 mb-0">'+title+'</h1></div><div class="tr-actions">'+actions+link(change.href,t('English','العربية'),'globe','label-secondary')+'</div>'
}
function select(el,options,selected){
 const jq=window.jQuery(el)
 if(jq.hasClass('select2-hidden-accessible'))jq.select2('destroy')
 el.replaceChildren(new Option(t('الكل','All'),''),...Object.entries(options).map(([id,text])=>new Option(text,id)))
 el.value=selected
 jq.select2({dir,width:'100%',minimumResultsForSearch:0})
}
function input(k){
 const type=({q:'search',min:'number',max:'number',from:'date',to:'date'})[k]
 return '<div><label class="form-label" for="tr-'+k+'">'+labels[k]+'</label>'+(type?'<input class="form-control" type="'+type+'" value="'+e(val(k))+'" '+(type==='number'?'min="0" max="100"':''):'<select class="form-select"')+' data-key="'+k+'" id="tr-'+k+'">'+(type?'':'</select>')+'</div>'
}
function listing(){
 try{const saved=JSON.parse(sessionStorage.getItem(storeKey));if(saved&&saved.filters)state=saved}catch{}
 header(button('Export',t('تصدير Excel','Export Excel'),'spreadsheet')+button('Refresh',t('تحديث','Refresh'),'refresh','primary'))
 const keys=Object.keys(labels)
 $('List').hidden=false
 $('List').innerHTML='<div class="tr-kpis mb-4" id="trStats"></div><section class="card mb-4"><div class="card-body"><div class="tr-fields">'+keys.slice(0,7).map(input).join('')+
 '<div class="tr-actions">'+button('More',t('فلاتر إضافية','More filters'),'filter-alt')+button('Reset',t('مسح','Reset'),'reset','label-secondary')+'</div></div><div class="tr-fields mt-3" id="trMoreFields" hidden>'+keys.slice(7).map(input).join('')+'</div></div></section>'+
 '<section class="card"><div class="card-header d-flex align-items-center justify-content-between flex-wrap"><h2 class="h5 m-0" id="trTotal"></h2><div id="trChip"></div></div><div id="trResults"></div></section>'
 $('More').setAttribute('aria-controls','trMoreFields')
 const expand=open=>{$('MoreFields').hidden=!open;$('More').setAttribute('aria-expanded',String(open));state.more=open}
 expand(state.more||keys.slice(7).some(val))
 $('More').onclick=()=>expand(!state.more)
 $('Refresh').onclick=()=>loadList()
 $('Reset').onclick=()=>{state={filters:{},page:0,sort:'name',desc:false};expand(false);$('List').querySelectorAll('input').forEach(x=>x.value='');loadList()}
 $('Export').onclick=async()=>{
  $('Export').disabled=true
  try{const file=await api('exportTracking',state),a=document.createElement('a');a.href=URL.createObjectURL(file);a.download='Learning.xlsx';a.click();setTimeout(()=>URL.revokeObjectURL(a.href),30000)}
  catch(err){notice(err.message,true)}finally{$('Export').disabled=false}
 }
 const affected={brand:'region branchType branch department family job grade path level stage',region:'branch department',branchType:'branch department',branch:'department',family:'job grade',job:'grade',path:'level stage',level:'stage'}
 function changed(){
  const k=this.dataset.key
  state.filters[k]=this.value
  if(affected[k])for(const child of affected[k].split(' '))delete state.filters[child]
  state.page=0;delete state.filters.metric
  clearTimeout(debounce);token++
  debounce=setTimeout(loadList,k==='q'?280:0)
 }
 window.jQuery($('List')).on('change','select[data-key]',changed)
 $('List').querySelectorAll('input').forEach(x=>{x.oninput=changed;x.onkeydown=event=>{if(event.key==='Enter'){event.preventDefault();loadList()}}})
 $('List').onclick=ev=>{
  const b=ev.target.closest('[data-metric],[data-page],[data-sort]')
  if(!b)return
  if(b.dataset.metric){state.filters.metric=val('metric')===b.dataset.metric?'all':b.dataset.metric;state.page=0}
  if(b.dataset.page){state.page+=Number(b.dataset.page)}
  if(b.dataset.sort){state.desc=state.sort===b.dataset.sort&&!state.desc;state.sort=b.dataset.sort;state.page=0}
  loadList(false,b.dataset)
 }
 loadList(true)
}
const saveState=()=>{try{sessionStorage.setItem(storeKey,JSON.stringify({...state,y:window.scrollY}))}catch{}}
async function loadList(restore=false,focus=null){
 clearTimeout(debounce)
 const seq=++token
 $('Export').disabled=true
 const invalid=['min','max'].some(k=>val(k)&&(+val(k)<0||+val(k)>100))||val('max')&&+val('min')>+val('max')||val('to')&&val('from')>val('to')
 if(invalid){notice(t('راجع نطاق التواريخ ونسب الإنجاز من ٠ إلى ١٠٠.','Check date and progress ranges.'),true);return}
 notice(t('جارٍ تحميل الموظفين…','Loading employees…'))
 try{
  const r=await api('tracking',state)
  if(seq!==token)return
  state.page=r.page
  for(const [k,v] of Object.entries({...r.options,...filters})){
   const el=$('-'+k),options=Array.isArray(v)?Object.fromEntries(v.map(x=>[x,x])):v
   if(val(k)&&!options[val(k)])options[val(k)]=val(k)
   if(el.value!==val(k)||el.dataset.values!==JSON.stringify(options)){select(el,options,val(k));el.dataset.values=JSON.stringify(options)}
  }
  notice()
  drawList(r)
  if(restore&&state.y)requestAnimationFrame(()=>window.scrollTo(0,state.y))
  if(focus){
   const k=['metric','page','sort'].find(x=>focus[x])
   $('List').querySelector('[data-'+k+'="'+focus[k]+'"]')?.focus({preventScroll:true})
   if(k==='page')$('Total').scrollIntoView({block:'center'})
  }
  $('Export').disabled=false
 }catch(err){if(seq===token){notice(err.message,true);$('Results').replaceChildren()}}
}
function schedule(x){
 if(x.linked!=='yes')return '—'
 const n=x.remaining
 return pill(timing[x.timing],({late:'danger',soon:'warning',waiting:'info',onTime:'success'})[x.timing])+'<small>'+e(x.timing==='late'?Math.max(1,Math.ceil(((x.closed||(x.phase==='done'?x.updated:Date.now()/1000))-x.due)/86400))+t(' يوم تأخير',' days late'):n>0&&x.phase!=='done'?n+t(' يوم متبقٍ',' days left'):date(x.due))+'</small>'
}
const identity=x=>'<div class="tr-id">'+avatar(x)+'<div><strong>'+e(x.name)+'</strong> <bdi>'+e(x.number)+'</bdi><small>'+e([x.branch,x.department].filter(Boolean).join(' · '))+'</small><small>'+e([x.job,x.grade].filter(Boolean).join(' · '))+'</small></div></div>'
const adminUrl=x=>'Enrollment.aspx?'+new URLSearchParams({brand:x.brandId,number:x.number})
function drawList(r){
 const selected=val('metric')||'all'
 $('Stats').innerHTML=Object.entries(metrics).map(([key,[label,icon,color]])=>'<button type="button" class="card tr-stat" data-metric="'+key+'" aria-pressed="'+(selected===key)+'"><span class="avatar-initial rounded bg-label-'+color+'">'+ic(icon)+'</span><span><b>'+r.metrics[key]+'</b>'+label+'</span></button>').join('')
 $('Total').textContent=t('الموظفون','Employees')+' · '+r.count
 $('Chip').innerHTML=selected==='all'?'':'<button type="button" class="btn btn-sm btn-label-primary" data-metric="all">'+metrics[selected][0]+ic('x')+'</button>'
 if(!r.count){$('Results').innerHTML=empty(t('لا توجد نتائج مطابقة. جرّب تغيير الفلاتر أو مسحها.','No matches. Change or reset filters.'));return}
 const cols={name:t('الموظف','Employee'),path:labels.path,percent:t('إنجاز المواد','Progress'),remaining:labels.timing,status:labels.status}
 const headings=Object.entries(cols).map(([k,label])=>'<th scope="col" '+(k===state.sort?'aria-sort="'+(state.desc?'descending':'ascending')+'"':'')+'><button type="button" data-sort="'+k+'">'+label+ic(k===state.sort?(state.desc?'down-arrow-alt':'up-arrow-alt'):'sort-alt-2')+'</button></th>').join('')
 const rows=r.rows.map((x,i)=>{
  const linked=x.linked==='yes',p=profileUrl(x)
  const mainAction=link(p,t('الملف التعليمي','Profile'),'book-reader')
  const actions=(!linked&&!(r.admin&&x.brandId&&x.active==='True'))?mainAction:mainAction+'<details class="tr-extra"><summary>'+t('إجراءات','Actions')+'</summary>'+
   (linked?link(profileUrl(x,'exams'),t('النتائج','Results'),'list-check')+link(profileUrl(x,'checks'),t('الفحوص','Assessments'),'task'):'')+
   (r.admin&&x.brandId&&x.active==='True'?link(adminUrl(x),x.phase==='limit'?t('منح محاولة','Grant attempt'):linked?t('إدارة الربط','Manage assignment'):t('ربط المسار','Assign'),'link'):'')+'</details>'
  return '<tr><td>'+(state.page*20+i+1)+'</td><td><a href="'+p+'">'+identity(x)+'</a></td><td>'+(linked?'<strong>'+e(x.path)+'</strong><small>'+t('الإصدار ','Release ')+x.rev+' · '+date(x.assigned)+'</small><small>'+e([x.level,x.stage].filter(Boolean).join(' · '))+'</small>'+(x.demo?pill(t('تجريبي','Demo'),'info'):''):'—')+'</td><td>'+(linked?'<bdi>'+pct(x.percent)+'</bdi>'+bar(x.percent)+'<small>'+x.completed+' / '+x.needed+t(' مواد',' materials')+' · '+x.passed+' / '+(x.stageCount-x.start)+t(' مراحل',' stages')+'</small>':'—')+'</td><td>'+schedule(x)+'</td><td>'+badge(x.status)+'</td><td>'+actions+'</td></tr>'
 }).join('')
 $('Results').innerHTML='<div class="table-responsive" tabindex="0"><table class="table type-table table-hover align-middle w-100" data-enhanced="1"><thead><tr><th>#</th>'+headings+'<th>'+t('الإجراءات','Actions')+'</th></tr></thead><tbody>'+rows+'</tbody></table></div><div class="tr-actions p-3 justify-content-center"><button type="button" class="btn btn-label-secondary" data-page="-1" '+(state.page===0?'disabled':'')+'>'+t('السابق','Previous')+'</button><bdi>'+(state.page+1)+' / '+Math.ceil(r.count/20)+'</bdi><button type="button" class="btn btn-label-primary" data-page="1" '+((state.page+1)*20>=r.count?'disabled':'')+'>'+t('التالي','Next')+'</button></div>'
}
const tabs={overview:[t('نظرة عامة','Overview'),'grid-alt'],stages:[t('المراحل والمواد','Stages & lessons'),'layer'],exams:[t('الاختبارات والنتائج','Exams & results'),'edit'],checks:[t('الفحوص العملية','Practical assessments'),'task'],views:[t('المشاهدات','Viewing activity'),'video'],timeline:[t('السجل الزمني','Timeline'),'time-five'],history:[t('المسارات السابقة','Previous paths'),'history']}
const kind={...status,new:t('تحديد المستوى','Placement'),begin:t('بدء الاختبار','Exam started'),submit:t('تسليم الاختبار','Exam submitted'),watch:t('إكمال الفيديو','Video completed'),evaluate:t('تقييم عملي','Assessment'),assign:t('ربط المسار','Assigned'),release:t('إغلاق الربط','Closed'),grant:t('محاولة إضافية','Extra attempt')}
const facts=arr=>'<dl class="tr-facts">'+arr.map(([k,v,id])=>'<div><dt>'+k+'</dt><dd'+(id?' id="'+e(id)+'"':'')+'>'+e(v||v===0?v:'—')+'</dd></div>').join('')+'</dl>'
const panel=(name,body)=>'<section class="card mb-3"><div class="card-body"><h2 class="h5">'+e(name)+'</h2>'+body+'</div></section>'
const result=v=>pill(v?t('ناجح','Passed'):t('غير مجتاز','Failed'),v?'success':'danger')
const recorded=a=>a?.recordedScore??a?.score
const avg=events=>events.length?Math.round(events.reduce((s,a)=>s+recorded(a),0)/events.length)+'%':'—'
const eventName=(x,a)=>[kind[a.kind]||kind[a.type]||a.type,...(['new','final'].includes(a.kind)?[]:[x.stages?.[a.s]?.name,...(a.kind==='quick'||a.type==='watch'?[x.stages?.[a.s]?.materials[a.m]?.name]:[])])].filter(Boolean).join(' · ')
function summary(x){
 const logs=x.events||[],post=[...new Map(logs.filter(a=>a.kind==='post'&&a.type==='submit').map(a=>[a.s,a])).values()]
 const tiles=[[t('المراحل المجتازة','Stages passed'),x.passed+' / '+(x.stageCount-x.start),'layer'],[t('المواد المجتازة','Materials passed'),x.completed+' / '+x.needed,'video'],[t('متوسط البعدي','Post-test average'),avg(post),'bar-chart-alt-2'],[t('فحوص مجتازة','Assessments passed'),x.requiredChecks===0?'—':logs.filter(a=>a.type==='evaluate'&&a.pass).length+' / '+(x.requiredChecks??(x.stageCount-x.start+1)),'task'],[t('الأيام المتبقية','Days remaining'),x.closed||x.phase==='done'?'—':Math.max(0,x.remaining),'calendar'],[t('محاولات غير ناجحة','Failed attempts'),logs.filter(a=>a.pass===false).length,'revision']]
 return '<div class="tr-kpis tr-small mb-3">'+tiles.map(([k,v,i])=>'<div class="card tr-stat">'+ic(i)+'<span><bdi>'+v+'</bdi>'+k+'</span></div>').join('')+'</div>'
}
function watchSummary(m){
 if(!m)return ''
 const duration=m.views?.duration
 return '<div class="mb-3 mt-2"><div class="d-flex justify-content-between gap-2 flex-wrap mb-2"><strong>'+t('نسبة مشاهدة الفيديو','Video progress')+' · '+pct(m.pct)+'</strong><bdi dir="ltr">'+dur(m.pos)+(duration?' / '+dur(duration):'')+'</bdi></div>'+bar(m.pct)+'<small class="d-block mt-2">'+t('آخر مشاهدة','Last viewed')+' · '+date(m.views?.last,true)+'</small></div>'
}
function overview(x){
 const stop=x.closed|| (x.phase==='done'?x.updated:Math.floor(Date.now()/1000))
 const intro=new DOMParser().parseFromString(x.intro||'','text/html').body.textContent
 const details=facts([[t('تاريخ الربط','Assigned'),date(x.assigned)],[t('بدء التعلّم','First activity'),date(x.started)],[t('المدة بالأيام التقويمية','Calendar days'),x.days],[t('موعد الإنجاز المعدّل','Adjusted deadline'),date(x.due)],[t('آخر نشاط','Last update'),date(x.updated,true)],[t('الإنجاز الفعلي','Completion'),x.phase==='done'?date(x.updated):'—'],[t('الوقت منذ الربط','Elapsed since assignment'),span(stop-x.assigned)],[t('انتظار المقيّم','Assessment wait'),span(x.waiting)],[t('المدة المحتسبة','Time excluding wait'),span(stop-x.assigned-x.waiting)],[t('مواد تم تجاوزها','Waived lessons'),x.waived]])
 const stage=x.stages[x.s],lesson=stage?.materials[x.m]
 const next=({watch:t('أكمل المشاهدة ثم قدّم الاختبار السريع','Finish the video, then take the quiz'),pre:t('أكمل الاختبار القبلي لفتح المواد','Take the pre-test to unlock materials'),new:t('قدّم اختبار تحديد المستوى','Take the placement test'),quick:t('اجتز اختبار المادة','Pass the material quiz'),post:t('اجتز الاختبار البعدي للتأهل للفحص','Pass the post-test to qualify for assessment'),pending:t('بانتظار المقيّم','Waiting for assessor'),final:t('بانتظار المقيّم','Waiting for assessor'),limit:t('راجع مدير النظام لمحاولة إضافية','Ask your administrator for another attempt')})[x.status]
 return '<div class="row g-3"><div class="col-xl-8">'+panel(x.path,'<div class="d-flex flex-wrap gap-2 mb-3">'+[['stages','layer'],['views','video'],['exams','list-check'],['checks','task']].map(([k,i])=>'<button type="button" class="btn btn-sm btn-label-primary" data-tab="'+k+'">'+ic(i)+tabs[k][0]+'</button>').join('')+'</div><p>'+e(intro)+'</p>'+details+schedule(x))+'</div><div class="col-xl-4">'+panel(t('الخطوة الحالية','Current step'),badge(x.status)+'<h3 class="h6 mt-3">'+e([x.stage,x.status==='watch'||x.status==='quick'?lesson?.name:''].filter(Boolean).join(' · '))+'</h3>'+(x.status==='watch'?watchSummary(lesson):'')+'<p>'+e(next)+'</p>'+x.stages.map((s,i)=>'<button class="tr-step" type="button" data-jump="'+i+'"><span>'+ (i+1)+' · '+e(s.name)+'</span>'+badge(s.status)+'</button>').join(''))+'</div></div>'
}
const examList=x=>x.events.filter(a=>a.type==='submit')
const disclosure=(title,body,attr='')=>'<details class="tr-detail" '+attr+'><summary>'+title+'</summary><div class="p-3">'+body+'</div></details>'
function stagesView(x){
 return x.stages.map((s,i)=>{
  const logs=examList(x).filter(a=>a.s===i),score=k=>pct(recorded(logs.filter(a=>a.kind===k).at(-1)))
  const end=s.ended||x.closed||Date.now()/1000,elapsed=s.started?end-s.started-s.waiting:null
  const factsList=[[labels.level,s.level],[t('الأيام المحددة','Target days'),s.days],[t('وقت الفتح','Unlocked'),date(s.started,true)],[t('المدة المحتسبة','Effective time'),span(elapsed)],[t('انتظار الفحص','Assessment wait'),span(s.waiting)],[t('موعد المرحلة','Stage due'),s.started?date(s.started+s.days*86400+s.waiting):'—'],[kind.pre,score('pre')],[kind.post,score('post')],[kind.pending,pct(x.events.filter(a=>a.s===i&&a.type==='evaluate'&&a.kind==='pending').at(-1)?.score)]]
  const lessons=s.materials.map((m,j)=>{const q=logs.filter(a=>a.kind==='quick'&&a.m===j);return [e(m.name),watchSummary(m),pct(recorded(q.at(-1))),q.length,badge(m.passed?'passed':s.status==='skipped'?'skipped':s.status==='current'&&j===x.m&&x.progressState!=='pre'?'current':'locked')]})
  return disclosure((i+1)+' · '+e(s.name)+' '+badge(s.status)+(elapsed>s.days*86400?pill(t('تجاوز المدة','Overdue'),'danger'):''),facts(factsList)+table([t('المادة','Lesson'),kind.watch,kind.quick,t('المحاولات','Attempts'),labels.status],lessons),'id="trStep'+i+'"'+(s.status==='current'?' open':''))
 }).join('')
}
function examsView(x){
 const exams=examList(x),attempts={}
 const improve=x.stages.map((s,i)=>{
  const n=k=>recorded(exams.filter(a=>a.kind===k&&a.s===i).at(-1)),pre=n('pre'),post=n('post')
  return [e(s.name),pct(pre)+(pre==null?'':bar(pre)),pct(post)+(post==null?'':bar(post)),pre==null||post==null?'—':pill((post>=pre?'+':'')+(post-pre)+t(' نقطة',' pts'),post>=pre?'success':'danger')]
 })
 return panel(t('أثر التدريب · آخر محاولة لكل مرحلة','Improvement · latest attempt per stage'),table([labels.stage,kind.pre,kind.post,t('الفرق','Difference')],improve))+(exams.map(a=>{
  const key=a.kind+'-'+a.s+'-'+a.m
  const attempt=attempts[key]=(attempts[key]||0)+1
  const summary=e(eventName(x,a))+' · '+t('المحاولة ','Attempt ')+attempt+' · '+pct(a.score)+' '+(a.kind==='new'||a.kind==='pre'?pill(t('تشخيصي','Diagnostic'),'info'):result(a.pass))
  const answers=(a.questions||[]).map((q,i)=>'<div class="tr-answer"><b>'+(i+1)+'. '+e(q.name)+'</b> · '+t('الوزن ','Weight ')+q.weight+'<ul>'+q.options.map((o,j)=>'<li>'+e(o.label)+' '+(o.correct?pill(t('الصحيحة','Correct'),'success'):'')+(j===q.choice?pill(t('اختيار الموظف','Selected'),o.correct?'primary':'danger'):'')+'</li>').join('')+'</ul></div>').join('')
  return disclosure(summary,facts([[t('العلامة المعتمدة','Recorded score'),pct(recorded(a))+' · '+(a.keepBest?t('الأعلى','Best'):t('الحالية','Current'))],[t('التسليم','Submitted'),date(a.at,true)],[t('المدة المحددة','Time limit'),dur(a.limit)],[t('الوقت المستغرق','Elapsed'),dur(a.duration)],[t('النجاح المطلوب','Pass mark'),a.threshold?pct(a.threshold):'—'],[t('الأسئلة','Questions'),a.count],[t('صحيح','Correct'),a.correct],[t('خاطئ أو متروك','Incorrect or omitted'),a.count-a.correct]])+(a.expired?pill(t('انتهى الوقت','Time expired'),'warning'):'')+answers)
 }).reverse().join('')||empty())
}
function checksView(x){
 const checks=x.events.filter(a=>a.type==='evaluate')
 const pending=['pending','final'].includes(x.status)?'<div class="alert alert-warning">'+kind[x.status]+' · '+timing.waiting+'</div>':''
 return pending+(checks.reverse().map(a=>disclosure(e(eventName(x,a))+' · '+pct(a.score)+' '+result(a.pass),
 facts([[t('المقيّم','Assessor'),a.by],[t('تاريخ الفحص','Date'),date(a.at,true)],[t('النجاح','Pass mark'),pct(a.threshold)],[t('الأخطاء الحرجة / المسموح','Critical errors / allowed'),a.errors+' / '+a.allowed]])+
 table([t('البند','Item'),t('الوزن','Weight'),t('حرج','Critical'),t('النتيجة','Result'),t('الملاحظة','Note')],a.checks.map(c=>[e(c.label),pct(c.weight),c.critical?t('نعم','Yes'):t('لا','No'),result(c.pass),e(c.note||'—')]))+'<p class="mt-3">'+e(a.note)+'</p>'+(a.evidence?'<a class="btn btn-label-primary btn-sm" href="/Modules/Academy/Training.ashx?evidence='+encodeURIComponent(a.evidence)+'">'+t('تنزيل إثبات الفحص','Download assessment evidence')+'</a>':''))).join('')||(pending?'':empty()))
}
function viewsView(x){
 return panel(t('سجل المشاهدات','Video activity'),table([t('المرحلة والمادة','Stage and material'),t('المدة','Duration'),t('المشاهدة','Progress'),t('آخر موضع','Last position'),t('أول تشغيل','First play'),t('آخر تشغيل','Last play'),t('الجلسات','Sessions'),t('الإعادات','Replays'),t('وقت التشغيل','Play time')],x.stages.flatMap((s,i)=>s.materials.map((m,j)=>{
  const last=x.events.find(a=>a.type==='watch'&&a.s===i&&a.m===j)
  const v=m.views
  return [e(s.name)+'<small>'+e(m.name)+'</small>',dur(v?.duration||(last?m.pos:null)),pct(m.pct)+bar(m.pct),dur(m.pos),date(v?.first,true),date(v?.last||last?.at,true),v?.sessions??'—',v?.replays??'—',span(v?.seconds)]
 })))+'<small>'+t('الشرطة تعني أن القياس غير مسجّل. تُحسب الجلسة عند بدء التشغيل أو استئنافه.','A dash indicates unavailable data. A play or resume starts a session.')+'</small>')
}
function timelineView(x){
 const field=(k,text,html)=>'<div><label class="form-label" for="tr'+k+'">'+text+'</label>'+html+'</div>'
 return panel(tabs.timeline[0],'<div class="tr-fields">'+field('Types',t('نوع الحركة','Event type'),'<select class="form-select" id="trTypes"></select>')+field('EventStage',t('المرحلة','Stage'),'<select class="form-select" id="trEventStage"></select>')+field('Since',t('من','From'),'<input type="date" class="form-control" id="trSince">')+field('Until',t('إلى','To'),'<input type="date" class="form-control" id="trUntil">')+'</div><ol class="tr-log" id="trLog"></ol>') 
}
function bindTimeline(x){
 const list=[{type:'assign',at:x.assigned},...x.events,...(x.closed?[{type:'release',at:x.closed}]:[])].reverse()
 select($('Types'),Object.fromEntries(list.map(a=>[a.type,kind[a.type]||a.type])),'')
 select($('EventStage'),Object.fromEntries(x.stages.map((s,i)=>[i,s.name])),'')
 function draw(){
  const rows=list.filter(a=>{
   const day=new Intl.DateTimeFormat('sv-SE',{timeZone:'Asia/Amman'}).format(new Date(a.at*1000))
   return (!$('Types').value||a.type===$('Types').value)&&(!$('EventStage').value||(String(a.s)===$('EventStage').value&&!['new','final'].includes(a.kind)))&&day>=$('Since').value&&(!$('Until').value||day<=$('Until').value)
  })
  $('Log').innerHTML=rows.map(a=>'<li><small>'+date(a.at,true)+'</small><b>'+e(kind[a.type]||a.type)+'</b> '+(a.kind||a.type==='watch'?e(eventName(x,a)):'')+' '+(a.score!=null?pill(pct(a.score),a.pass?'success':'danger'):'')+'</li>').join('')||'<li>—</li>'
 }
 window.jQuery($('Panel')).find('select,input').on('change',draw)
 draw()
}
function historyView(x){
 const rows=report.history.map(a=>[e(a.path)+' · '+a.rev,date(a.start),date(a.closed),pct(a.percent),badge(a.status),a.id===x.enrollment?pill(t('المعروض','Viewing')):link(url(employee,'overview',a.id),t('عرض','Open'),'show')])
 return panel(tabs.history[0],rows.length?table([labels.path,t('تاريخ الربط','Assigned'),t('انتهاء الربط','Closed'),t('الإنجاز','Progress'),labels.status,t('التفاصيل','Details')],rows):empty())
}
function switchTab(key,step){
 const x=report.person
 mode=Object.hasOwn(tabs,key)?key:'overview'
 if(!x.enrollment)mode='history'
 const tabEls=$('Tabs').querySelectorAll('button')
 for(const b of tabEls){b.classList.toggle('active',b.dataset.tab===mode);b.setAttribute('aria-selected',String(b.dataset.tab===mode));b.tabIndex=b.dataset.tab===mode?0:-1}
 $('Panel').setAttribute('aria-labelledby','trTab-'+mode)
 const u=new URL(location.href);u.searchParams.set('tab',mode);history.replaceState(null,'',u)
 $('Panel').innerHTML=({overview,stages:stagesView,exams:examsView,checks:checksView,views:viewsView,timeline:timelineView,history:historyView})[mode](x)
 if(mode==='timeline')bindTimeline(x)
 if(mode==='stages'&&step!=null){const det=$('Step'+step);det.open=true;det.querySelector('summary').focus()}
}
async function loadHire(id){
 const cell=$('Hire')
 if(!cell)return
 try{
  const res=await fetch('TrackingHire.ashx',{method:'POST',headers:{'X-Academy':root.dataset.token},body:new URLSearchParams({employee:id})})
  if(res.ok){
   const {hire}=await res.json()
   if(hire){cell.textContent=date(hire);return}
  }
 }catch{}
 cell.textContent=t('غير متاح','Unavailable')
}
async function profile(){
 notice(t('جارٍ تحميل الملف…','Loading profile…'))
 try{
  report=await api('profile',{employee,enrollment:query.get('enrollment')})
  notice()
  const x=report.person
  const actions=(report.manager?link(url(),t('متابعة الموظفين','Employee progress'),'list-ul'):link('../Employees/Academy.aspx',t('الأكاديمية التعليمية','Academy'),'book-reader'))+
   (x.closed?link(url(employee),t('الملف الحالي','Current profile'),'user'):'')+
   (report.admin&&!x.closed&&x.brandId&&x.active==='True'?link(adminUrl(x),t('إدارة الربط','Assignment'),'link'):'')+
   button('Print',t('طباعة / PDF','Print / PDF'),'printer','primary')
  header(actions)
  $('Print').onclick=()=>{const closed=Array.from($('Panel').querySelectorAll('details:not([open])'));closed.forEach(b=>b.open=true);window.addEventListener('afterprint',()=>closed.forEach(b=>b.open=false),{once:true});window.print()}
  const tr=x.enrollment,percent=tr?x.percent:0
  const info=[[labels.brand,x.brand],[labels.branch,x.branch],[labels.department,x.department],[t('حالة الموظف','Employee status'),x.userStatus],[labels.family,x.family],[labels.job,x.job],[labels.grade,x.grade],[t('استلام الوظيفة','Job start'),date(x.jobDate)]]
  if(report.admin||report.self)info.push([t('تاريخ بدء العمل','Hire date'),'…','trHire'])
  const learning=tr?[[labels.path,x.path+' · '+t('الإصدار ','Release ')+x.rev],[labels.level,x.level],[labels.stage,x.stage],[t('بداية التعلّم','Started'),date(x.started)]]:[]
  $('Profile').hidden=false
  $('Profile').innerHTML='<section class="card mb-3 tr-hero"><div class="card-body"><div class="tr-top">'+identity(x)+'<div class="tr-actions">'+(x.demo?pill(t('بيانات تجريبية','Demo data'),'info'):'')+(x.closed?pill(t('سجل سابق للقراءة فقط','Read-only history'),'warning'):'')+badge(x.status)+(tr?'<div class="tr-ring" style="--n:'+percent+'%"><bdi>'+pct(percent)+'</bdi></div>':'')+'</div></div>'+facts([...info,...learning])+'</div></section>'+
   (tr?summary(x):'<div class="alert alert-info">'+t('لا يوجد مسار مرتبط حاليًا','No current assignment')+'</div>')+
   '<div class="nav nav-pills mb-3 tr-tabs" role="tablist" id="trTabs" aria-label="'+title+'">'+Object.entries(tabs).filter(([k])=>tr||k==='history').map(([k,[label,icon]])=>'<button type="button" role="tab" aria-controls="trPanel" id="trTab-'+k+'" class="nav-link" data-tab="'+k+'">'+ic(icon)+label+'</button>').join('')+'</div><div id="trPanel" role="tabpanel" tabindex="0"></div>'
  if(report.admin||report.self)loadHire(x.employee)
  $('Profile').onclick=ev=>{const b=ev.target.closest('[data-tab],[data-jump]');if(b)switchTab(b.dataset.tab||'stages',b.dataset.jump)}
  $('Tabs').onkeydown=ev=>{
   const list=Array.from($('Tabs').querySelectorAll('button')),i=list.indexOf(ev.target)
   if(!['ArrowLeft','ArrowRight','Home','End'].includes(ev.key))return
   ev.preventDefault()
   const next=ev.key==='Home'?0:ev.key==='End'?list.length-1:(i+((ev.key==='ArrowRight')===en?1:-1)+list.length)%list.length
   list[next].focus();list[next].click()
  }
  switchTab(query.get('tab'))
 }catch(err){notice(err.message,true)}
}
$('Notice').onclick=ev=>{if(ev.target.closest('#trRetry'))employee?profile():loadList()}
if(employee)profile()
else{window.addEventListener('pagehide',saveState);listing()}
})()
