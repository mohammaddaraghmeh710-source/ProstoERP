// Render the two layouts against a minimal synthetic release, with no browser or database.
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict')
const source=fs.readFileSync(require.resolve('../../Portal/Modules/Academy/tracking.js'),'utf8')
const end=source.indexOf("$('Notice').onclick=")
assert(end>0)
for(const lang of ['ar','en']){
 const elements={}
 const ctx=vm.createContext({assert,URL,URLSearchParams,Intl,location:{search:'?lang='+lang,href:'http://localhost/Tracking.aspx'},document:{
 getElementById(id){return elements[id]??={dataset:{user:'test'},innerHTML:'',textContent:''}}
 },DOMParser:class {parseFromString(){return {body:{textContent:'Sample'}}}}})
 vm.runInContext(source.slice(0,end)+`
 const x={name:'<Employee>',employee:1,number:'46',path:'<Path>',enrollment:'synthetic',assigned:1700000000,updated:1700010400,started:1700004000,waiting:120,status:'done',phase:'done',percent:100,completed:1,needed:1,start:0,passed:1,stageCount:1,s:0,m:0,linked:'yes',level:'Beginner',timing:'onTime',days:2,
 stages:[{name:'<Stage>',status:'passed',materials:[{name:'<Lesson>',passed:true,pct:100,pos:5}]}],
 events:[{type:'submit',at:1700000100,s:0,m:0,kind:'post',score:100,pass:true,count:1,correct:1,questions:[{name:'<q>',weight:100,choice:0,options:[{label:'<a>',correct:true}]}]},{type:'evaluate',at:1700005000,s:0,m:0,kind:'pending',score:100,errors:0,allowed:0,threshold:70,checks:[{label:'Item',weight:100,pass:true}],pass:true}]}
 report={history:[{id:x.enrollment,path:x.path,rev:1,percent:100,start:x.assigned,status:x.status}]}
 for(const page of [summary,overview,stagesView,examsView,checksView,viewsView,timelineView,historyView]){
  const html=page(x)
  assert(!/<(Employee|Path|Stage|Lesson|q|a)>|NaN|undefined/.test(html),page.name)
 }
 drawList({rows:[x,{name:'Unassigned',employee:2,linked:'no',status:'unlinked'}],metrics:Object.fromEntries(Object.keys(metrics).map(k=>[k,1])),count:2,page:0,admin:true})
 assert($('Results').innerHTML.includes('&lt;Employee&gt;'))
 assert.equal(root.dir,en?'ltr':'rtl')
 assert.equal(Object.keys(tabs).length,7)
 })()`,ctx)
}
console.log('PASS: bilingual tracking list and seven educational profile views')
