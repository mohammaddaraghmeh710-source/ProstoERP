document.addEventListener('DOMContentLoaded',()=>{
 const q=id=>document.getElementById(id),fields=q('placementFields'),list=q('placeList'),search=q('placeSearch');
 const selects=Array.from({length:6},(_,i)=>q('place'+i));
 const [brand,branch,dept,family,job,grade]=selects;
 const modal=bootstrap.Modal.getOrCreateInstance(q('placementReview'));
 const picked=new Set();
 let data,people=[],pending=false;
 const el=(tag,css,text)=>{const n=document.createElement(tag);n.className=css;n.textContent=text;return n;};
 function message(msg,ok=false){
  q('placementStatus').replaceChildren();
  if(msg){q('placementStatus').append(el('div','alert '+(ok?'alert-success':'alert-danger'),msg));q('placementStatus').focus();}
 }
 async function api(operation,params={}){
  const r=await fetch('Data.aspx',{method:'POST',headers:{'X-Academy':q('placement').dataset.token},body:new URLSearchParams({brand:brand.value||0,operation,...params})});
  if(!r.headers.get('content-type')?.includes('json'))throw Error('أعد تسجيل الدخول ثم حدّث الصفحة.');
  const result=await r.json();
  if(!r.ok||result.error)throw Error(result.error||'تعذر تنفيذ الطلب.');
  return result;
 }
 function fill(select,rows){
  select.replaceChildren(new Option(rows.length?'اختر من القائمة':'لا توجد خيارات متاحة',''),...rows.map(x=>new Option(x.NameAr,x.ID)));
 }
 function show(){
  list.replaceChildren();q('placeCount').textContent=picked.size+' / '+people.length;
  const term=search.value.trim().toLowerCase();
  for(const p of people.filter(p=>[p.NameAr,p.NameEn,p.Num].join(' ').toLowerCase().includes(term))){
   const label=el('label','form-check border-bottom py-2 mb-1',''),box=document.createElement('input');
   box.className='form-check-input';box.type='checkbox';box.checked=picked.has(p.ID);
   box.onchange=()=>{if(box.checked)picked.add(p.ID);else picked.delete(p.ID);q('placeCount').textContent=picked.size+' / '+people.length;};
   label.append(box,el('span','form-check-label',p.Num+' · '+p.NameAr));list.append(label);
  }
  if(!list.childElementCount)list.append(el('p','text-muted',!dept.value?'اختر الفرع والقسم لعرض الموظفين.':term?'لا يوجد تطابق.':'لا يوجد موظفون بانتظار تحديد وظائفهم في هذا القسم.'));
 }
 async function update(index){
  fields.disabled=true;message('');
  try{
   if(index<=2){picked.clear();people=[];search.value='';}
   for(let i=index+1;i<6;i++)fill(selects[i],[]);
   if(index<=0){
    data=await api('list');
    fill(brand,data.brands);brand.value=data.brand;
    fill(branch,data.branches);
   }
   if(index===1)fill(dept,data.departments.filter(x=>x.BranchID===Number(branch.value)));
   if(index===2&&dept.value){
    const result=await api('candidates',{branch:branch.value,dept:dept.value});
    people=result.people;
   }
   const rows=kind=>data.rows.filter(x=>x.Active&&x.Kind===kind);
   const grades=rows('grade');
   const jobs=rows('job').filter(j=>grades.some(g=>g.ParentID===j.ID));
   if(index===2){
    fill(family,rows('family').filter(f=>jobs.some(j=>j.ParentID===f.ID)));
    if(dept.value&&!jobs.length)message('عرّف المسميات والدرجات لهذه العلامة أولًا.');
   }
   if(index===3)fill(job,jobs.filter(j=>j.ParentID===Number(family.value)));
   if(index===4)fill(grade,grades.filter(g=>g.ParentID===Number(job.value)));
  }catch(e){message(e.message);}
  finally{show();fields.disabled=false;selects.forEach(window.erpSearchSelect);}
 }
 selects.slice(0,5).forEach((s,i)=>{
  if(window.jQuery)jQuery(s).on('change',()=>update(i));
  else s.addEventListener('change',()=>update(i));
 });
 search.oninput=show;
 fields.onkeydown=e=>{if(e.key==='Enter')e.preventDefault();};
 q('reviewPlace').onclick=()=>{
  if(!picked.size||selects.some(s=>!s.value)||!q('placeDate').value||!q('placeDate').checkValidity())return message('اختر الموظفين وأكمل بيانات الوظيفة وتاريخ الاستلام.');
  const body=q('reviewBody');
  body.replaceChildren(el('p','fw-semibold',selects.map(s=>s.selectedOptions[0].text).join(' / ')),el('p','',q('placeDate').value+' · عدد الموظفين '+picked.size));
  for(const p of people.filter(x=>picked.has(x.ID)))body.append(el('div','border-top py-2',p.Num+' · '+p.NameAr));
  modal.show();
 };
 q('placementReview').addEventListener('hide.bs.modal',e=>{if(pending)e.preventDefault();});
 q('placeSave').onclick=async()=>{
  if(pending)return;
  pending=q('placeSave').disabled=true;
  try{
   const result=await api('assign',{employees:[...picked].join(','),branch:branch.value,dept:dept.value,family:family.value,job:job.value,grade:grade.value,started:q('placeDate').value});
   pending=false;modal.hide();await update(2);message('تم حفظ الوظيفة والدرجة للموظفين المحددين ('+result.count+').',true);
  }catch(e){pending=false;modal.hide();message(e.message);}
  finally{q('placeSave').disabled=false;}
 };
 update(-1);
});
