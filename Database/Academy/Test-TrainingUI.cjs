// Pure rendering checks with a synthetic CMS response. No browser, network or session.
const fs = require('node:fs')
const vm = require('node:vm')
const assert = require('node:assert/strict')
const source = fs.readFileSync(require.resolve('../../Portal/Modules/Academy/training.js'),'utf8').replace(/\r/g,'')
const mock = { addEventListener(){}, querySelector(){return mock} }
const context = vm.createContext({
 document: {
  getElementById(){return mock},addEventListener(){},
  createElement(){return {content:{nodeName:'#fragment',childNodes:[]}}}
 },
 assert,
 console
})
const seam='guard(list)\n})()'
assert(source.includes(seam))
vm.runInContext(source.replace(seam,`
assert.match(directory(),/لا توجد مسارات منشورة/)
const p={name:'<Demo>',en:'Demo',days:4,goals:['هدف'],outcomes:['نتيجة'],intro:'',video:'asset',n:2,m:2,levels:[{name:'أول',min:0,max:50},{name:'ثان',min:51,max:100}]}
catalog=[{...p,id:'a',assigned:false},{...p,id:'b',assigned:true,phase:'new'}]
assert.equal((directory().match(/data-act="refresh"/g)||[]).length,1)
assert(!directory().includes('<Demo>'))
assert.match(directory(),/data-act="explore:0"/)
previewId='a'
setCourse({...p,stages:[{...p,video:'stageIntro',level:0,materials:[{name:'<Test>',available:false}]}]})
state={level:null,s:0,m:0,passed:[],pct:{}}
assert.match(home(),/data-act="stage:0"/)
assert.match(stagePage(0),/&lt;Test&gt;/)
assert.doesNotMatch(home()+stagePage(0),/data-act="(begin|resume)"|<Test>/)
assert(!accessible(0,0))
assert.doesNotMatch(home(),/data-act="lesson:/)
assert.match(home(),/للاستكشاف فقط/)
showIntro=true;returnPage='home'
assert.match(videoPage(),/asset=asset&preview=a/)
returnPage='stage'
assert.match(videoPage(),/asset=stageIntro&preview=a/)
assert.doesNotMatch(videoPage(),/download=1|data-act="begin"/)
previewId='';showIntro=false
hydrate(p)
path=p;pathName=p.name;levels=p.levels.map(x=>x.name)
stages=[0,1].map(level=>({...p,level,items:['T'],materials:[{name:'T',available:false,video:'v',files:[{id:'a',name:'1.pdf'},{id:'b',name:'2.png'}]}]}))
state={s:0,m:0,level:null,start:0,phase:'new',pct:{},pos:{},passed:[],policy:{remaining:2,count:2,pass:0,retry:0,minutes:3}}
assert.match(home(),/لتحديد مستواك/)
assert.match(examIntro(),/عدد الأسئلة 2/)
state.exam={items:[{q:'<Question>',choices:['A','B'],image:'img'}],a:[]}
assert.match(examPage(),/question-image/)
assert(!examPage().includes('<Question>'))
state.exam=null
Object.assign(state,{phase:'watch',s:1,level:1,start:1,feedback:{kind:'new',pass:true,score:85,review:[]}})
stages.forEach(s=>s.materials[0].available=true)
assert.match(resultPage(),/مستواك ثان/)
assert.match(stageList(),/متاح للمراجعة/)
assert.match(stagePage(1),/مشاهدة/)
assert.equal(cta(),'عرض النتيجة')
state.pct['1-0']=14
assert.equal(cta(),'متابعة المشاهدة')
assert.equal(daysText(1),'يوم تقويمي')
assert.equal(materialsText(2),'مادتان')
lessonStage=1
assert.equal((videoPage().match(/download=1/g)||[]).length,2)
state.feedback=null
for(const key of ['pre','quick','post']){
 state.phase=key
 assert(examIntro().includes(phaseTitle(key)))
}
state.practical={pass:80,allowed:0,role:'مدير',checks:[{name:'A',critical:true,weight:100}]}
for(const key of ['pending','final']){
 state.phase=key
 state.practical.final=key==='final'
 assert.match(practical(),/بانتظار المقيّم/)
 assert(!practical().includes('data-assess'))
}
state.phase='done';state.passed=[1]
assert.match(home(),/مكتمل/)
assert.match(progression(),/100%/)
archiveId='old'
catalog.push({...p,archive:archiveId,phase:'done',revision:1,assigned:false})
assert.match(directory(),/data-act="completed:2"/)
for(const [key,n] of [['current',1],['completed',2],['explore',0]]){
 category=key
 assert.deepEqual(catalog.filter(matchesCategory),[catalog[n]])
}
showIntro=false
assert.match(videoPage(),/asset=v&archive=old/)
assert.match(videoPage(),/asset=b&archive=old&download=1/)
assert.doesNotMatch(home()+stagePage(1)+videoPage(),/data-act="(resume|begin|submit)"/)
assert.match(home(),/من دون إعادة الاختبارات/)

console.log('PASS: employee academy rendering, catalog, media, tests and practical views')
})()`),context)
