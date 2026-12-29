(() => {
'use strict';
const $ = id => document.getElementById('cp'+id);
const root=document.getElementById('policyApp');
if(!root)return;
const roles=['','مدير النظام','مدير الفرع','مدير الوردية','موظف','مراقب الجودة','مدير القسم'];
const scope=['غير مسموح','نفس العلامة التجارية','نفس الفرع','نفس القسم','نفس الوردية','نفس القسم والوردية'];
// Recipient type -> allowed scope IDs, with the most local choice first.
const ranges={2:[2,1],3:[4,2,1],4:[5,3,4,2,1],5:[2,1],6:[3,4,2,1]};
const scopeLabel=(id,n)=>id===1&&n?'مسموح':scope[n];
const flags=['إنشاء مراسلة','إنشاء تكليف','تحديد موعد الإنجاز','اختيار الأولوية','إرسال مرفقات','تعدد المستلمين','إغلاق المراسلة','نقل التكليف'];
const events=['إنشاء مراسلة','رد جديد','إغلاق المراسلة','اقتراب الموعد خلال 24 ساعة','تجاوز الموعد'];
const pages=['Rules','Alerts','Audit'];
let brand=0,role=4,revision=0,baseline,draft,people=[],results=[],ticket=0,dirty=false,operation='save',source=0;
function node(tag,text,cls){
 const e=document.createElement(tag);if(text!=null)e.textContent=text;if(cls)e.className=cls;return e;
}
function button(text,action,cls){
 const b=node('button',text,cls);b.type='button';b.onclick=action;return b;
}
function message(text,kind='danger'){
 const m=$('Message');m.hidden=!text;m.className='alert alert-'+kind;m.textContent=text;
 if(text)m.focus();
}
async function api(op,extra={}){
 const response=await fetch('Permissions.ashx',{method:'POST',headers:{'X-Policy-Token':root.dataset.token},body:new URLSearchParams({op,brand,revision,...extra})});
 const data=await response.json().catch(()=>null);
 if(!response.ok||!Array.isArray(data))throw Error(data?.message||'تعذر تحميل البيانات. تحقق من الاتصال والجلسة.');
 return data;
}
function guard(fn){return async()=>{try{await fn()}catch(e){message(e.message)}}}
function toggle(label,on,change){
 const input=node('input',null,'form-check-input');input.type='checkbox';input.checked=on;
 input.setAttribute('aria-label',label);input.onchange=()=>change(input.checked);return input;
}
function state(){
 dirty=JSON.stringify(draft)!==JSON.stringify(baseline);
 $('Save').disabled=$('Cancel').disabled=!dirty;
 $('State').textContent=dirty?'تغييرات غير محفوظة · '+$('Brand').selectedOptions[0].text:'الإعدادات المحفوظة · الإصدار '+revision;
}
function changed(){
 operation='save';source=0
 message('');state();
}
function current(){return draft.roles.find(x=>x.id===role)}
function refresh(){
 const r=current(),can=!!(r.flags&1);
 $('Count').textContent=r.scopes.filter(n=>n&&can).length+' من 6 أدوار متاحة';
 $('Hint').textContent=!can?'بدء المراسلات متوقف لهذا الدور.':!r.scopes.some(Boolean)?'اختر مستلمًا واحدًا على الأقل للسماح بالإنشاء.':'';
 $('Scopes').querySelectorAll('input').forEach(input=>{
  input.disabled=!can;
  const select=input.closest('.cp-grid').querySelector('select');
  if(select){select.hidden=!input.checked||!can;select.disabled=select.hidden}
 });
 $('Flags').querySelectorAll('input').forEach((c,i)=>{c.disabled=(!can&&[1,2,3,5,7].includes(i))||(i===2&&!(r.flags&2))||(i===7&&(r.flags&66)!==66)});
 preview();
}
function renderRole(){
 const r=current();$('Roles').replaceChildren();
 for(const id of [4,6,3,2,5]){
  const b=button(roles[id],()=>{role=id;renderRole();$('Roles').querySelector('[aria-pressed=true]').focus()},'btn btn-sm '+(role===id?'btn-primary':'btn-label-secondary'));
  b.setAttribute('aria-pressed',role===id);$('Roles').append(b);
 }
 $('Flags').replaceChildren();
 flags.forEach((title,i)=>{
  const label=node('label',null,'cp-toggle form-switch');
  const c=toggle(title,!!(r.flags&(1<<i)),checked=>{
   r.flags=checked?r.flags|(1<<i):r.flags&~(1<<i);
   if(!(r.flags&1))r.flags&=80;
   if(!(r.flags&2))r.flags&=~132;
   if(!(r.flags&64))r.flags&=~128;
   $('Flags').querySelectorAll('input').forEach((input,j)=>input.checked=!!(r.flags&(1<<j)));
   changed();refresh();
  });
  label.append(c,title);$('Flags').append(label);
 });
 $('Scopes').replaceChildren();
 for(const id of [2,6,3,4,5,1]){
  const row=node('div',null,'cp-grid');
  const label=node('label',null,'cp-recipient form-switch');
  const select=id===1?null:node('select',null,'form-select');
  const input=toggle('السماح بمراسلة '+roles[id],r.scopes[id-1]>0,checked=>{
   r.scopes[id-1]=checked?(select?Number(select.value):1):0;
   changed();refresh();
  });
  input.id='cpAllow'+id;
  input.setAttribute('role','switch');
  label.append(input,roles[id]);row.append(label);
  if(select){
   select.id='cpScope'+id;
   select.setAttribute('aria-label','نطاق مراسلة '+roles[id]);
   input.setAttribute('aria-controls',select.id);
   for(const n of ranges[id])select.add(new Option(scope[n],n));
   if(ranges[id].includes(r.scopes[id-1]))select.value=r.scopes[id-1];
   select.onchange=()=>{r.scopes[id-1]=Number(select.value);changed();refresh()};
   row.append(select);
  }
  $('Scopes').append(row);
 }
 $('Filter').value='';
 filterAccounts();refresh();
}
function filterAccounts(){
 const q=$('Filter').value.trim().toLowerCase();
 const choices=people.filter(p=>p.Type===role&&[p.FullName_Ar,p.Branch,p.Dept,p.ShiftName].join(' ').toLowerCase().includes(q));
 $('Person').replaceChildren(...choices.map(p=>new Option(p.FullName_Ar+' · '+(p.Branch||'—'),p.ID)));
 $('Person').disabled=!choices.length;
 $('Search').value='';
}
function list(){
 const q=$('Search').value.trim().toLowerCase(),rows=results.filter(p=>[p.FullName_Ar,p.Branch,roles[p.Type]].join(' ').toLowerCase().includes(q));
 $('Results').replaceChildren();
 if(!rows.length){$('Results').textContent=q?'لا توجد نتائج مطابقة.':'لا يوجد مستلمون متاحون.';return}
 rows.forEach(p=>{
  const row=node('div',null,'py-2 border-bottom');
  row.append(node('div',p.FullName_Ar,'fw-semibold'),node('small',[roles[p.Type],p.Branch].filter(Boolean).join(' · '),'text-muted'));
  $('Results').append(row);
 });
}
async function preview(){
 const id=++ticket,p=people.find(p=>p.ID===+$('Person').value);
 results=[];$('Results').replaceChildren();$('Search').disabled=true;
 $('Org').textContent=p?[p.Branch,p.Dept,p.ShiftName].filter(Boolean).join(' · '):'';
 $('Total').textContent=!p?($('Filter').value?'لا توجد حسابات مطابقة':'لا توجد حسابات فعالة لهذا الدور'):!(current().flags&1)?'الإنشاء غير متاح':'جارٍ التحقق…';
 if(!p||!(current().flags&1))return;
 if(!current().scopes.some(Boolean)){$('Total').textContent='لا توجد أدوار متاحة';return}
 try{
  const rows=await api('preview',{source:p.ID,config:JSON.stringify(draft)});
  if(id!==ticket)return;
  results=rows;$('Total').textContent=rows.length+' مستلم';$('Search').disabled=false;list();
 }catch(e){if(id===ticket)$('Total').textContent=e.message}
}
function alerts(){
 $('Events').replaceChildren();
 events.forEach((name,i)=>{
  const row=node('div',null,'cp-notice');row.append(node('span',name));
  ['المنشئ','المستلم'].forEach((party,j)=>{
   const bit=1<<(i*2+j),cell=node('div',null,'form-switch');
   if(!i&&!j)cell.textContent='—';
   else cell.append(toggle(name+' · '+party,!!(draft.notices&bit),value=>{
    draft.notices=value?draft.notices|bit:draft.notices&~bit;changed();
   }));
   row.append(cell);
  });
  $('Events').append(row);
 });
}
function render(){renderRole();alerts();state()}
async function audit(){
 const selected=brand;$('Log').textContent='جارٍ التحميل…';
 const records=await api('audit');if(brand!==selected)return;
 $('Log').textContent=records.length?'':'لم تُسجّل تغييرات بعد.';
 records.forEach(h=>{
  const a=JSON.parse(h.BeforeJson),b=JSON.parse(h.AfterJson),box=node('details',null,'border-bottom');
  const from=[...$('Brand').options].find(o=>+o.value===h.SourceBrand);
  box.append(node('summary',[h.FullName_Ar,({save:'تعديل',reset:'استعادة الافتراضيات',copy:'نسخ من '+(from?.text||h.SourceBrand)})[h.Operation],h.Stamp].join(' · '),'fw-semibold'));
  function diff(label,x,y){if(x!==y)box.append(node('p',label+' · من «'+x+'» إلى «'+y+'»','mb-2'))}
  const yn=x=>x?'نعم':'لا';
  a.roles.forEach(r=>{
   const t=b.roles.find(v=>v.id===r.id);
   flags.forEach((label,i)=>diff(roles[r.id]+' · '+label,yn(r.flags&(1<<i)),yn(t.flags&(1<<i))));
   r.scopes.forEach((v,i)=>diff(roles[r.id]+' إلى '+roles[i+1],scopeLabel(i+1,v),scopeLabel(i+1,t.scopes[i])));
  });
  events.forEach((label,i)=>['المنشئ','المستلم'].forEach((party,j)=>{const m=1<<(i*2+j);diff(label+' · '+party,yn(a.notices&m),yn(b.notices&m))}));
  $('Log').append(box);
 });
}
function tab(i){
 pages.forEach((p,j)=>{$(p).hidden=i!==j;const b=$('Nav').children[j];b.className='btn '+(i===j?'btn-primary':'btn-label-secondary');b.setAttribute('aria-pressed',i===j)});
 if(i===2)guard(audit)();
}
async function load(){
 $('Form').disabled=true;const target=+$('Brand').value;
 try{
  const [[data],users]=await Promise.all([api('load',{brand:target}),api('people',{brand:target})]);
  brand=target;people=users;revision=data.Revision;baseline=JSON.parse(data.Config);draft=structuredClone(baseline);
  $('Source').replaceChildren(...[...$('Brand').options].filter(o=>+o.value!==brand).map(o=>new Option(o.text,o.value)));
  $('Copy').disabled=!$('Source').options.length;$('SourceArea').hidden=true;
  changed();render();tab(0);
 }catch(e){$('Brand').value=brand;throw e}finally{$('Form').disabled=!brand}
}
async function importRules(op){
 if(dirty&&!confirm('استبدال التغييرات غير المحفوظة؟'))return;
 const src=op==='copy'?+$('Source').value:0;
 $('Form').disabled=true;
 try{
  const [data]=await api(src?'load':'defaults',{brand:src||brand});
  draft=JSON.parse(data.Config);source=src;operation=op;
  $('SourceArea').hidden=true;render();tab(0);
  message(dirty?'راجع الصلاحيات والتنبيهات ثم اضغط حفظ التغييرات.':'الإعدادات متطابقة.','info');
 }finally{$('Form').disabled=false}
}
$('Copy').onclick=()=>{$('SourceArea').hidden=!$('SourceArea').hidden};
$('ApplyCopy').onclick=guard(()=>importRules('copy'));
$('Reset').onclick=guard(()=>importRules('reset'));
let debounce;
$('Filter').oninput=()=>{filterAccounts();ticket++;results=[];$('Results').replaceChildren();$('Total').textContent='جارٍ التحقق…';$('Org').textContent='';clearTimeout(debounce);debounce=setTimeout(preview,200)};
$('Person').onchange=()=>{$('Search').value='';preview()};$('Search').oninput=list;
$('Cancel').onclick=()=>{draft=structuredClone(baseline);changed();render()};
$('Save').onclick=guard(async()=>{
 const invalid=draft.roles.find(r=>(r.flags&1)&&!r.scopes.some(Boolean));
 if(invalid){role=invalid.id;tab(0);renderRole();message('اختر مستلمًا واحدًا على الأقل لدور '+roles[role]);return}
 if(!dirty||!confirm('تطبيق إعدادات المراسلات على '+$('Brand').selectedOptions[0].text+'؟'))return;
 $('Form').disabled=true;
 try{
  const [row]=await api(operation,{config:JSON.stringify(draft),source});
  baseline=JSON.parse(row.Config);revision=row.Revision;draft=structuredClone(baseline);
  changed();render();message('تم حفظ صلاحيات المراسلات والتنبيهات.','success');
  if(!$('Audit').hidden)await audit();
 }finally{$('Form').disabled=false}
});
$('Brand').onchange=guard(async()=>{if(dirty&&!confirm('تجاهل التعديلات والانتقال إلى علامة أخرى؟')){$('Brand').value=brand;return}await load()});
root.addEventListener('keydown',e=>{if(e.key==='Enter'&&e.target.tagName==='INPUT')e.preventDefault()});
window.addEventListener('beforeunload',e=>{if(dirty){e.preventDefault();e.returnValue=''}});
['الأدوار والمستلمون','التنبيهات','سجل الحركات'].forEach((v,i)=>$('Nav').append(button(v,()=>tab(i))));
guard(async()=>{
 const brands=await api('brands');if(!brands.length)throw Error('لا توجد علامات تجارية فعالة.');
 brands.forEach(b=>$('Brand').add(new Option(b.Title_Ar,b.ID)));
 await load();
})();
})();