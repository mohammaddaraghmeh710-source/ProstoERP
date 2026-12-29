(() => {
'use strict'
const root=document.getElementById('academyDemo'), main=root.querySelector('#demoScreen')
const $=id=>root.querySelector('#'+id)
const api='/Modules/Academy/Training.ashx'
const esc=v=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]))
const media=(id,extra='')=>api+'?asset='+encodeURIComponent(id)+extra
const fallback='/Modules/Employees/academy-feature.svg'
function description(html,plain=false){
 const template=document.createElement('template')
 template.innerHTML=html||''
 const walk=node=>{
  if(node.nodeType===3)return esc(node.data)
  const children=Array.from(node.childNodes,walk).join('')
  const tag=node.nodeName.toLowerCase()
  return !plain&&/^(p|b|strong|em|i|u|ol|ul|li|br|h[2-5]|blockquote)$/.test(tag)?'<'+tag+'>'+children+'</'+tag+'>':children+' '
 }
 return walk(template.content)
}
let archiveId='',category='all',previewId='',searchTerm='',returnFocus=''
const courseMedia=(id,extra='')=>media(id,(archiveId?'&archive='+encodeURIComponent(archiveId):'')+extra)
const introMedia=id=>courseMedia(id,previewId?'&preview='+encodeURIComponent(previewId):'')
let state={},path,stages=[],levels=[],pathName,catalog=[],id,version,offset=0
let lessonStage=0, lessonNo=0,showIntro=false,returnPage='stage',screen='',timer,question=0,busy=false
const clock=()=>Math.floor(Date.now()/1000)+offset
const sid=(i,j)=>i+'-'+j
async function request(op,params={}){
 const res=await fetch(api,{method:'POST',headers:{'X-Academy':root.dataset.token},body:new URLSearchParams({data:JSON.stringify({op,id,version,...params})})})
 if(!res.headers.get('Content-Type')?.includes('application/json'))throw Error('انتهت الجلسة. أعد تحميل الصفحة.')
 const body=await res.json()
 if(!res.ok)throw Error(body.error||'تعذّر إتمام الطلب.')
 offset=body.clock-Math.floor(Date.now()/1000)
 return body.result
}
function hydrate(item){
 item.name=esc(item.name)
 item.intro=description(item.intro)
 for(const key of ['goals','outcomes'])item[key]=(item[key]||[]).map(esc)
}
function setCourse(course){
 path=course;hydrate(path);pathName=path.name
 stages=path.stages;levels=path.levels.map(x=>esc(x.name))
 for(const stage of stages){hydrate(stage);stage.items=stage.materials.map(m=>esc(m.name))}
}
async function openCompleted(index){
 const item=catalog[index]
 if(!item?.archive)return
 screen='exploring'
 main.innerHTML='<p class="p-4" role="status">جارٍ تحميل المسار المكتمل…</p>'
 const result=await request('completed',{archive:item.archive})
 archiveId=item.archive
 previewId=''
 id=version=undefined
 state=result.state
 setCourse(result.path)
 render('home')
}
async function explore(index){
 const item=catalog[index]
 if(!item||item.assigned||item.archive)return
 screen='exploring'
 main.innerHTML='<p class="p-4" role="status">جارٍ تحميل تفاصيل المسار…</p>'
 const course=await request('explore',{path:item.id})
 previewId=item.id
 id=version=undefined
 state={level:null,s:0,m:0,passed:[],pct:{}}
 setCourse(course)
 render('home')
}
async function update(op,params){
 const r=await request(op,params)
 version=r.version
 if(op==='answer'&&r.accepted){
  state.exam.a[params.index]=params.choice
  return
 }
 id=r.id;state=r.state;state.practical=r.practical
 if(r.path){archiveId=previewId='';setCourse(r.path)}
}
function fail(e){
 clearInterval(timer)
 const catalogError=archiveId||previewId||screen==='exploring'||screen==='directory'||!screen
 screen='error'
 main.innerHTML='<div role="alert" class="card pad flow mt-4"><p>'+esc(e.message)+'</p>'+(catalogError?'':button('refresh','تحديث بيانات المسار','refresh'))+button('directory','كل المسارات','','label-secondary')+'</div>'
 main.focus()
}
async function guard(action){
 if(busy)return
 busy=true
 main.setAttribute('aria-busy','true')
 try{await action()}catch(e){fail(e)}finally{busy=false;main.removeAttribute('aria-busy')}
}
const icon=n=>'<i aria-hidden="true" class="bx bx-'+n+'"></i>'
const button=(a,label,i='',style='primary')=>'<button type="button" data-act="'+a+'" class="btn btn-'+style+'">'+(i?icon(i):'')+label+'</button>'
const tag=(label,c='')=>'<span class="tag '+c+'">'+label+'</span>'
function learningInfo(item){
 const scope=item===path?'المسار':'المرحلة'
 const group=(title,items,symbol,style)=>`<div class="infoGroup ${style}"><h2 class="line"><span class="infoIcon">${icon(symbol)}</span>${title}</h2>
 <ul>${items.map(t=>'<li>'+t+'</li>').join('')}</ul></div>`
 return group('أهداف '+scope,item.goals,'target-lock','goals')+'<hr>'+group('النتائج المتوقعة من '+scope,item.outcomes,'award','outcomes')
}
const bar=n=>'<div class="progress" role="progressbar" aria-label="نسبة الإنجاز" aria-valuenow="'+n+'" aria-valuemin="0" aria-valuemax="100"><div class="progress-bar" style="width:'+n+'%"></div></div>'
const done=()=>state.phase==='done'
const placed=()=>state.level!==null
const skipped=i=>placed()&&i<state.start
const unlocked=i=>placed()&&i<=state.s
const reviewed=(i,j)=>!skipped(i)&&(accessible(i,j)||done())&&(i<state.s||(stages[i].freeOrder?state.finishedLessons?.includes(sid(i,j)):j<state.m)||['post','pending','final','done'].includes(state.phase))
const started=()=>state.phase!=='new'||state.exam
const showResult=()=>state.feedback&&!(state.phase==='watch'&&pct(state.s,state.m)>0)
const countText=(n,one,two,many,single=one)=>n===1?one:n===2?two:n+' '+(n%100>=3&&n%100<=10?many:single)
const daysText=n=>countText(n,'يوم تقويمي','يومان تقويميان','أيام تقويمية','يومًا تقويميًا')
const materialsText=n=>countText(n,'مادة واحدة','مادتان','مواد','مادة')
const stagesText=n=>countText(n,'مرحلة واحدة','مرحلتان','مراحل','مرحلة')
const cta=()=>state.exam?'متابعة الاختبار':showResult()?'عرض النتيجة':({new:'ابدأ التعلّم',pre:'ابدأ الاختبار القبلي',watch:pct(state.s,state.m)?'متابعة المشاهدة':'شاهد المادة',quick:'ابدأ الاختبار السريع',post:'ابدأ الاختبار البعدي',pending:'تفاصيل الفحص العملي',final:'تفاصيل الفحص النهائي',done:'عرض نتيجة المسار'}[state.phase])
function poster(item,label){
 const img='<img class="train-art" src="'+(item.image?introMedia(item.image):fallback)+'" alt="">'
 if(!item.video)return item.image?'<div class="poster">'+img+'</div>':''
 return '<button type="button" class="poster" data-act="intro" aria-label="تشغيل '+label+'">'+img+'<span class="play">'+icon('play')+'</span><span class="caption"><strong>'+label+'</strong></span></button>'
}
const pct=(i,j)=>state.pct[sid(i,j)]||0
const attemptsLeft=()=>state.policy?.remaining||0
const phaseTitle=(phase=state.phase)=>({new:'تحديد المستوى',pre:'اختبار المرحلة القبلي',watch:'مشاهدة المادة',quick:'الاختبار السريع',post:'اختبار المرحلة البعدي',pending:'الفحص العملي',final:'الفحص العملي النهائي',done:'اكتمل المسار'}[phase])
function directory(){
 const linked=catalog.some(x=>x.assigned)
 const heading='<div class="between directory-heading"><div><h1>المسارات التعليمية</h1><a href="/Modules/Academy/Tracking.aspx?employee=me" class="d-inline-flex align-items-center gap-1 mb-2"><i class="bx bx-book-reader"></i> الملف التعليمي</a><p>استكشف المسارات ومقدّماتها، وتابع التعلّم في مسارك الحالي.</p></div>'+
 '<label class="line catalog-search">'+icon('search')+'<input class="form-control" id="findCourse" type="search" aria-label="البحث عن مسار" placeholder="ابحث باسم المسار"></label></div>'
 if(!catalog.length)return heading+'<section class="card pad exam text-center flow"><div>'+icon('book-open')+'</div><h2>لا توجد مسارات منشورة حاليًا</h2><p>ستظهر هنا المسارات عند نشرها لعلامتك التجارية.</p>'+button('directory','تحديث','refresh','label-primary')+'</section>'
 const filters='<div class="courseFilters" role="group" aria-label="تصفية المسارات">'+
 [['all','الكل'],['current','مساري الحالي'],['completed','مساراتي المكتملة'],['explore','للاستكشاف']].map(([key,title])=>
 '<button type="button" data-act="filter:'+key+'" aria-pressed="'+(category===key)+'">'+title+'</button>').join('')+'</div>'
 return heading+filters+(linked?'':'<div class="note mb-3">يمكنك استكشاف جميع المسارات. يحدّد لك مدير النظام مسارك لبدء التعلّم.</div>')+
 '<section class="courseGrid" aria-label="مسارات العلامة التجارية">'+catalog.map((x,index)=>{
 const status=x.phase==='done'?'مكتمل':x.phase==='new'?'متاح لك':'قيد التعلّم'
 const src=x.image?media(x.image,x.archive?'&archive='+encodeURIComponent(x.archive):'&cover='+encodeURIComponent(x.id)):fallback
 return '<article data-name="'+esc(x.name+' '+x.en)+'" class="card course '+(x.archive?'archived':x.assigned?'assigned':'explorable')+'">'+
 '<div class="cover"><img class="train-art" loading="lazy" alt="" src="'+src+'"><span class="courseFlag">'+icon(x.archive?'history':x.assigned?'check-circle':'show')+(x.archive?'مكتمل · إصدار '+x.revision:x.assigned?'مسارك الحالي':'للاستكشاف فقط')+'</span></div>'+
 '<div class="courseText"><div class="between"><h2>'+esc(x.name)+'</h2>'+(x.assigned?tag(status,'green'):'')+'</div>'+
 '<p class="training-brief">'+description(x.intro,true)+'</p><div class="facts"><span class="fact">'+icon('layer')+stagesText(x.n)+'</span><span class="fact">'+icon('video')+materialsText(x.m)+'</span><span class="fact">'+icon('time-five')+daysText(x.days)+'</span></div>'+
 (x.archive?button('completed:'+index,'مراجعة المسار','history','label-primary'):x.assigned?button('refresh',x.phase==='done'?'مراجعة المسار':x.phase==='new'?'الدخول إلى المسار':'متابعة المسار','left-arrow-alt'):button('explore:'+index,'استكشف المسار','show','label-primary'))+'</div></article>'
 }).join('')+'</section><div id="noMatch" class="card pad text-center" hidden role="status">لا توجد مسارات تطابق اختيارك.</div>'
}
const accessible=(i,j)=>!!stages[i]?.materials[j]?.available
function crumb(title){
 const label=archiveId?'مراجعة المسار المكتمل':previewId?'استكشاف المسار':'مساري التعليمي'
 return '<nav class="line crumb" aria-label="مسار التنقل"><a href="#directory" data-act="directory">الأكاديمية التعليمية</a>'+icon('chevron-left')+(title?'<a href="#home" data-act="home">'+label+'</a>'+icon('chevron-left')+'<strong>'+title+'</strong>':'<strong>'+label+'</strong>')+'</nav>'
}
function progression(actions=''){
 const n=stages.reduce((t,x,i)=>t+(i>=state.start?x.items.length:0),0)
 const count=stages.reduce((t,x,i)=>t+x.items.filter((_,j)=>reviewed(i,j)).length,0)
 const ratio=Math.round(100*count/n)
 return '<div class="card pad"><div class="between"><h2>إنجاز المواد المطلوبة</h2><b>'+ratio+'%</b></div>'+bar(ratio)+
 '<div class="between muted"><span>المواد المجتازة · '+count+' من '+n+'</span><span>المراحل المجتازة · '+state.passed.length+'</span></div>'+
 (state.start?'<small>المراحل المتاحة للمراجعة بتحديد المستوى · '+state.start+'.</small>':'')+actions+'</div>'
}
function stageList(){
 return '<section class="card"><div class="between cardtitle"><h2>مراحل المسار</h2>'+tag(stagesText(path.n)+' · '+materialsText(path.m),'gray')+'</div>'+
 stages.map((x,i)=>{
 const open=unlocked(i),past=state.passed.includes(i),current=open&&i===state.s&&!past,skip=skipped(i)
 const status=previewId?tag(icon('show')+'للاستكشاف','gray'):skip?tag(icon('show')+'متاح للمراجعة'):past?tag(icon('check-circle')+'مجتاز'):current?tag(state.phase==='pending'?icon('time-five')+'بانتظار الفحص':icon('play-circle')+'المرحلة الحالية'):tag(icon('lock-alt')+'مقفلة')
 return `<details class="stage ${current?'now':past?'done':open||previewId?'review':'locked'}" ${current||(!placed()&&!i)?'open':''}>
 <summary class="line"><span class="square">${past?icon('check'):i+1}</span>
 <span class="grow"><strong>${x.name}</strong><small>${levels[x.level]} · ${materialsText(x.items.length)} · ${daysText(x.days)}</small></span>${status}${icon('chevron-down')}</summary>
 <div class="lessons"><div class="muted pt-2 training-description">${x.intro}</div>
 ${x.items.map((t,j)=>{const can=accessible(i,j),ok=reviewed(i,j)
 if(previewId)return '<div class="lesson">'+icon('lock-alt')+'<span class="grow">'+t+'</span><small>مقفلة</small></div>'
 return `<button type="button" class="lesson ${can?'active':''}" data-act="lesson:${i}:${j}" ${can?'':'disabled'}>${icon(ok?'check-circle':can?'play-circle':'lock-alt')}<span class="grow">${t}</span><small>${ok?'مجتاز':can?pct(i,j)+'%':'مقفلة'}</small></button>`}).join('')}
 ${open||previewId?'':'<small>'+(!placed()?path.noPlacement?'تتحدد مرحلة البداية عند بدء التعلّم.':'تتحدد مرحلة البداية بعد الاختبار.':'تُفتح بعد اجتياز متطلبات المرحلة السابقة.')+'</small>'}
 <div class="stageDetailsAction">${button('stage:'+i,'تفاصيل المرحلة','layer','stage-details')}</div>
 </div></details>`
 }).join('')+'</section>'
}
root.addEventListener('keydown',e=>{
 if(e.key==='Enter'&&e.target.id==='findCourse')e.preventDefault()
})
root.addEventListener('input',e=>{
 if(e.target.id!=='findCourse')return
 searchTerm=e.target.value
 filterCatalog()
})
function matchesCategory(x){
 return category==='all'||(category==='current'&&x.assigned)||(category==='completed'&&x.phase==='done')||(category==='explore'&&!x.assigned&&!x.archive)
}
function filterCatalog(){
 root.querySelectorAll('.courseFilters button').forEach(b=>b.setAttribute('aria-pressed',b.dataset.act==='filter:'+category))
 const norm=t=>t.trim().toLowerCase().replace(/[إأآ]/g,'ا').replace(/[\u064B-\u065F]/g,'')
 let found=0
 root.querySelectorAll('.course').forEach((row,index)=>{
  row.hidden=!matchesCategory(catalog[index])||!norm(row.dataset.name).includes(norm(searchTerm))
  if(!row.hidden)found++
 })
 $('noMatch').hidden=found>0
}

function home(){
 if(!path)return crumb()+'<section class="card pad text-center flow"><div><span class="square">'+icon('book-open')+'</span></div><h1>لم يُحدّد لك مسار بعد</h1><p>سيظهر مسارك هنا بعد ربطه من مدير النظام.</p></section>'
 const current=stages[state.s]
 const exploreNote='<div class="note">شاهد الفيديوهات التعريفية واستكشف المراحل. تُفتح مواد هذا المسار واختباراته عند ربطه بك.</div>'
 return crumb()+`<section class="card hero"><div>
 ${previewId?tag(icon('show')+'للاستكشاف فقط'):tag(icon('book-open')+(done()?'مكتمل':started()?'قيد التعلّم':'مسارك التعليمي'),done()?'green':'')}
 <h1>${pathName}</h1>
 <div class="training-description">${path.intro}</div>
 <div class="facts"><span class="fact">${icon('layer')}${countText(levels.length,'مستوى واحد','مستويان','مستويات','مستوى')}</span><span class="fact">${icon('list-ul')}${stagesText(stages.length)}</span><span class="fact">${icon('time-five')}${daysText(path.days)}</span></div>
 ${placed()&&!done()?'<div class="mb-3"><small>خطوتك الحالية</small><h3>'+phaseTitle()+(state.phase==='final'?'':' · '+(state.phase==='watch'?current.items[state.m]:current.name))+'</h3></div>':''}
 ${previewId?exploreNote:archiveId?'<div class="note">يمكنك مراجعة فيديوهات هذا الإصدار ومرفقاته من دون إعادة الاختبارات.</div>':`<div class="actions">${button('resume',cta(),'left-arrow-alt')}${placed()?button('stage:'+state.s,'تفاصيل المرحلة','layer','label-secondary'):path.noPlacement?'<small>ابدأ من المستوى المحدّد لك.</small>':'<small>ابدأ باختبار قصير لتحديد مستواك</small>'}</div>`}
 </div>${poster(path,'تعرّف على المسار')}</section>
 <div class="cols">${stageList()}<aside class="flow">${placed()?progression():''}
 <section class="card pad">${learningInfo(path)}</section>
 ${archiveId?'':'<div class="note">شاهد كل مادة بالكامل. تظهر الاختبارات والفحوص المطلوبة حسب إعدادات المرحلة.</div>'}
 </aside></div>`
}
function stagePage(i){
 const x=stages[i],locked=!unlocked(i),active=!locked&&i===state.s&&!state.passed.includes(i)
 return crumb(x.name)+`<section class="card hero ${!x.video&&!x.image?'no-art':''}"><div>${tag('المرحلة '+(i+1)+' · '+levels[x.level])}<h1>${x.name}</h1><div class="training-description">${x.intro}</div>
 <div class="facts"><span class="fact">${icon('time-five')}${daysText(x.days)}</span><span class="fact">${icon('video')}${materialsText(x.items.length)}</span></div>
 ${locked?tag(icon('show')+'للاستكشاف فقط','gray'):active?button('resume',cta(),'left-arrow-alt'):tag(skipped(i)?'تجاوزتها بتحديد المستوى · للمراجعة':'اجتزت المرحلة','green')}</div>${poster(x,'تعرّف على المرحلة')}</section>
 <div class="cols"><section class="card pad"><h2>المواد التعليمية</h2>
 ${x.items.map((t,j)=>`<div class="lesson"><span class="square">${icon(accessible(i,j)?'play-circle':'lock-alt')}</span><div class="grow"><strong>${t}</strong>
 <small class="d-block">${reviewed(i,j)?'مجتاز':accessible(i,j)?'المشاهدة '+pct(i,j)+'%':'مقفلة'}</small>${accessible(i,j)?bar(pct(i,j)):''}</div>
 ${accessible(i,j)?button('lesson:'+i+':'+j,pct(i,j)===100?'مراجعة':pct(i,j)?'متابعة':'مشاهدة','','label-primary'):''}</div>`).join('')}
 <div class="note mt-3">${archiveId?'هذه المرحلة متاحة للمراجعة فقط.':previewId?'المواد التعليمية والاختبارات متاحة عند ربطك بهذا المسار.':locked?'تُفتح المواد عند الوصول إلى هذه المرحلة.':x.freeOrder?'اختر ترتيب المواد وأكمل مشاهدة كل فيديو بالكامل.':'أكمل مشاهدة الفيديو ثم اتبع متطلبات المادة للمتابعة.'}</div>
 <div class="actions mt-3">${button('home','العودة إلى المسار','arrow-back','label-secondary')}</div></section>
 <aside class="card pad">${learningInfo(x)}</aside></div>`
}
function resultPage(){
 const f=state.feedback
 const label=f.expired&&!f.pass?'انتهى وقت الاختبار':f.kind==='new'?'مستواك '+levels[state.level]:f.kind==='pre'?'اكتمل الاختبار القبلي':f.pass?'اجتزت الاختبار':'لم تجتز الاختبار'
 const message=!f.pass&&f.optionalExam?'يمكنك تجاوز هذا الاختبار أو إعادة المحاولة حسب المتاح.':!f.pass?(attemptsLeft()?'راجع المادة وحاول مرة أخرى. المحاولات المتبقية '+attemptsLeft():'استنفدت المحاولات المتاحة. تواصل مع مسؤول التدريب.'):
 f.kind==='new'?'ستبدأ بمرحلة «'+stages[state.s].name+'».'+(state.start?' المراحل السابقة مفتوحة للمراجعة.':''):
 state.phase==='watch'?'المادة المتاحة الآن «'+stages[state.s].items[state.m]+'».':state.phase==='post'?'أنهيت مواد المرحلة. يمكنك الآن تقديم الاختبار البعدي.':done()?'أتممت المسار بنجاح.':state.phase==='pre'?'المرحلة التالية متاحة.':'أنت مؤهل للفحص العملي. تظهر النتيجة بعد تسجيلها من المقيّم.'
 return crumb('النتيجة')+`<div class="card pad exam flow text-center"><h2>نتيجة ${phaseTitle(f.kind)}</h2>
 <div class="score" style="--pct:${f.score}%;--tone:${f.pass?'#28a87d':'#dc653c'}"><strong>${f.score}%</strong></div>
  ${f.keepBest?'<p>أعلى علامة مسجّلة لهذا الاختبار '+f.recordedScore+'% · تُحدَّد نتيجة الاجتياز لكل محاولة على حدة.</p>':''}
 <h1>${label}</h1><p>${message}</p>
 ${f.review.length?'<details><summary>مراجعة الإجابات</summary>'+f.review.map(x=>'<p class="py-2">'+esc(x.question)+' · <strong>'+esc(x.answer)+'</strong><br>'+esc(x.explanation)+'</p>').join('')+'</details>':''}
 <div class="actions justify-content-center">${f.pass||f.optionalExam||attemptsLeft()?button('proceed',!f.pass?(f.optionalExam?'خيارات المتابعة':'إعادة المحاولة'):f.kind==='new'?'عرض مرحلة البداية':phaseTitle(),'left-arrow-alt'):''}
 ${button('dismiss','العودة للمسار','','label-secondary')}</div></div>`
}
function videoPage(){
 const i=lessonStage,j=lessonNo,x=stages[i],info=showIntro&&returnPage==='home'?path:x
 const lesson=showIntro?info:{...x.materials[j],name:x.items[j]}
 const files=lesson.files||[]
 const actions='<div class="videoActions"><div id="afterVideo" aria-live="polite"></div>'+button(returnPage,'رجوع إلى '+(returnPage==='home'?'المسار':'المرحلة'),'arrow-back','label-secondary')+'</div>'
 return crumb(showIntro?'الفيديو التعريفي':lesson.name)+'<div class="cols"><section class="card pad flow"><h1>'+(showIntro?'تعرّف على ':'')+lesson.name+'</h1>'+
 (lesson.summary?'<p>'+esc(lesson.summary)+'</p>':'')+'<video id="movie" '+(lesson.image&&!showIntro?'poster="'+courseMedia(lesson.image)+'" ':'')+'controls playsinline preload="metadata" aria-label="'+lesson.name+'" src="'+(showIntro?introMedia(lesson.video):courseMedia(lesson.video))+'"></video>'+
 '<small id="watchInfo" role="status"></small>'+
 (files.length?'<h3 class="line">'+icon('paperclip')+'مرفقات المادة</h3>'+files.map(f=>'<a class="line link attachment" download href="'+courseMedia(f.id,'&download=1')+'">'+icon('file')+'<bdi class="grow">'+esc(f.name)+'</bdi><span class="line">'+icon('download')+'تنزيل</span></a>').join(''):'')+
 '</section><aside class="flow"><section class="card pad"><div class="contextLabel">'+icon(info===path?'book-open':'layer')+(info===path?'المسار':'المرحلة')+' · '+info.name+'</div>'+
 learningInfo(info)+(showIntro?actions:'')+'</section>'+(showIntro?'':progression(actions))+'</aside></div>'
}
let flushVideo
function connectVideo(){
 const v=$('movie'),info=$('watchInfo'),next=$('afterVideo')
 v.onerror=()=>{info.textContent='تعذّر تشغيل الفيديو. أعد تحميل الصفحة أو راجع مسؤول الأكاديمية.'}
 if(showIntro)return
 const material=stages[lessonStage].materials[lessonNo]
 if(material.allowSpeed)v.onratechange=()=>{if(v.playbackRate>2)v.playbackRate=2}
 else{
  v.controlsList?.add('noplaybackrate')
  v.onratechange=()=>{if(v.playbackRate!==1)v.playbackRate=1}
 }
 let lastPosition=0,restoring=null
 v.addEventListener('seeking',()=>{
  if(restoring!==null&&Math.abs(v.currentTime-restoring)<.05)return
  if(v.currentTime>lastPosition+.01)v.currentTime=lastPosition
 })
 v.addEventListener('seeked',()=>{restoring=null;lastPosition=v.currentTime})
 v.addEventListener('timeupdate',()=>{if(!v.seeking)lastPosition=v.currentTime})
 if(archiveId)return
 const s=lessonStage,m=lessonNo
 function after(){
   if(pct(s,m)===100&&(s!==state.s||m!==state.m||state.phase!=='quick'))next.innerHTML='<div class="note">اكتملت المشاهدة.</div>'+button('resume',cta(),'left-arrow-alt')
   else if(state.phase==='quick'&&s===state.s&&m===state.m)next.innerHTML='<div class="note">اكتملت المشاهدة. يمكنك الآن تقديم الاختبار السريع.</div>'+button('resume','الاختبار السريع','edit')
 }
 after()
 if(state.phase!=='watch'||s!==state.s||m!==state.m){
  // Reviews do not change the current stage, deadline or assessment version.
  let last=0,queue=Promise.resolve()
  const record=start=>{
   if(!start&&!last)return queue
   const now=performance.now(),seconds=start?0:Math.min(30,(now-last)/1000)
   last=v.paused?0:now
   queue=queue.then(()=>request('review',{s,m,start,seconds})).catch(()=>{info.textContent='تعذّر حفظ نشاط المراجعة.'})
   return queue
  }
  v.onplay=()=>record(true)
  v.onpause=()=>record(false)
  timer=setInterval(()=>{if(!v.paused)record(false)},15000)
  flushVideo=async()=>{v.pause();await record(false);return true}
  return
 }
 let frontier=state.pos[sid(s,m)]||0,queue=Promise.resolve(),leaving=false,failed=false
 function display(){
  const time=n=>Math.floor(n/60)+':'+String(Math.floor(n%60)).padStart(2,'0')
  const watched=pct(s,m)
  const times=Number.isFinite(v.duration)?'<bdi dir="ltr">'+time(state.pos[sid(s,m)]||0)+' / '+time(v.duration)+'</bdi>':''
  info.innerHTML='<span class="between my-2"><strong>المشاهدة المحفوظة · '+watched+'%</strong>'+times+'</span>'+bar(watched)+'<span class="d-block mt-2">'+(watched===100?'اكتملت المشاهدة.':'شاهد الفيديو كاملًا للمتابعة. التقديم للأمام غير متاح.')+'</span>'
 }
 display()
 const resume=()=>{display();if(frontier>0&&frontier<v.duration){restoring=frontier;v.currentTime=frontier}}
 if(v.readyState)resume()
 else v.addEventListener('loadedmetadata',resume,{once:true})
 function send(starting=false,finished=false){
  const seconds=v.currentTime
  queue=queue.then(async()=>{
   if(state.phase!=='watch'||s!==state.s||m!==state.m||failed)return
   await update('watch',{s,m,seconds,starting,finished})
   if(finished&&state.phase==='watch'&&s===state.s&&m===state.m&&seconds-(state.pos[sid(s,m)]||0)<=1.1){
    await new Promise(resolve=>setTimeout(resolve,1100))
    if(state.phase==='watch'&&s===state.s&&m===state.m)await update('watch',{s,m,seconds,starting:false,finished:true})
   }
   if(leaving)return
   display()
   after()
   if(finished&&state.phase==='watch'&&s===state.s&&m===state.m){
    frontier=state.pos[sid(s,m)]||0
    v.currentTime=frontier
    info.textContent='أكمل المشاهدة من آخر موضع محفوظ لفتح الاختبار.'
   }
  }).catch(e=>{failed=true;v.pause();fail(e)})
  return queue
 }
 
 v.ontimeupdate=()=>{if(!v.seeking)frontier=Math.max(frontier,v.currentTime)}
 v.onplay=()=>send(true)
 v.onpause=()=>{if(!v.ended&&!leaving)send()}
 v.onended=()=>send(false,true)
 timer=setInterval(()=>{if(!v.paused&&!v.seeking)send()},5000)
 flushVideo=async()=>{
  leaving=true
  clearInterval(timer)
  v.pause()
  await send(false,v.ended)
  return !failed
 }
}
function examIntro(){
 const p=state.policy,wait=Math.max(0,p.retry-clock())
 const text=state.phase==='new'?'تُسحب الأسئلة من المراحل لتحديد نقطة البداية. المراحل السابقة متاحة للمراجعة.':
 state.phase==='pre'?'اختبار قبلي لقياس معرفتك بالمرحلة. لا يتطلب علامة نجاح.':p.noBack?'لا يمكن الرجوع للأسئلة السابقة.':'اختر إجابة واحدة لكل سؤال. يمكنك مراجعة الإجابات قبل التسليم.'
 return crumb(phaseTitle())+'<section class="card pad exam flow"><div class="line"><span class="square">'+icon('edit')+'</span><h1>'+phaseTitle()+'</h1></div><p>'+text+'</p>'+
 (state.phase==='new'?'<div class="facts">'+path.levels.map(l=>tag(esc(l.name)+' · '+l.min+' – '+l.max+'%')).join('')+'</div>':'')+
 '<div class="note">عدد الأسئلة '+p.count+' · '+(p.pass?'علامة النجاح '+p.pass+'% · ':'')+'المحاولات المتبقية '+p.remaining+(p.minutes?' · المدة '+p.minutes+' دقيقة':'')+'</div>'+
 (!p.remaining?'<p>استنفدت المحاولات. تواصل مع مدير النظام لمراجعة طلب محاولة إضافية.</p>':wait?'<p>يمكنك إعادة المحاولة بعد '+Math.ceil(wait/60)+' دقيقة.</p>':'')+
 '<div class="actions">'+(p.optionalExam?button('skip','تجاوز الاختبار الاختياري','skip-next','label-secondary'):'')+(p.remaining&&!wait?button('begin','ابدأ الاختبار','left-arrow-alt'):button('refresh','تحديث','refresh'))+button('home','العودة للمسار','','label-secondary')+'</div></section>'
}
function examPage(){
 const e=state.exam,item=e.items[question],last=question===e.items.length-1
 return crumb(phaseTitle())+'<section class="card pad exam flow"><div class="between"><h2>'+phaseTitle()+'</h2>'+tag('السؤال '+(question+1)+' من '+e.items.length)+'<bdi id="timeLeft" role="timer"></bdi></div>'+
 bar(Math.round(100*(question+1)/e.items.length))+'<fieldset><legend class="h4">'+esc(item.q)+'</legend>'+
 (item.image?'<img class="question-image" src="'+media(item.image)+'" alt="صورة السؤال">':'')+
 item.choices.map((c,i)=>'<label class="answer"><input type="radio" name="academyChoice" value="'+i+'" '+(e.a[question]===i?'checked':'')+'><span>'+esc(c)+(item.pictures?.[i]?'<img class="question-image" alt="" src="'+media(item.pictures[i])+'">':'')+'</span></label>').join('')+
 '</fieldset><div class="between">'+button(question&&!state.policy?.noBack?'prev':'home',question&&!state.policy?.noBack?'السابق':'العودة للمسار','','label-secondary')+
 '<button type="button" id="next" class="btn btn-primary" data-act="next" '+(!(e.a[question]>=0)?'disabled':'')+'>'+(last?'تسليم الإجابات':'السؤال التالي')+icon('left-arrow-alt')+'</button></div></section>'
}
function examTimer(){
 const deadline=state.exam?.deadline
 if(!deadline)return
 function tick(){
  const seconds=Math.max(0,deadline-clock())
  $('timeLeft').textContent=Math.floor(seconds/60)+':'+String(seconds%60).padStart(2,'0')
  if(!seconds&&!busy)guard(async()=>{await update('load');render(state.exam?'exam':'result')})
 }
 timer=setInterval(tick,1000);tick()
}
function practical(){
 const p=state.practical,final=p.final
 return crumb(phaseTitle())+'<section class="card pad exam flow"><div class="between"><h1>'+phaseTitle()+'</h1>'+tag('بانتظار المقيّم','amber')+'</div>'+
 '<p>'+(final?'يشمل الفحص النهائي مهارات كل المراحل بما فيها المراحل التي تجاوزتها بتحديد المستوى.':'أكملت المتطلبات. يفتح اجتياز الفحص العملي الخطوة التالية.')+'</p>'+
 (p.limited?'<p>استنفدت محاولات الفحص. راجع مدير النظام.</p>':p.retry>clock()?'<p>تتاح الإعادة بعد '+Math.ceil((p.retry-clock())/60)+' دقيقة.</p>':'')+'<div class="note">'+icon('user')+' المقيّم المسؤول · '+esc(p.role)+'<br>'+icon('medal')+' علامة النجاح '+p.pass+'% · الأخطاء الحرجة المسموحة '+p.allowed+'</div>'+
 '<div><h2>بنود التقييم</h2>'+p.checks.map((t,i)=>'<div class="lesson"><span class="round">'+(i+1)+'</span><span class="grow">'+esc(t.name)+'</span>'+(t.critical?tag('حرج','amber'):'')+'<bdi>'+t.weight+'%</bdi></div>').join('')+'</div>'+
 button('refresh','تحديث النتيجة','refresh')+button('home','العودة للمسار','arrow-back','label-secondary')+'</section>'
}
function decision(){
 const d=state.decision
 if(!d)return ''
 return '<div class="note mb-3" role="status">'+phaseTitle(d.kind)+' · '+d.score+'% · '+(d.pass?'اجتزت الفحص':'لم تجتز الفحص. راجع المقيّم لإعادة الفحص.')+'</div>'
}
function resume(){
 if(state.exam){
  question=state.exam.items.findIndex((_,i)=>!(state.exam.a[i]>=0));if(question<0)question=state.exam.items.length-1
  return render('exam')
 }
 if(showResult())return render('result')
 if(state.phase==='watch')return lesson(state.s,state.m)
 if(state.practical)return render('practical')
 if(done())return render('done')
 render('examIntro')
}
function lesson(i,j){
 if(!accessible(i,j))return
 lessonStage=i;lessonNo=j;returnPage='stage';showIntro=false;render('video')
}
function render(view){
 clearInterval(timer);flushVideo=null;screen=view
 const pages={directory,home,stage:()=>stagePage(lessonStage),video:videoPage,examIntro,exam:examPage,result:resultPage,practical,
 done:()=>crumb('إتمام المسار')+'<section class="card pad exam text-center flow"><h1>أتممت المسار بنجاح</h1><h2>'+pathName+'</h2>'+(path.certificate?'<h3>شهادة إتمام</h3><p>'+esc(id)+'</p>'+button('print','طباعة الشهادة','printer'):'')+(state.completedAt?'<p>تاريخ الإتمام '+new Date(state.completedAt*1000).toLocaleDateString('ar')+(path.validDays?' · صالح حتى '+new Date((state.completedAt+86400*path.validDays)*1000).toLocaleDateString('ar'):'')+'</p>':'')+button('home','مراجعة المسار')+'</section>'}
 main.innerHTML=(['home','practical','done'].includes(view)?decision():'')+pages[view]()
 if(view==='video')connectVideo()
 if(view==='exam')examTimer()
 if(view!=='directory'){main.focus({preventScroll:true});main.scrollIntoView({block:'start'})}
}
async function list(){
 catalog=await request('catalog')
 render('directory')
 const input=$('findCourse')
 if(input){input.value=searchTerm;filterCatalog()}
 if(returnFocus){
  const index=catalog.findIndex(x=>(x.archive||x.id)===returnFocus)
  const card=index<0?null:main.querySelectorAll('.course')[index]
  ;(card&&!card.hidden?card.querySelector('button'):input).focus()
  returnFocus=''
 }
}
main.addEventListener('change',e=>{
 if(e.target.name!=='academyChoice')return
 const choice=+e.target.value
 $('next').disabled=true
 main.querySelector('fieldset').disabled=true
 guard(async()=>{
  await update('answer',{index:question,choice})
  if(!state.exam)return render('result')
  main.querySelector('fieldset').disabled=false
  $('next').disabled=false
  e.target.focus({preventScroll:true})
 })
})
main.addEventListener('click',event=>{
 const el=event.target.closest('[data-act]')
 if(!el)return
 event.preventDefault()
 guard(async()=>{
  if(flushVideo&&!(await flushVideo()))return
  const [op,i,j]=el.dataset.act.split(':')
  if(archiveId&&!['directory','home','stage','intro','lesson'].includes(op))return
  if(screen==='directory'&&['refresh','explore','completed'].includes(op)){
   const item=op==='refresh'?catalog.find(x=>x.assigned):catalog[i]
   returnFocus=item?.archive||item?.id||''
  }
  switch(op){
   case 'completed':return openCompleted(+i)
   case 'filter':category=i;return filterCatalog()
   case 'explore':return explore(+i)
   case 'directory':archiveId=previewId='';return list()
   case 'refresh':await update('load');return render('home')
   case 'home':{
    const fromStage=screen==='stage'||(screen==='video'&&returnPage==='stage')
    render('home')
    if(fromStage){
     const section=main.querySelectorAll('details.stage')[lessonStage]
     if(section){section.open=true;section.querySelector('summary').focus()}
    }
    return
   }
   case 'resume':
    if(state.phase==='new'&&path.noPlacement){await update('startFixed');lessonStage=state.s;return render('stage')}
    return resume()
   case 'skip':await update('skip');return resume()
   case 'print':return window.print()
   case 'stage':if(i!=null)lessonStage=+i;return render('stage')
   case 'intro':showIntro=true;returnPage=screen;return render('video')
   case 'lesson':
    if(stages[i].freeOrder&&+i===state.s&&+j!==state.m&&!reviewed(+i,+j)){
      if(state.phase!=='watch'){return render('home')}
      await update('choose',{m:+j})
    }
    return lesson(+i,+j)
   case 'begin':await update('begin');return resume()
   case 'prev':question--;return render('exam')
   case 'next':
    if(question+1<state.exam.items.length){question++;return render('exam')}
    await update('submit');return render('result')
   case 'dismiss':state.feedback=null;return render('home')
   case 'proceed':
    state.feedback=null
    if(state.phase==='watch') {lessonStage=state.s;return render('stage')}
    return resume()
  }
 })
})
document.addEventListener('visibilitychange',()=>{
 if(document.hidden) $('movie')?.pause()
})
guard(list)
})()
