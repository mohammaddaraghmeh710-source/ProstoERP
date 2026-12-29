(()=>{
'use strict'
// Local prototype. No session, API, or employee records from the portal.
const root=document.getElementById('academyDemo')
root.innerHTML=`<div class="between demoBar">
  <div class="line"><span class="tag">معاينة تجريبية</span><span id="caseName" class="muted"></span></div>
  <button type="button" class="btn btn-label-primary" id="chooseCase" aria-haspopup="dialog"><i class="bx bx-show"></i>حالات المعاينة<i class="bx bx-chevron-down"></i></button>
 </div>
 <dialog id="previewCases" aria-labelledby="casesTitle">
  <div class="caseBody">
   <div class="between"><h2 id="casesTitle">حالات المعاينة</h2><button type="button" id="closeCases" aria-label="إغلاق" class="round"><i class="bx bx-x"></i></button></div>
   <p class="muted">اختر نقطة البداية. ستُستبدل بيانات التجربة في هذا التبويب فقط.</p>
   <div class="caseGrid"></div>
  </div>
 </dialog>
 <div id="demoScreen" tabindex="-1"></div>
 <div class="previewtools">هذه معاينة ببيانات تجريبية. يُحفظ التقدم مؤقتًا في هذا التبويب ولا يُرسل إلى النظام.</div>`
const $=id=>root.querySelector('#'+id), main=$('demoScreen')
// Arabic projection of the content fields available to the employee.
const path={
 name:'مهارات العمل في المطبخ',days:30,
 intro:'من تجهيز محطتك إلى تسليم الطلب، تعلّم كيف تحضّر مكونات الوجبة وتراجع جودتها خطوة بخطوة.',
 goals:['تنظيم محطة العمل قبل بدء الوردية','اتباع بطاقة الوصفة بدقة','مراجعة الطلب قبل التسليم'],
 outcomes:['تجهيز طلب كامل حسب وصفة المطعم','مطابقة مكونات الوجبة وطريقة تقديمها مع معايير الفرع'],
 checks:['يجهّز أدوات المحطة حسب الطلب','يطابق وزن الحصص مع بطاقة الوصفة','يجمع الطلب حسب التذكرة','يراجع جودة التقديم قبل التسليم'],
 assessor:'مدير الفرع',pass:80,allowedCriticalErrors:0
}
const pathName=path.name
const levels=['مبتدئ','متوسط','متقدم']
const stages=[
 {name:'تجهيز محطة العمل',level:0,days:5,intro:'تعرّف على ترتيب المحطة وتجهيز الأدوات قبل بدء الوردية.',
 goals:["تحديد الأدوات اللازمة للوردية","تنظيم المحطة حسب تسلسل العمل"],outcomes:["اختيار الأدوات المناسبة لكل مهمة","تجهيز مساحة العمل قبل استقبال الطلبات"],
 items:['جولة في محطة التحضير','ترتيب الأدوات قبل الوردية'],checks:['يراجع قائمة التجهيز','يرتّب الأدوات حسب الاستخدام']},
 {name:'تحضير المكونات',level:1,days:7,intro:'تدرّب على قراءة بطاقة الوصفة وتحضير الكميات المطلوبة لكل طلب.',
 goals:["قراءة بطاقة الوصفة","تحديد مقادير الحصة الواحدة"],outcomes:["تحضير حصص متجانسة بالأوزان المعتمدة","توزيع المكونات حسب عدد الطلبات"],
 items:['قراءة بطاقة الوصفة','قياس الكميات وتوزيع الحصص','تنظيم المكونات للطلب'],checks:['يحدّد المقادير من البطاقة','يطابق وزن الحصة مع الوصفة']},
 {name:'تجميع الطلبات',level:1,days:8,intro:'طبّق خطوات تجهيز الطلب وراجع تعديلاته قبل تسليمه.',
 goals:["قراءة تفاصيل تذكرة الطلب","تمييز تعديلات الزبون"],outcomes:["تجميع مكونات الوجبة بالترتيب","مطابقة الإضافات مع كل طلب"],
 items:['قراءة تذكرة الطلب','تجميع مكونات الوجبة'],checks:['يتحقق من التعديلات','يجمع مكونات الوجبة بالترتيب']},
 {name:'ضبط الجودة والتسليم',level:2,days:10,intro:'راجع اكتمال الطلب وتنسيقه قبل تسليمه لفريق الخدمة.',
 goals:["تحديد معايير جودة التقديم","مراجعة الطلب قبل التسليم"],outcomes:["تمييز أي نقص في محتويات الطلب","تسليم الطلب المطابق للتذكرة"],
 items:['مراجعة جودة التقديم','المطابقة قبل التسليم'],checks:['يراجع شكل التقديم','يتحقق من رقم الطلب ومحتوياته']}
]
const file=(name,src)=>({name:name+'.png',url:new URL(src,document.currentScript.src).href})
const portionCard=file('بطاقة مقادير الحصة','portion-card.png')
const materialFiles={
 '1-0':[portionCard],
 '1-1':[portionCard,file('نموذج تسجيل أوزان الحصص','portion-weights.png')]
}
for(const stage of stages)Object.assign(stage,{assessor:'مدير القسم',pass:80,allowedCriticalErrors:0})
const questions=[
 [['ما أول خطوة لتجهيز المحطة؟','مراجعة قائمة التجهيز','تجميع أول طلب','طلب كل الأدوات المتوفرة'],['كيف ترتّب الأدوات؟','حسب تسلسل الاستخدام','حسب السعر','حسب اللون']],
 [['أين تجد المقادير المعتمدة؟','في بطاقة الوصفة','في جدول الدوام','في فاتورة المشتريات'],['ما أداة قياس وزن الحصة؟','الميزان','المؤقت','كوب التقديم'],['كيف تجهز مكونات طلبين مختلفين؟','أرتب كل طلب بشكل منفصل','أخلط المكونات أولًا','أترك الترتيب لما بعد التسليم']],
 [['كيف تعرف تعديلات الزبون؟','أراجع تذكرة الطلب','أعتمد على آخر طلب','أستخدم الوصفة فقط'],['متى تراجع الإضافات؟','قبل إغلاق الطلب','بعد التسليم','بنهاية الوردية']],
 [['ما المرجع لشكل التقديم؟','صورة التقديم المعتمدة','عدد الطلبات','وقت الوردية'],['كيف تتأكد إن الطلب جاهز للتسليم؟','أطابق الرقم والمحتويات','أعد الأكياس فقط','أراجع السعر فقط']]
]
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
const art=()=>"\n<svg viewBox=\"0 0 800 450\" aria-hidden=\"true\" preserveAspectRatio=\"xMidYMid slice\" xmlns=\"http://www.w3.org/2000/svg\">\n<defs>\n <linearGradient id=\"slate\" x2=\".9\" y2=\"1\"><stop stop-color=\"#436976\"/><stop offset=\"1\" stop-color=\"#162e43\"/></linearGradient>\n <linearGradient id=\"wood\" x2=\"1\" y2=\".6\"><stop stop-color=\"#ffdd9b\"/><stop offset=\"1\" stop-color=\"#d68949\"/></linearGradient>\n <linearGradient id=\"steel\" x2=\".1\" y2=\"1\"><stop stop-color=\"#9aaebc\"/><stop offset=\".4\" stop-color=\"#eef8fd\"/><stop offset=\"1\" stop-color=\"#acbecb\"/></linearGradient>\n <radialGradient id=\"red\" cx=\".3\" cy=\".3\" r=\".75\"><stop stop-color=\"#ff835e\"/><stop offset=\".6\" stop-color=\"#e94331\"/><stop offset=\"1\" stop-color=\"#ad2f25\"/></radialGradient>\n <pattern id=\"cloth\" width=\"36\" height=\"36\" patternUnits=\"userSpaceOnUse\"><rect width=\"36\" height=\"36\" fill=\"#e3ebdf\"/><path d=\"M0 0H17V36H0ZM0 0H36V17H0Z\" fill=\"#4f9699\" opacity=\".55\"/><path d=\"M0 0H17V17H0Z\" fill=\"#428388\" opacity=\".55\"/></pattern>\n <pattern id=\"grain\" width=\"260\" height=\"42\" patternUnits=\"userSpaceOnUse\"><path d=\"M0 1H260 M0 12q90 9 130 1t130-1M20 26q110 6 165 0M190 32h66\" stroke=\"#ac6236\" stroke-width=\"2\" opacity=\".22\" fill=\"none\"/></pattern>\n <filter id=\"shadow\" x=\"-50%\" y=\"-50%\" width=\"200%\" height=\"200%\"><feDropShadow dx=\"4\" dy=\"9\" stdDeviation=\"7\" flood-color=\"#102132\" flood-opacity=\".4\"/></filter>\n <g id=\"tom\"><circle r=\"46\" fill=\"url(#red)\"/><path d=\"M0 -5q-19 -23 -27 -17L-8 -3L-30 8L-3 4L4 28L9 3L29 9L10 -6L24 -25L3 -12L-8 -36Z\" fill=\"#2a7045\"/><path d=\"M2 -5q3 -11 -2 -19\" stroke=\"#7ca13a\" stroke-width=\"6\" fill=\"none\"/></g>\n <g id=\"leaf\"><path d=\"M0 0Q-30 -35 2 -76Q41 -33 0 0\" fill=\"#68ac53\"/><path d=\"M1 -63L0 0\" stroke=\"#32784b\" stroke-width=\"3\"/></g>\n <g id=\"slice\"><circle r=\"47\" fill=\"#d83924\"/><circle r=\"42\" fill=\"#ff9060\"/><g fill=\"#dc442a\"><path id=\"pulp\" d=\"M-31 -12Q0 -58 31 -12Q30 -7 6 -6Q0 -17 -6 -6Q-30 -7 -31 -12\"/><use href=\"#pulp\" transform=\"rotate(120)\"/><use href=\"#pulp\" transform=\"rotate(240)\"/></g><g fill=\"#ffd67f\"><ellipse rx=\"4\" ry=\"2\" cx=\"14\" cy=\"-17\"/><ellipse rx=\"4\" ry=\"2\" cx=\"-11\" cy=\"-15\"/><ellipse rx=\"4\" ry=\"2\" cx=\"-16\" cy=\"13\"/><ellipse rx=\"4\" ry=\"2\" cx=\"22\" cy=\"10\"/></g></g>\n <g id=\"herb\"><path d=\"M0 0Q18 -110 0 -210\" stroke=\"#7eae59\" stroke-width=\"5\" fill=\"none\"/>\n <g id=\"pair\"><use href=\"#leaf\" transform=\"translate(6 -23) rotate(48)\"/><use href=\"#leaf\" transform=\"translate(6 -25) rotate(-50) scale(.9)\"/></g>\n <use href=\"#pair\" y=\"-58\"/><use href=\"#pair\" y=\"-110\"/><use href=\"#leaf\" transform=\"translate(5 -164) scale(.85)\"/></g>\n</defs>\n<rect width=\"800\" height=\"450\" fill=\"url(#slate)\"/>\n<g transform=\"rotate(19 600 180)\" filter=\"url(#shadow)\"><rect x=\"535\" y=\"-70\" width=\"188\" height=\"700\" rx=\"9\" fill=\"url(#cloth)\"/><path d=\"M550 -90V580M707 -90V580\" stroke=\"white\" stroke-width=\"4\" opacity=\".7\"/></g>\n<g transform=\"rotate(-13 387 221)\" filter=\"url(#shadow)\">\n <rect x=\"130\" y=\"42\" width=\"512\" height=\"354\" rx=\"40\" fill=\"#b67343\"/>\n <rect x=\"130\" y=\"31\" width=\"512\" height=\"354\" rx=\"40\" fill=\"url(#wood)\"/>\n <rect x=\"130\" y=\"31\" width=\"512\" height=\"354\" rx=\"40\" fill=\"url(#grain)\"/>\n <rect x=\"149\" y=\"49\" width=\"474\" height=\"318\" rx=\"27\" fill=\"none\" stroke=\"#ad6030\" opacity=\".48\" stroke-width=\"5\"/>\n <rect x=\"167\" y=\"149\" width=\"17\" height=\"110\" rx=\"8\" fill=\"#264353\"/>\n <g filter=\"url(#shadow)\"><use href=\"#slice\" x=\"264\" y=\"133\"/><use href=\"#slice\" x=\"271\" y=\"192\"/><use href=\"#slice\" x=\"271\" y=\"250\"/></g>\n <g transform=\"translate(557 57) rotate(13)\" filter=\"url(#shadow)\"><path d=\"M-10 0Q-66 48 -70 196H0V0Z\" fill=\"url(#steel)\"/><path d=\"M-10 3Q-58 65 -59 196H-70Q-64 50 -10 3\" fill=\"white\"/><rect x=\"-25\" y=\"191\" width=\"30\" height=\"119\" rx=\"10\" fill=\"#193246\"/><rect x=\"-26\" y=\"185\" width=\"32\" height=\"20\" rx=\"5\" fill=\"url(#steel)\"/><g fill=\"#bfd1d8\"><circle cx=\"-10\" cy=\"223\" r=\"4\"/><circle cx=\"-10\" cy=\"278\" r=\"4\"/></g></g>\n</g>\n<g filter=\"url(#shadow)\"><use href=\"#herb\" transform=\"translate(-18 193) rotate(48) scale(.86)\"/><use href=\"#herb\" transform=\"translate(52 461) rotate(9) scale(.73)\"/><use href=\"#tom\" x=\"89\" y=\"170\"/><use href=\"#tom\" x=\"161\" y=\"99\"/><use href=\"#tom\" transform=\"translate(176 179) scale(.77) rotate(49)\"/>\n <use href=\"#herb\" transform=\"translate(824 330) rotate(-31) scale(.95)\"/><use href=\"#leaf\" transform=\"translate(451 312) rotate(-61)\"/><use href=\"#leaf\" transform=\"translate(444 312) rotate(25) scale(.77)\"/>\n <g transform=\"translate(664 378)\"><circle r=\"88\" fill=\"#d7e6e4\"/><circle r=\"80\" fill=\"#f8fbf4\"/><circle r=\"68\" fill=\"#e6c052\"/><circle r=\"61\" fill=\"#dda939\"/><path d=\"M-45 17A46 46 0 0 1 28 -40\" fill=\"none\" stroke=\"#ffed89\" stroke-width=\"6\"/></g>\n</g>\n</svg>\n"
const poster=label=>'<button type="button" class="poster" data-act="intro" aria-label="تشغيل '+label+'">'+art()+'<span class="play"><i class="fa-solid fa-play"></i></span><span class="caption"><strong>'+label+'</strong><bdi>00:18</bdi></span></button>'
const fresh=()=>({scenario:'new',phase:'new',start:0,s:0,m:0,pos:{},attempts:{},passed:[],exam:null,level:null,feedback:null})
let state=fresh()
const key='academy-employee-demo-v2:'+location.pathname
try{state=JSON.parse(sessionStorage.getItem(key))||state}catch{}
function save(){try{sessionStorage.setItem(key,JSON.stringify(state))}catch{}}
const groups=[
 ['المسار وتحديد المستوى','book-open',[
  ['directory','دليل المسارات'],['empty','بدون مسار'],['new','بداية المسار'],['intro','الفيديو التعريفي'],['placement','اختبار تحديد المستوى'],
  ['low','نتيجة مبتدئ · 40%'],['medium','نتيجة متوسط · 60%'],['high','نتيجة متقدم · 80%'],['map','المراحل المفتوحة والمقفلة']]],
 ['المراحل والمواد','video',[
  ['stage','تفاصيل المرحلة'],['stageIntro','الفيديو التعريفي للمرحلة'],['pre','اختبار المرحلة القبلي'],['preResult','نتيجة الاختبار القبلي'],
  ['lesson','بداية مادة'],['watch','متابعة فيديو'],['videoEnd','اكتمال المشاهدة'],['review','مراجعة مرحلة سابقة']]],
 ['الاختبارات والنتائج','edit',[
  ['quiz','اختبار سريع'],['quizPass','اجتياز المادة'],['retry','إعادة المحاولة'],['limit','نفاد المحاولات'],
  ['post','اختبار المرحلة البعدي'],['postFail','رسوب في البعدي'],['postPass','نجاح في البعدي']]],
 ['الفحص العملي والإتمام','medal',[
  ['pending','بانتظار فحص المرحلة'],['reject','عدم اجتياز الفحص'],['approve','اجتياز الفحص وفتح المرحلة التالية'],
  ['final','الفحص النهائي'],['finalFail','عدم اجتياز الفحص النهائي'],['done','مسار مكتمل']]]
]
const scenarios=new Map(groups.flatMap(g=>g[2]))
const picker=$('previewCases')
picker.querySelector('.caseGrid').innerHTML=groups.map(([name,symbol,entries])=>
 '<section><h3 class="line">'+icon(symbol)+name+'</h3>'+entries.map(([v,t])=>
 '<button type="button" data-act="demo:'+v+'">'+t+icon('chevron-left')+'</button>').join('')+'</section>').join('')
$('chooseCase').onclick=()=>{
 if(playing)togglePlay()
 picker.querySelectorAll('[data-act]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.act==='demo:'+(screen==='directory'?'directory':state.scenario))))
 picker.showModal()
 picker.scrollTop=0
}
$('closeCases').onclick=()=>picker.close()
picker.addEventListener('click',e=>{if(e.target===picker)picker.close()})
let timer,screen='home',slidePos=0,playing=false,returnPage='home',lessonStage=0,lessonNo=0,showIntro=false
const sid=(s,m)=>s+'-'+m
const duration=18
const done=()=>state.phase==='done'
const placed=()=>state.level!==null
const phaseTitle=()=>({new:'تحديد المستوى',pre:'اختبار المرحلة القبلي',watch:'مشاهدة المادة',quick:'الاختبار السريع',post:'اختبار المرحلة البعدي',pending:'الفحص العملي',final:'الفحص العملي النهائي',done:'اكتمل المسار'}[state.phase]||'تحديد المستوى')
const skipped=i=>placed()&&i<state.start
const unlocked=i=>placed()&&i<=state.s
const accessible=(i,j)=>unlocked(i)&&(skipped(i)||i<state.s||['pending','post','final','done'].includes(state.phase)||state.phase!=='pre'&&j<=state.m)
const reviewed=(i,j)=>!skipped(i)&&accessible(i,j)&&(i<state.s||j<state.m||['post','pending','final','done'].includes(state.phase))
const pct=(i,j)=>Math.floor((state.pos[sid(i,j)]||0)*100/duration)
const attemptsLeft=()=>3-(state.attempts[examKey()]||0)
const examKey=()=>[state.phase,state.s,state.m].join('-')
const started=()=>state.phase!=='new'||state.exam
const cta=()=>state.exam?'متابعة الاختبار':state.feedback?'عرض النتيجة':({new:'ابدأ التعلّم',pre:'ابدأ الاختبار القبلي',watch:pct(state.s,state.m)?'متابعة المشاهدة':'شاهد المادة',quick:'ابدأ الاختبار السريع',post:'ابدأ الاختبار البعدي',pending:'تفاصيل الفحص العملي',final:'تفاصيل الفحص النهائي',done:'عرض نتيجة المسار'}[state.phase])
function demo(v){
 if(!scenarios.has(v))return
 if(v==='directory'){picker.close();return render('directory')}
 picker.close()
 state=fresh()
 state.scenario=v
 lessonStage=lessonNo=0
 returnPage='home';showIntro=false
 if(v==='empty')state.phase='empty'
 if(v==='empty')return render('directory')
 if(v==='new')return render('home')
 if(v==='intro'){showIntro=true;return render('video')}
 if(v==='placement')return beginExam()
 const level=v==='low'?0:v==='high'?2:1
 const start=stages.findIndex(s=>s.level===level)
 Object.assign(state,{level,start,s:start,phase:'watch'})
 if(['low','medium','high'].includes(v)){
  state.feedback={kind:'new',pass:true,score:[40,60,80][level],label:'تحديد المستوى'}
  return render('result')
 }
 const end=['final','finalFail','done'].includes(v)
 const nextStage=['pre','preResult'].includes(v)
 const middle=['watch','videoEnd','quiz','retry','limit','quizPass'].includes(v)
 const finished=['pending','approve','reject','post','postPass','postFail'].includes(v)
 if(end){state.passed=[1,2,3];state.s=3;state.phase='final'}
 if(nextStage){state.passed=[1];state.s=2;state.phase='pre'}
 if(finished)state.phase='post'
 if(middle)state.phase='quick'
 state.m=middle?1:(finished||end)?stages[state.s].items.length-1:0
 for(let i=state.start;i<=state.s;i++){
  stages[i].items.forEach((_,j)=>{
   if(i<state.s||finished||end||middle&&j<=state.m)state.pos[sid(i,j)]=duration
  })
 }
 lessonStage=state.s;lessonNo=state.m
 if(v==='map')return render('home')
 if(v==='review'){lessonStage=0;return render('stage')}
 if(v==='stage')return render('stage')
 if(v==='stageIntro'){returnPage='stage';showIntro=true;return render('video')}
 if(v==='watch'){state.phase='watch';state.pos['1-1']=8}
 if(v==='videoEnd'){returnPage='stage';return render('videoEnd')}
 if(v==='lesson'||v==='watch')return lesson(state.s,state.m)
 if(['quiz','pre','post'].includes(v))return beginExam()
 if(v==='limit'){state.attempts[examKey()]=3;return render('limit')}
 if(['preResult','retry','quizPass','postFail','postPass'].includes(v)){
  const pass=!['retry','postFail'].includes(v)
  state.feedback={kind:state.phase,pass,label:phaseTitle(),score:v==='retry'?0:v==='postFail'||v==='preResult'?50:100}
  if(!pass)state.attempts[examKey()]=1
  else if(v==='postPass')state.phase='pending'
  else{state.phase='watch';if(v==='quizPass')state.m++}
  return render('result')
 }
 if(!end)state.phase='pending'
 if(['approve','reject','finalFail','done'].includes(v))return practicalResult(v==='approve'||v==='done')
 render('practical')
}
function crumb(title){
 return '<nav class="line crumb" aria-label="مسار التنقل"><a href="#directory" data-act="directory">الأكاديمية التعليمية</a>'+icon('chevron-left')+(title?'<a href="#home">مساري التعليمي</a>'+icon('chevron-left')+'<strong>'+title+'</strong>':'<strong>مساري التعليمي</strong>')+'</nav>'
}
function progression(actions=''){
 const n=stages.reduce((t,x,i)=>t+(i>=state.start?x.items.length:0),0)
 const count=stages.reduce((t,x,i)=>t+x.items.filter((_,j)=>reviewed(i,j)).length,0)
 const ratio=Math.round(100*count/n)
 return '<div class="card pad"><div class="between"><h2>إنجاز المواد المطلوبة</h2><b>'+ratio+'%</b></div>'+bar(ratio)+
 '<div class="between muted"><span>'+count+' من '+n+' مواد</span><span>المراحل المجتازة · '+state.passed.length+'</span></div>'+
 (state.start?'<small>المراحل المتاحة للمراجعة بتحديد المستوى · '+state.start+'. تدخل مهاراتها في الفحص النهائي.</small>':'')+actions+'</div>'
}
function stageList(){
 return '<section class="card"><div class="between cardtitle"><h2>مراحل المسار</h2>'+tag('4 مراحل · 9 مواد','gray')+'</div>'+
 stages.map((x,i)=>{
 const open=unlocked(i),past=state.passed.includes(i),current=open&&i===state.s&&!past,skip=skipped(i)
 const status=skip?tag(icon('show')+'متاح للمراجعة'):past?tag(icon('check-circle')+'مجتاز'):current?tag(state.phase==='pending'?icon('time-five')+'بانتظار الفحص':icon('play-circle')+'المرحلة الحالية'):tag(icon('lock-alt')+'مقفلة')
 return `<details class="stage ${current?'now':past?'done':open?'review':'locked'}" ${current||(!placed()&&!i)?'open':''}>
 <summary class="line"><span class="square">${past?icon('check'):i+1}</span>
 <span class="grow"><strong>${x.name}</strong><small>${levels[x.level]} · ${x.items.length===2?'مادتان':x.items.length+' مواد'} · ${x.days} أيام</small></span>${status}${icon('chevron-down')}</summary>
 <div class="lessons"><p class="muted pt-2">${x.intro}</p>
 ${x.items.map((t,j)=>{const can=accessible(i,j),ok=reviewed(i,j)
 return `<button type="button" class="lesson ${can?'active':''}" data-act="lesson:${i}:${j}" ${can?'':'disabled'}>${icon(ok?'check-circle':can?'play-circle':'lock-alt')}<span class="grow">${t}</span><small>${ok?'مجتاز':can?pct(i,j)+'%':'00:18'}</small></button>`}).join('')}
 ${open?'<div class="stageDetailsAction">'+button('stage:'+i,'تفاصيل المرحلة','layer','stage-details')+'</div>':'<small>'+(!placed()?'تتحدد مرحلة البداية بعد الاختبار.':'تُفتح بعد اجتياز المرحلة السابقة وفحصها العملي.')+'</small>'}
 </div></details>`
 }).join('')+'</section>'
}
// The order below represents the brand's configured display order.
const catalog=[
 [pathName,path.intro,stages.length,stages.reduce((n,x)=>n+x.items.length,0),path.days,'kitchen'],
 ['خدمة الضيوف','استقبال الضيوف وتسجيل الطلبات والتعامل مع الملاحظات.',3,8,14,'service'],
 ['إدارة صندوق المبيعات','تسجيل المبيعات ومراجعة الإيصالات وإغلاق الصندوق.',4,12,21,'register'],
 ['التغليف والتوصيل','تجهيز الطلبات للتوصيل ومطابقتها مع تذاكر التسليم.',3,7,12,'delivery'],
 ['الإشراف على الوردية','توزيع المهام ومتابعة جاهزية الفريق وتسليم الوردية.',5,15,30,'shift'],
 ['إدارة الفرع','متابعة أداء الفرع وتخطيط العمليات وتطوير فريق العمل.',6,18,45,'branch']
]
const illustrations={
 service:['#327e7b','#153f52',`<path d="M-149 39A149 149 0 0 1 149 39" fill="#d7e8ea"/><path d="M-132 23Q-114 -67 -35 -88" stroke="white" stroke-width="15" stroke-linecap="round" fill="none"/><circle cy="-123" r="16" fill="#f5b553"/><path d="M-194 47H194L157 77H-157Z" fill="#ffcf75"/><rect x="-173" y="28" width="346" height="18" rx="9" fill="#f5fafb"/><path d="M-80 98H112L135 114H-95Z" fill="#63b6ac"/>`],
 register:['#7166a1','#3b3f78',`<g transform="rotate(-9)"><rect x="-136" y="-76" width="272" height="218" rx="26" fill="#262e56"/><rect x="-136" y="-94" width="272" height="218" rx="26" fill="#a8bde8"/><path d="M-84 -32V-153L-62 -141L-40 -153L-18 -141L4 -153L26 -141L48 -153L70 -141L84 -153V-32Z" fill="#fff6de"/><path d="M-52 -112H53M-52 -87H28M-52 -62H52" stroke="#b29272" stroke-width="9"/><rect x="-101" y="-36" width="202" height="15" rx="6" fill="#313e69"/><path d="M-94 11H34M-94 45H34M-94 79H34" stroke="#f8fbff" stroke-width="21" stroke-dasharray="32 16"/><rect x="53" y="1" width="45" height="90" rx="7" fill="#ffb559"/></g>`],
 delivery:['#c47447','#873d3c',`<path d="M-130 132L-109 -65H104L140 132Z" fill="#ffdd9e"/><path d="M104 -65L140 132H189L158 -65Z" fill="#d08a45"/><path d="M-62 -48V-82A58 58 0 1 1 54 -82V-48" stroke="#623c35" stroke-width="14" fill="none"/><circle cy="42" r="57" fill="#b94735"/><path d="M-30 42L-8 66L34 18" stroke="white" stroke-width="12" stroke-linecap="round" fill="none"/><path d="M-219 -12H-150M-250 33H-155M-210 78H-164" stroke="#ffcc84" stroke-linecap="round" stroke-width="11"/>`],
 shift:['#3376ab','#153960',`<g transform="rotate(11)"><rect x="-126" y="-132" width="252" height="288" rx="22" fill="#d59347"/><rect x="-109" y="-116" width="218" height="254" rx="14" fill="#fff9eb"/><rect x="-55" y="-148" width="110" height="52" rx="12" fill="#304866"/><path d="M-21 -51H78M-21 10H78M-21 71H78" stroke="#879cb7" stroke-width="12" stroke-linecap="round"/><path d="M-86 -55L-68 -38L-43 -68M-86 6L-68 23L-43 -7M-86 67L-68 84L-43 54" fill="none" stroke="#27a18e" stroke-width="11"/></g>`],
 branch:['#516d87','#2b3556',`<rect x="-151" y="-61" width="302" height="195" rx="7" fill="#ffe9c1"/><rect x="-126" y="1" width="132" height="93" fill="#547d94"/><rect x="37" y="1" width="83" height="133" fill="#355972"/><path d="M-103 75L-62 26M-63 75L-22 26" stroke="#8db9c4" stroke-width="11"/><path d="M-179 -56L-141 -139H141L179 -56Z" fill="#e95546"/><path d="M-126 -56L-100 -139H-57L-74 -56ZM-24 -56L-19 -139H19L24 -56ZM74 -56L57 -139H100L126 -56Z" fill="#fff3dc"/><path d="M-179 -56H179" stroke="#f8765a" stroke-width="35" stroke-linecap="round"/><path d="M-180 135H180" stroke="#bcd6e6" stroke-width="17" stroke-linecap="round"/>`]
}
function cover(type){
 if(type==='kitchen')return art()
 const [start,end,content]=illustrations[type]
 return `<svg viewBox="0 0 800 400" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
 <defs><linearGradient id="bg-${type}" x1="0" y1="0" x2="1" y2="1"><stop stop-color="${start}"/><stop offset="1" stop-color="${end}"/></linearGradient></defs>
 <rect width="800" height="400" fill="url(#bg-${type})"/>
 <g fill="#fff" opacity=".065"><circle cx="50" cy="380" r="245"/><circle cx="705" cy="30" r="194"/><circle cx="401" cy="200" r="185"/></g>
 <g transform="translate(400 200) scale(.92)"><ellipse cy="146" rx="189" ry="18" fill="#0b2040" opacity=".22"/>${content}</g></svg>`
}
function directory(){
 return `<div class="between directory-heading"><div><h1>المسارات التعليمية</h1><p>استعرض مسارات بروستو. يمكنك الدخول إلى المسار المحدّد لك فقط.</p></div>
 <label class="line catalog-search">${icon('search')}<input class="form-control" id="findCourse" type="search" aria-label="البحث عن مسار" placeholder="ابحث باسم المسار"></label></div>
 ${state.phase==='empty'?'<div class="note mb-3">لم يحدّد لك مدير النظام مسارًا بعد. عند ربطك بمسار سيتاح لك الدخول إليه من هنا.</div>':''}
 <section class="courseGrid" aria-label="مسارات العلامة التجارية">${catalog.map(([name,desc,n,m,d,type],i)=>{
  const available=i===0&&state.phase!=='empty'
  const status=done()?'مكتمل':started()?'قيد التعلّم':'متاح لك'
  return `<article data-name="${name}" class="card course ${available?'assigned':''}">
  <div class="cover">${cover(type)}<span class="courseFlag">${icon(available?'check-circle':'lock-alt')}${available?'مسارك الحالي':'غير مخصّص لك'}</span></div>
  <div class="courseText"><div class="between"><h2>${name}</h2>${available?tag(status,'green'):''}</div>
  <p>${desc}</p><div class="facts"><span class="fact">${icon('layer')}${n} مراحل</span><span class="fact">${icon('video')}${m} ${m>10?'مادة':'مواد'}</span><span class="fact">${icon('time-five')}${d} يومًا</span></div>
  ${available?button('home',done()?'مراجعة المسار':started()?'متابعة المسار':'الدخول إلى المسار','left-arrow-alt'):'<button type="button" class="btn btn-label-secondary" disabled>'+icon('lock-alt')+'المسار مقفل</button>'}
  </div></article>`
 }).join('')}</section>
 <div id="noMatch" class="card pad text-center" hidden role="status">لم نجد مسارًا بهذا الاسم.</div>`
}
root.addEventListener('keydown',e=>{
 if(e.key==='Enter'&&e.target.id==='findCourse')e.preventDefault()
})
root.addEventListener('input',e=>{
 if(e.target.id!=='findCourse')return
 const norm=t=>t.trim().replace(/[إأآ]/g,'ا').replace(/[\u064B-\u065F]/g,'')
 let found=0
 root.querySelectorAll('.course').forEach(row=>{
  row.hidden=!norm(row.dataset.name).includes(norm(e.target.value))
  if(!row.hidden)found++
 })
 $('noMatch').hidden=found>0
})

function home(){
 if(state.phase==='empty')return crumb()+'<section class="card pad text-center flow"><div><span class="square">'+icon('book-open')+'</span></div><h1>لم يُحدّد لك مسار بعد</h1><p>سيظهر مسارك هنا بعد ربطه من مدير النظام.</p></section>'
 const current=stages[state.s]
 return crumb()+`<section class="card hero"><div>
 ${tag(icon('book-open')+(done()?'مكتمل':started()?'قيد التعلّم':'مسارك التعليمي'),done()?'green':'')}
 <h1>${pathName}</h1>
 <p>${path.intro}</p>
 <div class="facts"><span class="fact">${icon('layer')}3 مستويات</span><span class="fact">${icon('list-ul')}4 مراحل</span><span class="fact">${icon('time-five')}${path.days} يومًا تقويميًا</span></div>
 ${placed()&&!done()?'<div class="mb-3"><small>خطوتك الحالية</small><h3>'+phaseTitle()+(state.phase==='final'?'':' · '+(state.phase==='watch'?current.items[state.m]:current.name))+'</h3></div>':''}
 <div class="actions">${button('resume',cta(),'left-arrow-alt')}${placed()?button('stage:'+state.s,'تفاصيل المرحلة','layer','label-secondary'):'<small>ابدأ باختبار قصير لتحديد مستواك</small>'}</div>
 </div>${poster('تعرّف على المسار')}</section>
 <div class="cols">${stageList()}<aside class="flow">${placed()?progression():''}
 <section class="card pad">${learningInfo(path)}</section>
 <div class="note">بعد كل مادة اختبار سريع، وبعد كل مرحلة اختبار وفحص عملي. يشمل الفحص النهائي مهارات كل المراحل.</div>
 </aside></div>`
}
function stagePage(i){
 const x=stages[i],active=i===state.s&&!state.passed.includes(i)
 return crumb(x.name)+`<section class="card hero"><div>${tag('المرحلة '+(i+1)+' · '+levels[x.level])}<h1>${x.name}</h1><p>${x.intro}</p>
 <div class="facts"><span class="fact">${icon('time-five')}${x.days} أيام تقويمية</span><span class="fact">${icon('video')}${x.items.length===2?'مادتان':x.items.length+' مواد'}</span></div>
 ${active?button('resume',cta(),'left-arrow-alt'):tag(skipped(i)?'تجاوزتها بتحديد المستوى · للمراجعة':'اجتزت الفحص العملي','green')}</div>${poster('تعرّف على المرحلة')}</section>
 <div class="cols"><section class="card pad"><h2>المواد التعليمية</h2>
 ${x.items.map((t,j)=>`<div class="lesson"><span class="square">${icon(accessible(i,j)?'play-circle':'lock-alt')}</span><div class="grow"><strong>${t}</strong>
 <small class="d-block">00:18 · ${reviewed(i,j)?'مجتاز':accessible(i,j)?'المشاهدة '+pct(i,j)+'%':'مقفلة'}</small>${accessible(i,j)?bar(pct(i,j)):''}</div>
 ${accessible(i,j)?button('lesson:'+i+':'+j,pct(i,j)===100?'مراجعة':pct(i,j)?'متابعة':'مشاهدة','','label-primary'):''}</div>`).join('')}
 <div class="note mt-3">تُفتح المادة التالية بعد إكمال المشاهدة واجتياز الاختبار السريع.</div></section>
 <aside class="card pad">${learningInfo(x)}</aside></div>`
}
function videoPage(){
 const i=lessonStage,j=lessonNo,x=stages[i],title=showIntro?(returnPage==='home'?pathName:x.name):x.items[j]
 const info=showIntro&&returnPage==='home'?path:x
 const files=showIntro?[]:materialFiles[sid(i,j)]||[]
 const actions=`<div class="videoActions"><div id="afterVideo" aria-live="polite"></div>
 ${button(returnPage,'رجوع إلى '+(returnPage==='home'?'المسار':'المرحلة'),'arrow-back','label-secondary')}</div>`
 slidePos=showIntro?0:(state.pos[sid(i,j)]||0)
 if(slidePos>=duration)slidePos=0
 return crumb(title)+`<div class="cols"><section class="card pad flow"><div class="between"><h1>${title}</h1>${tag(showIntro?'فيديو تعريفي':'المادة '+(j+1)+' من '+x.items.length)}</div>
 <div class="player" id="player">${art()}<div class="slide"><small>${showIntro?'فيديو تعريفي':'فيديو المادة'}</small><span>${title}</span></div>
 <div class="controls line"><button type="button" data-act="play" aria-label="تشغيل" id="play"></button><span id="clock"></span><progress id="track" max="18" value="0" aria-label="تقدم المشاهدة"></progress>
 <button type="button" data-act="full" aria-label="ملء الشاشة">${icon('fullscreen')}</button></div></div>
 <div class="between"><small>محاكاة فيديو تعليمي · 18 ثانية</small><strong id="percentage"></strong></div>
 ${files.length?'<hr><h3 class="line">'+icon('paperclip')+'مرفقات المادة</h3>'+files.map(f=>'<a class="line link attachment" download="'+f.name+'" href="'+f.url+'">'+icon('image-alt')+'<bdi class="grow">'+f.name+'</bdi><span class="line">'+icon('download')+'تنزيل</span></a>').join(''):''}
 </section><aside class="flow"><section class="card pad"><div class="contextLabel">${icon(info===path?'book-open':'layer')}${info===path?'المسار':'المرحلة'} · ${info.name}</div>
 ${learningInfo(info)}${showIntro?actions:''}</section>
 ${showIntro?'':progression(actions)}</aside></div>`
}
function tick(){
 const key=sid(lessonStage,lessonNo)
 if(!showIntro){state.pos[key]=Math.max(slidePos,state.pos[key]||0);save()}
 $('track').value=slidePos
 $('clock').textContent='0:'+String(slidePos).padStart(2,'0')+' / 0:18'
 $('percentage').textContent=(showIntro?Math.floor(slidePos*100/duration):pct(lessonStage,lessonNo))+'% مشاهدة'
 if(slidePos>=duration){
  playing=false;clearInterval(timer)
  if(!showIntro&&state.phase==='watch'&&lessonStage===state.s&&lessonNo===state.m){state.phase='quick';save()}
 }
 $('player').classList.toggle('playing',playing)
 $('play').innerHTML=icon(playing?'pause':slidePos===duration?'revision':'play')
 $('play').setAttribute('aria-label',playing?'إيقاف مؤقت':'تشغيل')
 const quick=!showIntro&&state.phase==='quick'&&lessonStage===state.s&&lessonNo===state.m
 const complete=slidePos===duration||!showIntro&&pct(lessonStage,lessonNo)===100
 if(complete&& !$('afterVideo').childElementCount)$('afterVideo').innerHTML='<div class="note">أكملت مشاهدة الفيديو.'+(quick?' اجتز الاختبار السريع لمتابعة التعلّم.':'')+'</div>'+(quick||showIntro&&returnPage==='home'?button('resume',cta(),'left-arrow-alt'):'')
}
function togglePlay(){
 clearInterval(timer);playing=!playing
 if(slidePos===duration)slidePos=0
 tick()
 if(playing)timer=setInterval(()=>{if(!document.hidden){slidePos++;tick()}},1000)
}
function shuffle(items){
 const arr=[...items]
 for(let i=arr.length-1;i>0;i--){const j=Math.floor(Math.random()*(i+1));[arr[i],arr[j]]=[arr[j],arr[i]]}
 return arr
}
function beginExam(){
 const phase=state.phase,bank=questions[state.s]
 if(attemptsLeft()<1)return render('limit')
 const picked=phase==='new'?shuffle([...questions.map(a=>shuffle(a)[0]).filter((_,i)=>i!==1),...shuffle(questions[1]).slice(0,2)]):phase==='quick'?[bank[state.m]]:shuffle(bank).slice(0,2)
 state.exam={items:picked.map(([q,...opts])=>({q,choices:shuffle(opts),correct:opts[0]})),a:[],n:0}
 render('exam')
}
function examIntro(){
 const diagnostic=['new','pre'].includes(state.phase)
 return crumb(phaseTitle())+`<section class="card pad exam flow"><div class="line"><span class="square">${icon('edit')}</span><h1>${phaseTitle()}</h1></div>
 <p>${state.phase==='new'?'أسئلة من المراحل الأربع لتحديد نقطة البداية. يمكنك مراجعة المراحل السابقة، وتبقى مهاراتها ضمن الفحص النهائي.':diagnostic?'اختبار قصير قبل بدء المرحلة لقياس معرفتك الحالية. لا يتطلب علامة نجاح.':'اختر إجابة واحدة لكل سؤال. يمكنك مراجعة إجاباتك قبل التسليم.'}</p>
 <div class="note">${diagnostic?state.phase==='new'?'5 أسئلة · مبتدئ من 0 إلى 50، متوسط من 51 إلى 70، متقدم من 71 إلى 100.':'سؤالان من بنك المرحلة القبلي.':(state.phase==='quick'?'سؤال واحد':'سؤالان')+' · علامة النجاح 70% · المحاولات المتبقية '+attemptsLeft()}</div>
 <div class="actions">${button('begin','ابدأ الاختبار','left-arrow-alt')}${button('home','العودة للمسار','','label-secondary')}</div></section>`
}
function examPage(){
 const e=state.exam,item=e.items[e.n],last=e.n===e.items.length-1
 return crumb(phaseTitle())+`<section class="card pad exam flow">
 <div class="between"><h2>${phaseTitle()}</h2>${tag('السؤال '+(e.n+1)+' من '+e.items.length)}</div>
 ${bar(Math.round(100*(e.n+1)/e.items.length))}
 <fieldset><legend class="h4">${item.q}</legend>
 ${item.choices.map((c,i)=>`<label class="answer"><input type="radio" name="choice" value="${i}" ${e.a[e.n]===i?'checked':''}><span>${c}</span></label>`).join('')}</fieldset>
 <div class="between"><button type="button" class="link" data-act="${e.n?'prev':'home'}">${e.n?'السابق':'العودة للمسار'}</button>
 <button type="button" id="next" class="btn btn-primary" data-act="next" ${e.a[e.n]==null?'disabled':''}>${last?'تسليم الإجابات':'السؤال التالي'} ${icon('left-arrow-alt')}</button></div></section>`
}
function submit(){
 const {items,a}=state.exam
 const score=Math.round(100*items.filter((q,i)=>q.choices[a[i]]===q.correct).length/items.length)
 const kind=state.phase,pass=kind==='new'||kind==='pre'||score>=70
 state.feedback={score,kind,pass,label:phaseTitle()}
 state.exam=null
 if(kind==='new'){
  state.level=score<=50?0:score<=70?1:2
  state.start=state.s=stages.findIndex(x=>x.level===state.level)
  state.phase='watch'
 }else if(!pass){
  const k=examKey();state.attempts[k]=(state.attempts[k]||0)+1
 }else if(kind==='quick'){
  if(state.m+1===stages[state.s].items.length)state.phase='post'
  else {state.m++;state.phase='watch'}
 }else state.phase=kind==='pre'?'watch':'pending'
 render('result')
}
function resultPage(){
 const f=state.feedback
 const label=f.kind==='new'?'مستواك '+levels[state.level]:f.kind==='pre'?'اكتمل الاختبار القبلي':f.pass?'اجتزت الاختبار':'لم تجتز الاختبار'
 const message=!f.pass?(attemptsLeft()?'راجع المادة وحاول مرة أخرى. المحاولات المتبقية '+attemptsLeft():'استنفدت المحاولات المتاحة. تواصل مع مسؤول التدريب.'):
 f.kind==='new'?'ستبدأ بمرحلة «'+stages[state.s].name+'».'+(state.start?' المراحل السابقة مفتوحة للمراجعة.':''):
 state.phase==='watch'?'المادة المتاحة الآن «'+stages[state.s].items[state.m]+'».':state.phase==='post'?'أنهيت مواد المرحلة. يمكنك الآن تقديم الاختبار البعدي.':'أنت مؤهل للفحص العملي. تظهر النتيجة بعد تسجيلها من المقيّم.'
 return crumb('النتيجة')+`<div class="card pad exam flow text-center"><h2>نتيجة ${f.label}</h2>
 <div class="score" style="--pct:${f.score}%;--tone:${f.pass?'#28a87d':'#dc653c'}"><strong>${f.score}%</strong></div>
 <h1>${label}</h1><p>${message}</p>
 <div class="actions justify-content-center">${f.pass||attemptsLeft()?button('proceed',!f.pass?'إعادة المحاولة':f.kind==='new'?'عرض مرحلة البداية':phaseTitle(),'left-arrow-alt'):''}
 ${button('dismiss','العودة للمسار','','label-secondary')}</div></div>`
}
function practical(){
 const final=state.phase==='final',x=final?path:stages[state.s]
 return crumb(phaseTitle())+`<section class="card pad exam flow"><div class="between"><h1>${phaseTitle()}</h1>${tag('بانتظار المقيّم','amber')}</div>
 <p>${final?'أنهيت المراحل المطلوبة. يشمل الفحص النهائي كل مهارات المسار، بما فيها المراحل التي تجاوزتها بتحديد المستوى.':'اجتزت الاختبار البعدي لمرحلة «'+x.name+'». تُفتح الخطوة التالية بعد اجتياز الفحص العملي.'}</p>
 <div class="note">${icon('user')} المقيّم المسؤول · ${x.assessor}<br>${icon('medal')} علامة النجاح ${x.pass}% · الأخطاء الحرجة المسموحة ${x.allowedCriticalErrors}</div>
 <div><h2>بنود التقييم</h2>${x.checks.map((t,i)=>'<div class="lesson"><span class="round">'+(i+1)+'</span><span class="grow">'+t+'</span>'+(i===0?tag('حرج','amber'):'')+'<bdi>'+(final?25:50)+'%</bdi></div>').join('')}</div>
 ${button('home','العودة للمسار','arrow-back','label-secondary')}</section>
`
}
function practicalResult(ok){
 const final=state.phase==='final',label=phaseTitle()
 if(ok){
  if(final)state.phase='done'
  else{
   state.passed.push(state.s)
   if(state.s+1===stages.length)state.phase='final'
   else{state.s++;state.m=0;state.phase='pre'}
  }
 }
 state.decision={ok,label}
 render(ok&&final?'done':'decision')
}
function resume(){
 if(state.exam)return render('exam')
 if(state.feedback)return render('result')
 if(state.phase==='watch')return lesson(state.s,state.m)
 if(['pending','final'].includes(state.phase))return render('practical')
 if(state.phase==='done')return render('done')
 render(attemptsLeft()?'examIntro':'limit')
}
function lesson(s,m){
 if(!accessible(s,m))return
 lessonStage=s;lessonNo=m;returnPage='stage';showIntro=false;render('video')
}
function render(view){
 clearInterval(timer);playing=false;screen=view;save()
 const pages={directory,videoEnd:videoPage,home,stage:()=>stagePage(lessonStage),video:videoPage,examIntro,exam:examPage,result:resultPage,practical,
 decision:()=>crumb('نتيجة الفحص')+'<div class="card pad exam flow"><h1>'+state.decision.label+'</h1><h2>'+(state.decision.ok?'اجتزت الفحص · 100%':'لم تجتز الفحص · 0%')+'</h2><p>'+(state.decision.ok?'متاح الآن · '+(state.phase==='pre'?stages[state.s].name+' · ':'')+phaseTitle():'تحتاج إلى مراجعة البنود مع المقيّم قبل إعادة الفحص. لم تُفتح الخطوة التالية.')+'</p><div class="actions">'+button('resume',state.decision.ok?'متابعة':'تفاصيل الفحص')+button('home','العودة للمسار','','label-secondary')+'</div></div>',
 done:()=>crumb('إتمام المسار')+'<section class="card pad text-center exam flow"><div><span class="square green">'+icon('medal')+'</span></div><h1>أحسنت، أكملت المسار!</h1><h2>'+pathName+'</h2><p>اجتزت الفحص العملي النهائي بعلامة 100%. يمكنك مراجعة جميع المواد في أي وقت.</p>'+button('home','مراجعة المسار','book-open')+'</section>',
 limit:()=>crumb('المحاولات')+'<section class="card pad exam flow"><h1>استنفدت المحاولات</h1><p>راجع مواد المرحلة وتواصل مع مسؤول التدريب لإتاحة محاولة أخرى.</p>'+button('home','العودة للمسار')+'</section>'}
 $('caseName').textContent=view==='directory'?'دليل المسارات':scenarios.get(state.scenario)||'بداية المسار'
 main.innerHTML=pages[view]()

 main.focus({preventScroll:true});window.scrollTo(0,0)
 if(view==='video'){tick();togglePlay()}
 if(view==='videoEnd'){slidePos=duration;tick()}
}
root.addEventListener('change',e=>{
 if(e.target.name==='choice'){state.exam.a[state.exam.n]=Number(e.target.value);$('next').disabled=false;save()}
})
root.addEventListener('click',e=>{
 const b=e.target.closest('[data-act],a[href="#home"]')
 if(!b&&e.target.closest('.course.assigned'))return render('home')
 if(!b||b.disabled)return
 e.preventDefault()
 const [action,i,j]=(b.dataset.act||'home').split(':')
 switch(action){
  case 'demo':demo(i);break
  case 'stage':{
   const target=i===undefined?lessonStage:Number(i)
   if(unlocked(target)){lessonStage=target;render('stage')}
   break
  }
  case 'lesson':lesson(+i,+j);break
  case 'intro':returnPage=screen;showIntro=true;render('video');break
  case 'play':togglePlay();break
  case 'full':if(document.fullscreenElement)document.exitFullscreen();else $('player').requestFullscreen?.();break
  case 'resume':resume();break
  case 'begin':beginExam();break
  case 'prev':state.exam.n--;render('exam');break
  case 'next':if(state.exam.n+1===state.exam.items.length)submit();else{state.exam.n++;render('exam')}break
  case 'dismiss':state.feedback=null;render('home');break
  case 'proceed':{const start=state.feedback.kind==='new';state.feedback=null;if(start){lessonStage=state.s;render('stage')}else resume();break}

  default:render(action)
 }
})

document.addEventListener('visibilitychange',()=>{if(document.hidden&&playing)togglePlay()})
render('directory')
})()
