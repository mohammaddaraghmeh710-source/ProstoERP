document.addEventListener('DOMContentLoaded', function () {
 'use strict';
 const root=document.getElementById('academy'), q=id=>root.querySelector('#'+id), field=id=>q('ac'+id);
 const titles={
  family:['عائلة وظيفية','ابدأ بتجميع الوظائف المتشابهة مثل الإنتاج أو خدمة العملاء.'],
  job:['مسمى وظيفي','عرّف المسمى مرة واحدة للعلامة، واربطه بعائلة وظيفية.'],
  grade:['درجة وظيفية','حدّد الدرجات للمسميات التي تحتاجها فقط.'],
  branchTypes:['نوع فرع','اختر التصنيف التشغيلي أو الإداري للفروع المرتبطة بهذا النوع.'],
  region:['منطقة','تُحدّد المنطقة عند إضافة الفرع أو تعديله من إدارة الأفرع.'],
  coverage:['ارتباط فرع','اربط الفرع بمنطقة واحدة. حذف الارتباط يبقي الفرع وبياناته.'],
 };
 const editor=bootstrap.Offcanvas.getOrCreateInstance(q('editor')), modal=bootstrap.Modal.getOrCreateInstance(q('confirmArchive'));
 const url=new URL(location.href), brand=q('brand');
 const requested=url.searchParams.get('view');
 const pages={family:'العائلات الوظيفية',job:'المسميات الوظيفية',grade:'الدرجات الوظيفية',branchTypes:'أنواع الأفرع',region:'إدارة المناطق'};
 const page=Object.hasOwn(pages,requested)?requested:'family';
 const typesPage=page==='branchTypes';
 q('areaLink').textContent='إدارة النظام';q('areaLink').href='/Modules/Users/ManageUsers.aspx';
 if(typesPage)q('associationLabel').textContent='التصنيف التنظيمي';
 const scopeOf=r=>data.scope.filter(x=>x.TypeID===r?.ID).map(x=>x.BrandID);
 const picked=()=>Array.from(q('typeBrands').querySelectorAll('input:checked'),x=>x.value);
 function scopeEditor(r){
  const ids=scopeOf(r);
  q('typeScope').hidden=false;
  field('All').checked=!r||r.AllBrands;
  field('Selected').checked=!field('All').checked;
  q('typeBrands').replaceChildren();
  for(const b of data.brands.filter(x=>x.Active||ids.includes(x.ID))){
   const label=make('label','form-check mb-0'),input=make('input','form-check-input');
   input.type='checkbox';input.value=b.ID;input.checked=ids.includes(b.ID);
   label.append(input,make('span','form-check-label',b.NameAr+(b.Active?'':' (موقوفة)')));
   q('typeBrands').append(label);
  }
  field('All').onchange=field('Selected').onchange=()=>{q('typeBrands').hidden=field('All').checked;};
  field('All').onchange();
 }
 const table=jQuery(q('ERPTable')).DataTable();
 let data, current, mode, busy=false;
 const make=(tag,cls,label)=>{
  const node=document.createElement(tag);node.className=cls||'';
  if(label!=null)node.textContent=label;
  return node;
 };
 function message(id,text,error=true){
  q(id).replaceChildren();
  if(text)q(id).append(make('div','alert '+(error?'alert-danger':'alert-success'),text));
 }
 async function api(payload){
  const response=await fetch('Data.aspx',{method:'POST',headers:{'X-Academy':root.dataset.token},body:new URLSearchParams(payload)});
  if(!response.headers.get('content-type')?.includes('application/json'))throw Error('أعد تسجيل الدخول ثم حدّث الصفحة.');
  const result=await response.json();
  if(!response.ok||result.error)throw Error(result.error||'تعذر إتمام الطلب.');
  return result;
 }
 const ofType=k=>data.rows.filter(r=>r.Kind===k);
 const find=id=>data.rows.find(r=>r.ID===id);
 const name=r=>r?.Kind==='coverage'?data.branches.find(x=>x.ID===r.BranchID):r;
 const caption=r=>!r?'':r.Kind==='grade'?caption(find(r.ParentID))+' / '+r.NameAr:r.Kind==='job'?find(r.ParentID).NameAr+' / '+r.NameAr:r.NameAr;
 const label=k=>pages[k];
 function metric(title,n,icon,color){
  const wrap=make('div','col-4'), card=make('div','card type-stat-card h-100'),body=make('div','card-body d-flex justify-content-between align-items-start');
  const box=make('div');box.append(make('span','',title),make('div','type-stat-count',n));
  const badge=make('span','badge rounded type-stat-icon bg-label-'+color);badge.append(make('i','bx '+icon));
  body.append(box,badge);card.append(body);wrap.append(card);return wrap;
 }
 function row(r){
  const tr=make('tr'), record=name(r);
  function cell(label,value){
   const td=make('td','',value);td.dataset.title=label;tr.append(td);return td;
  }
  cell('#','').dataset.rowNumber='1';
  const title=cell('الاسم',record?.NameAr||'فرع غير متاح');
  const en=make('small','d-block text-muted',record?.NameEn);en.dir='ltr';title.append(en);
  if(typesPage){
   const ids=scopeOf(r);
   title.append(make('small','text-primary d-block mt-1',r.AllBrands?'جميع العلامات التجارية':data.brands.filter(b=>ids.includes(b.ID)).map(b=>b.NameAr).join('، ')));
  }
  const parent=caption(find(r.ParentID));
  if(typesPage)cell('التصنيف التنظيمي',r.Category===2?'إداري':'تشغيلي').append(make('small','d-block text-muted','الأفرع المرتبطة • '+r.Linked));
  else cell('الارتباط',parent||brand.selectedOptions[0].text);
  cell('الترتيب',r.SortOrder);
  cell('الحالة').append(make('span','badge bg-label-'+(r.Active?'success':'secondary'),r.Active?'فعال':'موقوف'));
  const bar=make('div','type-flex type-row-actions');
  for(const del of [false,true]){
   const btn=make('button','btn btn-icon '+(del?'text-danger':'text-secondary'));
   btn.type='button';btn.title=del?'حذف':'تعديل';btn.setAttribute('aria-label',btn.title+' '+(record?.NameAr||'الارتباط'));
   btn.append(make('i','fa-solid fa-'+(del?'trash-can':'pen-to-square')));
   if(del && r.Kind==='coverage'){
    btn.title='فك الارتباط';
    btn.setAttribute('aria-label','فك ارتباط '+(record?.NameAr||'الفرع')+' بالمنطقة');
    btn.firstChild.className='fa-solid fa-link-slash';
   }
   btn.onclick=()=>{
    if(!del)return edit(r);
    current=r;
    message('delError');
    const unlink=r.Kind==='coverage';
    q('delTitle').textContent=unlink?'فك ارتباط الفرع بالمنطقة':'تأكيد الحذف';
    field('Delete').textContent=unlink?'فك الارتباط':'تأكيد الحذف';
    q('delText').textContent=unlink
     ? 'هل تريد فك ارتباط فرع «'+(record?.NameAr||'غير متاح')+'» بمنطقة «'+parent+'»؟ سيبقى الفرع وجميع أقسامه دون تغيير.'
     : 'هل تريد حذف «'+record.NameAr+'»؟';
    modal.show(btn);
   };
   bar.append(btn);
  }
  cell('الإجراءات').append(bar);return tr;
 }
 const familyFilter=q('gradeFamily'),jobFilter=q('gradeJob'),gradeRows=q('gradeRows');
 function filterOptions(control,records,hint){
  const value=Number(control.value);
  control.replaceChildren(new Option(hint,''),...records.map(r=>new Option(r.NameAr+' — '+r.NameEn+(r.Active?'':' (موقوف)'),r.ID)));
  if(records.some(r=>r.ID===value))control.value=value;
  control.disabled=!records.length;
  window.erpSearchSelect(control);
 }
 function gradeFilters(){
  filterOptions(familyFilter,ofType('family'),'جميع العائلات');
  filterOptions(jobFilter,ofType('job').filter(r=>r.ParentID===Number(familyFilter.value)),familyFilter.value?'اختر المسمى الوظيفي':'اختر العائلة أولًا');
 }
 function showGrades(items,gradeRows=q('gradeRows')){
  const inside=gradeRows.id==='editorGrades';
  const help=q(inside?'editorGradeHelp':'gradeHelp');
  const selected=inside?field('Parent').value:jobFilter.value;
  gradeRows.replaceChildren();
  help.textContent=!selected?'اختر العائلة ثم المسمى لعرض درجاته وترتيبها.':!items.length?'لا توجد درجات لهذا المسمى بعد.':'اضغط على اسم الدرجة لتعديلها. اسحب من المقبض أو استخدم الأسهم لتغيير الترتيب. يُحفظ الترتيب تلقائيًا.';
  if(!selected)return;
  for(const [index,r] of items.entries()){
   const item=make('li','list-group-item d-flex align-items-center flex-wrap gap-2');
   item.dataset.id=r.ID;
   const handle=make('span','grade-grip p-2 text-secondary');
   handle.style.cssText='cursor:grab;touch-action:none;user-select:none';
   handle.title='اسحب لتغيير الترتيب';
   handle.append(make('i','fa-solid fa-grip-vertical'));
   const title=make('button','btn btn-link p-1 text-start d-block flex-grow-1 text-break');
   title.style.cssText='min-width:7rem;flex-basis:7rem;white-space:normal';
   title.type='button';title.onclick=()=>{
    if(inside&&current?.ID===r.ID)return field('Ar').focus();
    if(inside&&editorDraft!==draft()&&!window.confirm('تجاهل التعديلات غير المحفوظة وفتح الدرجة المختارة؟'))return;
    edit(r);
    if(inside)field('Ar').focus();
   };
   if(inside&&r.ID===current?.ID)item.classList.add('bg-label-primary');
   const en=make('small','d-block text-muted',r.NameEn);en.dir='ltr';
   title.append(make('strong','d-block',r.NameAr),en);
   item.append(handle,make('span','badge bg-label-primary',index+1),title,make('span','badge bg-label-'+(r.Active?'success':'secondary'),r.Active?'فعال':'موقوف'));
   const actions=make('div','d-flex align-items-center ms-auto');
   for(const delta of [-1,1]){
    const btn=make('button','btn btn-icon btn-outline-secondary border-0');
    btn.type='button';btn.disabled=!items[index+delta];
    btn.title=(delta<0?'رفع ':'خفض ')+r.NameAr;btn.setAttribute('aria-label',btn.title);
    btn.append(make('i','bx bx-chevron-'+(delta<0?'up':'down')));
    btn.onclick=()=>{
     if(delta<0)item.previousElementSibling.before(item);else item.nextElementSibling.after(item);
     persistGrades(item);
    };
    actions.append(btn);
   }
   if(!inside)actions.append(row(r).querySelector('button.text-danger'));
   item.append(actions);gradeRows.append(item);
  }
 }
 async function persistGrades(item){
  if(busy)return;
  const gradeRows=item.parentElement,inside=gradeRows.id==='editorGrades';
  const help=q(inside?'editorGradeHelp':'gradeHelp');
  const job=inside?field('Parent').value:jobFilter.value;
  const grades=Array.from(gradeRows.children,li=>find(Number(li.dataset.id)));
  const controls=inside?[field('Family'),field('Parent'),field('Save'),field('Sort')]:[brand,familyFilter,jobFilter,q('create')];
  busy=true;gradeRows.inert=true;controls.forEach(s=>s.disabled=true);
  help.textContent='جارٍ حفظ الترتيب…';
  try{
   await api({operation:'orderGrades',brand:data.brand,job,grades:grades.map(r=>r.ID+':'+r.Revision).join(',')});
   grades.forEach((r,i)=>{if(r.SortOrder!==i+1){r.SortOrder=i+1;r.Revision++;}});
   data.rows.sort((a,b)=>a.SortOrder-b.SortOrder);
   render(true);
   if(inside){
    const clean=editorDraft===draft();
    field('Sort').value=current?.ParentID===Number(job)?current.SortOrder:grades.length+1;
    if(clean)editorDraft=draft();
    showGrades(grades,gradeRows);
   }
   help.textContent='تم حفظ الترتيب. اضغط على اسم الدرجة لتعديلها.';
  }catch(e){
   showGrades(ofType('grade').filter(r=>r.ParentID===Number(job)),gradeRows);help.textContent=e.message;
  }finally{
   busy=false;gradeRows.inert=false;controls.forEach(s=>s.disabled=false);
   gradeRows.querySelector('[data-id="'+item.dataset.id+'"] button')?.focus({preventScroll:true});
  }
 }
 let editorDraft;
 const draft=()=>JSON.stringify(['Family','Parent','Ar','En','DescAr','DescEn','Sort'].map(k=>field(k).value).concat(field('Active').checked));
 for(const list of [gradeRows,q('editorGrades')]){
  list.addEventListener('pointerdown',start=>{
   const grip=start.target.closest('.grade-grip');
   if(!grip||busy||!start.isPrimary||start.button!==0)return;
   start.preventDefault();
   const item=grip.closest('li'),next=item.nextElementSibling;
   list.setPointerCapture(start.pointerId);
   list.style.userSelect='none';
   item.classList.add('shadow','border-primary');
   function move(e){
    if(e.pointerId!==start.pointerId||Math.abs(e.clientY-start.clientY)<4)return;
    const target=Array.from(list.children).find(other=>{
     if(other===item)return false;
     const rect=other.getBoundingClientRect();
     return e.clientY<rect.top+rect.height/2;
    })||null;
    if(item.nextElementSibling!==target)list.insertBefore(item,target);
   }
   function finish(e){
    if(e.pointerId!==start.pointerId)return;
    list.removeEventListener('pointermove',move);
    for(const event of ['pointerup','pointercancel','lostpointercapture'])list.removeEventListener(event,finish);
    item.classList.remove('shadow','border-primary');
    list.style.userSelect='';
    if(e.type!=='pointerup'){list.insertBefore(item,next);return;}
    move(e);
    if(item.nextElementSibling!==next)persistGrades(item);
   }
   list.addEventListener('pointermove',move);
   for(const event of ['pointerup','pointercancel','lostpointercapture'])list.addEventListener(event,finish);
  });
 }
 function render(reset){
  q('gradeHint').hidden=page!=='grade';
  if(page==='grade')gradeFilters();
  const kind=page,items=ofType(kind).filter(r=>{
   if(kind==='grade'&&familyFilter.value)return jobFilter.value?r.ParentID===Number(jobFilter.value):find(r.ParentID)?.ParentID===Number(familyFilter.value);
   if(!typesPage)return true;
   const term=q('typeSearch').value.trim().toLowerCase();
   return (!brand.value||r.AllBrands||scopeOf(r).includes(Number(brand.value)))&&[r.NameAr,r.NameEn].some(n=>n.toLowerCase().includes(term));
  });
  q('heading').textContent=q('trail').textContent=label(kind);
  document.title=label(kind)+' | '+q('areaLink').textContent;
  const ordered=kind==='grade'&&!!jobFilter.value;
  q('gradePanel').hidden=kind!=='grade'||(requested==='grade'&&!ordered);
  q('listing').hidden=ordered;
  if(kind==='grade')showGrades(items);
  q('create').replaceChildren(make('i','bx bx-plus me-1'),document.createTextNode('إضافة '+titles[kind][0]));
  const active=items.filter(r=>r.Active).length;
  q('stats').replaceChildren(metric('الإجمالي',items.length,'bx-grid-alt','primary'),metric('فعال',active,'bx-check-circle','success'),metric('موقوف',items.length-active,'bx-pause-circle','warning'));
  if(!ordered){
   q('guide').textContent=titles[kind][1];
   if(reset)table.search('').order([]);
   table.clear().rows.add(items.map(row)).draw(reset).columns.adjust();
  }
  if(typesPage)url.searchParams.delete('brand');else url.searchParams.set('brand',data.brand);url.searchParams.set('view',kind);
  history.replaceState(null,'',url);
 }
 async function load(id,reset=true){
  brand.disabled=q('create').disabled=true;
  try{
   if(typesPage){
    data=await api({operation:'branchTypes',brand:0});
    data.brand=0;data.branches=[];
    const selected=brand.value;
    brand.replaceChildren(new Option('جميع العلامات التجارية',''),...data.brands.filter(b=>b.Active).map(b=>new Option(b.NameAr,b.ID)));
    brand.value=selected;window.erpSearchSelect(brand);
    brand.disabled=false;
    render(reset);q('create').disabled=false;return;
   }
   data=await api({operation:'list',brand:id});
   brand.replaceChildren(...data.brands.map(b=>new Option(b.NameAr,b.ID)));
   brand.value=data.brand;window.erpSearchSelect(brand);
   if(!data.brand){q('listing').hidden=true;q('stats').replaceChildren();message('status','لا توجد علامة فعّالة متاحة.');return;}
   render(reset);brand.disabled=q('create').disabled=false;
  }catch(e){q('gradePanel').hidden=q('listing').hidden=true;q('stats').replaceChildren();message('status',e.message);}
 }
 function gradeLists(record){
  const family=field('Family'), job=field('Parent');
  q('gradePreview').hidden=true;
  family.parentElement.hidden=family.disabled=mode!=='grade';
  if(mode!=='grade')return;
  const selectedJob=record?.ParentID||Number(jobFilter.value);
  const selectedFamily=find(selectedJob)?.ParentID||Number(familyFilter.value);
  function fill(select,rows,selected,hint){
   select.replaceChildren(new Option(hint,'0'));
   for(const row of rows){
    if(row.Active===false&&row.ID!==selected)continue;
    select.add(new Option(row.NameAr+' — '+row.NameEn+(row.Active===false?' (موقوف)':''),row.ID));
   }
   select.value=selected||0;
   window.erpSearchSelect(select);
  }
  function jobs(selected){
   const id=Number(family.value);
   const rows=ofType('job').filter(x=>x.ParentID===id&&(x.Active!==false||x.ID===selected));
   job.disabled=!rows.length;
   fill(job,rows,selected,!id?'اختر العائلة الوظيفية أولًا':rows.length?'اختر المسمى الوظيفي':'لا توجد مسميات فعّالة لهذه العائلة');
   field('Save').disabled=!!id&&!rows.length;
  }
  fill(family,ofType('family'),selectedFamily,'اختر العائلة الوظيفية');
  jobs(selectedJob);
  function suggestOrder(){
   const items=ofType('grade').filter(g=>g.ParentID===Number(job.value));
   if(!record)field('Sort').value=1+Math.max(0,...items.map(g=>g.SortOrder));
   q('gradePreview').hidden=!Number(job.value);
   showGrades(items,q('editorGrades'));
  }
  suggestOrder();
  if(window.jQuery)jQuery(job).off('change.grade').on('change.grade',suggestOrder);
  else job.onchange=suggestOrder;
  const changed=()=>{message('validation');jobs(null);suggestOrder();};
  if(window.jQuery)jQuery(family).on('change.grade',changed);
  else family.onchange=changed;
 }
 function edit(r){
  if(window.jQuery)jQuery([field('Family'),field('Parent')]).off('.grade');
  current=r;mode=r?.Kind||page;
  q('editorTitle').textContent=(r?'تعديل ':'إضافة ')+titles[mode][0];
  field('Category').parentElement.hidden=!typesPage;
  field('Category').value=r?.Category||0;
  if(typesPage)scopeEditor(r);
  q('context').textContent=typesPage?titles[mode][1]:brand.selectedOptions[0].text+' · '+titles[mode][1];
  message('validation');
  function options(key,text,records,selected){
   const select=field(key);select.parentElement.hidden=!text;select.disabled=!text;
   select.labels[0].textContent=text+' *';
   select.replaceChildren(new Option('اختر من القائمة','0'));
   if(!text)return;
   for(const item of records.filter(x=>x.Active!==false||x.ID===selected))
    select.add(new Option(caption(item)+(item.Active===false?' (موقوف)':''),item.ID));
   select.value=selected||0;
  }
  const parent={job:['العائلة الوظيفية','family'],grade:['المسمى الوظيفي','job'],coverage:['المنطقة','region']}[mode];
  options('Parent',parent?.[0],ofType(parent?.[1]),r?.ParentID);
  options('Branch',mode==='coverage'?'الفرع':'',data.branches,r?.BranchID);
  for(const [key,prop] of Object.entries({Ar:'NameAr',En:'NameEn',DescAr:'DescriptionAr',DescEn:'DescriptionEn'})){
   field(key).parentElement.hidden=mode==='coverage'||(typesPage&&key.startsWith('Desc'));field(key).value=r?.[prop]||'';
  }
  field('Sort').value=r?.SortOrder??(Math.max(0,...ofType(mode).map(x=>x.SortOrder))+1);
  field('Active').checked=r?.Active??true;
  const missing=parent&&field('Parent').options.length===1;
  gradeLists(r);
  editorDraft=draft();
  field('Save').disabled=!!missing;
  if(missing){
   message('validation','ابدأ بتعريف '+titles[parent[1]][0]+' فعّال لهذه العلامة.');
   const link=make('a','btn btn-label-primary mb-3','فتح '+label(parent[1]));
   link.href='?view='+parent[1]+'&brand='+data.brand;q('validation').append(link);
  }
  q('editor').querySelectorAll('select').forEach(s=>{if(!s.parentElement.hidden)window.erpSearchSelect(s);});
  editor.show();
 }
 function validate(){
  if(mode==='grade'&&!Number(field('Family').value))return ['Family','اختر العائلة الوظيفية.'];
  if(mode==='grade'&&find(Number(field('Parent').value))?.ParentID!==Number(field('Family').value))return ['Parent','اختر المسمى الوظيفي من العائلة المحددة.'];
  for(const key of ['Parent','Branch']){
   if(!field(key).disabled&&!(Number(field(key).value)>0))return [key,'اختر '+field(key).labels[0].textContent.replace(' *','')+'.'];
  }
  if(mode!=='coverage')for(const key of ['Ar','En','DescAr','DescEn']){
   if(typesPage&&key.startsWith('Desc'))continue;
   const input=field(key);
   if(!(key.endsWith('Ar')?/[ء-ي]/:/[a-zA-Z]/).test(input.value))return [key,'أدخل '+input.labels[0].textContent.replace(' *','')+'.'];
  }
  if(typesPage&&!['1','2'].includes(field('Category').value))return ['Category','اختر التصنيف التنظيمي.'];
  if(typesPage&&field('Selected').checked&&!picked().length)return ['Selected','اختر علامة تجارية واحدة على الأقل.'];
  if(!/^\d+$/.test(field('Sort').value)||!field('Sort').checkValidity())return ['Sort','أدخل ترتيبًا صحيحًا يبدأ من صفر.'];
 }
 async function save(remove){
  if(busy)return;
  const error=remove?'delError':'validation';
  message(error);
  if(!remove){
   const issue=validate();
   if(issue){message(error,issue[1]);field(issue[0]).focus();q('validation').scrollIntoView({block:'nearest'});return;}
  }
  const record=current,kind=remove?record.Kind:mode;
  const payload={operation:remove?'archive':'save',kind,brand:data.brand,ID:record?.ID||0,Revision:record?.Revision||0,active:field('Active').checked?'1':'0'};
  for(const key of ['Parent','Branch','Sort','Ar','En','DescAr','DescEn'])payload[key]=remove?'0':field(key).value.trim()||'0';
  if(typesPage){
   payload.Category=remove?0:field('Category').value;
   payload.access=field('All').checked?'all':'selected';
   payload.brandIds=field('All').checked?'':picked().join(',');
  }
  const btn=field(remove?'Delete':'Save');
  busy=btn.disabled=true;
  try{
   await api(payload);
   busy=false;
   (remove?modal:editor).hide();
   message('status',remove?(kind==='coverage'?'تم فك الارتباط. بقي الفرع وأقسامه دون تغيير.':'تم الحذف بنجاح.'):'تم حفظ البيانات بنجاح.',false);
   await load(data.brand,!record);
  }catch(e){message(error,e.message);q(error).scrollIntoView({block:'nearest'});}
  finally{busy=btn.disabled=false;}
 }
 q('editor').addEventListener('hide.bs.offcanvas',e=>{if(busy)e.preventDefault();});
 q('confirmArchive').addEventListener('hide.bs.modal',e=>{if(busy)e.preventDefault();});
 root.addEventListener('keydown',e=>{if(e.key==='Enter'&&e.target.tagName==='INPUT')e.preventDefault();});
 q('create').onclick=()=>edit(null);
 field('Save').onclick=()=>save(false);
 field('Delete').onclick=()=>save(true);
 const listen=(select,fn)=>window.jQuery?jQuery(select).on('change',fn):select.addEventListener('change',fn);
 listen(familyFilter,()=>{jobFilter.value='';message('status');render(true);});
 listen(jobFilter,()=>{message('status');render(true);});
 listen(brand,()=>{message('status');if(typesPage)return render(true);load(brand.value);});
 if(requested==='coverage'){location.replace('/Modules/Branches/ManageBranches.aspx');return;}
 if(requested==='region'||typesPage){
  if(typesPage){
   root.classList.add('branch-types');
   brand.parentElement.className='col-md-4';
   brand.parentElement.parentElement.className='card-body row gx-3 align-items-end type-filters';
   q('typeNameBox').hidden=false;
   q('typeSearch').oninput=()=>{if(data)render(true);};
  }else brand.parentElement.className='col-md-9';
  q('areaLink').textContent='إدارة النظام';
  q('areaLink').href='/Modules/Branches/ManageBranches.aspx';
 }
 if(requested==='grade'){
  const action=q('create').parentElement;
  for(const select of [brand,familyFilter,jobFilter])select.parentElement.className='col-md-6 col-xl-3';
  action.className='col-md-6 col-xl-3 d-flex align-items-end';
  action.before(familyFilter.parentElement,jobFilter.parentElement);
 }
 load(url.searchParams.get('brand')||0);
});

