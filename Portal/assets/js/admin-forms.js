(function () {
 'use strict';
window.erpSearchSelect = function(select) {
 if(!window.jQuery?.fn.select2)return;
 const control=jQuery(select),dir=getComputedStyle(select).direction;
 if(!control.data('select2')){
  control.select2({width:'100%',dir,minimumResultsForSearch:0,
   dropdownParent:jQuery(select.closest('.offcanvas,.modal')||select.parentElement),
   language:{noResults:()=>dir==='rtl'?'لا توجد نتائج مطابقة':'No results found'}
  });
  control.on('select2:open.erpSearch',()=>{
   const input=document.querySelector('.select2-container--open .select2-search__field');
   if(input){
    input.placeholder=dir==='rtl'?'ابحث بالاسم':'Search by name';
    input.setAttribute('aria-label',input.placeholder);
    input.focus();
   }
  });
 }
 control.trigger('change.select2');
};
 const page = location.pathname.split('/'), file = page[3] || '';
 const folder = ['Departments','JobTitles','JobTitle_Items','Users','Users_Types'].find(f=>f.toLowerCase()===(page[2]||'').toLowerCase())||page[2]||'';
 const configNode = () => document.getElementById('systemAdminConfiguration');
 const el = (tag, css, label) => {
  const node = document.createElement(tag);
  if (css) node.className = css;
  if (label != null) node.textContent = label;
  return node;
 };
 const control = name => document.getElementById('ContentPlaceHolder1_' + name);
 const btn = (label, css, run) => {
  const b = el('button', 'btn ' + css, label);
  b.type = 'button'; b.addEventListener('click', run); return b;
 };
 let dirty = false, step = 0, highest = 0, choices = [], editor = false;
 function warn(message) {
  if(!editor&&window.SystemAdministration&&document.querySelector('[data-admin-notice]')){SystemAdministration.notice(message,true);return false;}
  let host = document.querySelector('[data-editor-notice],[data-admin-notice]');
  const main = document.getElementById('erp-main-content');
  if (editor && !main.querySelector('[data-editor-notice]')) {
   host = el('div','mx-3 mt-3'); host.dataset.editorNotice = '1'; main.prepend(host);
  }
  if (!host) return;
  const box = el('div','alert alert-danger',message);
  box.tabIndex = -1; box.setAttribute('role','alert'); host.replaceChildren(box); box.focus();
 }
 function confirmStep(title, text, action, callback) {
  if (document.querySelector('.admin-question[open]')) return;
  const dialog = el('dialog','admin-question');
  dialog.setAttribute('aria-labelledby','adminQuestionTitle');
  const heading = el('h2','h5',title); heading.id = 'adminQuestionTitle';
  const cancel = btn('العودة للنموذج','btn-label-secondary',()=>dialog.close());
  const ok = btn(action,'btn-primary',()=>{dialog.close();callback();});
  const footer = el('div','d-flex flex-wrap gap-2 mt-4');
  footer.append(ok,cancel); dialog.append(heading,el('p','mb-0',text),footer);
  document.body.append(dialog);
  dialog.addEventListener('close',()=>dialog.remove(),{once:true});
  dialog.showModal(); cancel.focus();
 }
 let scopeDraft=null;
 function scopePicker() {
  const scope = {Departments:['ddlBranch','الفرع','الأفرع'],JobTitles:['ddlDepartment','القسم','الأقسام'],JobTitle_Items:['ddlJobTitle','المحطة','المحطات']}[folder];
  if (!scope || !/^Add/i.test(file)) return;
  const source=control(scope[0]), save=control(folder==='JobTitle_Items'?'btnSaveAll':'btnSave');
  if (!save || !source || !control('ddlBrand')) return;
  const old=document.querySelector('.admin-scope');
  if (old && old.source===source && old.save===save && old.rows===choices) return;
  if (old) old.remove();
  const block=el('fieldset','admin-scope border rounded p-3 my-3');
  block.source=source;block.save=save;block.rows=choices;
  const ids=el('input');ids.type='hidden';ids.name='adminScopeIds';
  const options=el('div','d-flex flex-wrap gap-3');
  const preview=el('div','admin-targets mt-2'), count=el('div','text-primary small mt-2');
  count.setAttribute('role','status');
  function option(node,text) {
   const label=el('label','d-inline-flex align-items-center gap-2 mb-0');label.append(node,document.createTextNode(text));return label;
  }
  const group=folder==='Departments'?'الأفرع الفعالة':'الجهات الفعالة المطابقة للاسم';
  const modes=[['one',scope[1]+' المحدد فقط'],['all','كل '+group+' ضمن العلامة'],['pick','تحديد '+scope[2]+' يدويًا']];
  modes.forEach(([key,label])=>{
   const input=el('input','form-check-input'); input.type='radio'; input.name='adminScopeMode';
   input.value=key;input.checked=key==='one';options.append(option(input,label));
  });
  block.append(el('legend','float-none w-auto fs-6 fw-semibold px-1','نطاق الحفظ'),options,count,preview,ids);
  save.parentElement.before(block);
  const previous=scopeDraft?.brand===control('ddlBrand').value&&scopeDraft?.source===source.value?scopeDraft:null;
  if(previous){
   const mode=options.querySelector('input[value="'+previous.mode+'"]');
   if(mode)mode.checked=true;
  }
  function sync(restore) {
   const selected=choices.find(r=>r.ID===Number(source.value));
   const mode=options.querySelector(':checked').value;
   const rows=selected?choices.filter(r=>mode==='one'?r.ID===selected.ID:folder==='Departments'||r.Name.trim()===selected.Name.trim()):[];
   preview.replaceChildren();preview.hidden=mode==='one';
   function update(){
    const picked=mode==='pick'?Array.from(preview.querySelectorAll(':checked'),x=>Number(x.value)):rows.map(x=>x.ID);
    ids.value=picked.join(',');
    scopeDraft=selected?{brand:control('ddlBrand').value,source:source.value,mode,picked}:null;
    count.textContent=selected?control('ddlBrand').selectedOptions[0].text+' · عدد الجهات المحددة '+picked.length:'اختر '+scope[1]+' لتحديد نطاق الحفظ.';
   }
   if(mode!=='one')rows.forEach(r=>{
    if(mode==='pick'){
     const check=el('input','form-check-input');check.type='checkbox';check.value=r.ID;check.checked=restore===previous&&previous?previous.picked.includes(r.ID):r.ID===selected.ID;
     check.addEventListener('change',update);preview.append(option(check,r.Caption));
    }else preview.append(el('div','small',r.Caption));
   });
   update();
  }
  options.addEventListener('change',sync);
  if(window.jQuery)jQuery(source).off('change.adminScope').on('change.adminScope',sync);
  else source.addEventListener('change',sync);
  sync(previous);
  let approved=false;
  if(save._adminScope)save.removeEventListener('click',save._adminScope,true);
  save._adminScope=function(e){
   if(approved)return;
   if(!ids.value){e.preventDefault();e.stopImmediatePropagation();warn('اختر جهة فعّالة واحدة على الأقل.');return;}
   if(options.querySelector(':checked').value==='one')return;
   e.preventDefault();e.stopImmediatePropagation();
   const snapshot=ids.value;
   const names=choices.filter(row=>snapshot.split(',').includes(String(row.ID))).map(row=>row.Caption);
   confirmStep('مراجعة نطاق الحفظ',count.textContent+' — '+names.join('، '),'تأكيد الحفظ',()=>{
    if(snapshot!==ids.value||!save.isConnected)return;
    approved=true;try{save.click();}finally{approved=false;}
   });
  };
  save.addEventListener('click',save._adminScope,true);
 }
 function careerFields(main){
  const dom=control('careerData'),box=main.querySelector('[data-career-fields]');
  if(!dom||!box)return ()=>true;
  const data=JSON.parse(dom.value),original=data.history[0],seed=data.posted.ID!=null?data.posted:original||{};
  const currentBrand=control('ddlBrand'),department=Number(control('ddlDepartment')?.value);
  const fields=el('div','row g-3'),msg=el('div','small text-muted mt-2');
  msg.setAttribute('role','status');
  box.append(el('h6','mb-3','تحديد الوظيفة والدرجة'),fields,msg);
  function input(key,label,type){
   const col=el('div','col-sm-6 col-lg-3'),caption=el('label','form-label',label+' *');
   const item=el(type?'input':'select',type?'form-control':'form-select');
   if(type)item.type=type;
   item.name='career'+key;item.id='ContentPlaceHolder1_'+item.name;
   item.setAttribute('aria-required','true');caption.htmlFor=item.id;
   col.append(caption,item);fields.append(col);return item;
  }
  function fill(select,items,placeholder,value){
   select.replaceChildren(new Option(placeholder,''),...items.map(r=>new Option(r.NameAr,r.ID)));
   select.value=items.some(x=>x.ID===Number(value))?value:'';
   if(window.jQuery?.fn.select2&&jQuery(select).data('select2'))jQuery(select).trigger('change.select2');
  }
  const brand=input('Brand','العلامة الوظيفية'),family=input('Family','العائلة الوظيفية'),job=input('Job','المسمى الوظيفي'),grade=input('Grade','الدرجة الوظيفية'),date=input('Started','تاريخ استلام الوظيفة','date');
  const version=el('input');version.type='hidden';version.name='careerPrevious';version.value=seed.ID??0;box.append(version);
  fill(brand,data.brands,'اختر العلامة',currentBrand?currentBrand.value:seed.BrandID);
  if(currentBrand)brand.parentElement.hidden=true;else brand.parentElement.className='col-12';
  date.min='1900-01-01';date.max=data.today;date.value=seed.Started||'';
  const rows=kind=>data.rows.filter(r=>r.Kind===kind&&r.BrandID===Number(brand.value));
  const grades=()=>rows('grade');
  const jobs=()=>rows('job').filter(j=>grades().some(g=>g.ParentID===j.ID));
  function refresh(level){
   if(level===0)fill(family,rows('family').filter(f=>jobs().some(j=>j.ParentID===f.ID)),'اختر العائلة',seed.FamilyID);
   if(level<=1)fill(job,jobs().filter(x=>x.ParentID===Number(family.value)),'اختر المسمى',seed.JobID);
   fill(grade,grades().filter(x=>x.ParentID===Number(job.value)),'اختر الدرجة',seed.GradeID);
   msg.textContent=!brand.value?'اختر العلامة التجارية أولًا.':family.options.length===1?'لا توجد وظيفة متاحة لهذا الاختيار. راجع المسميات والدرجات في إدارة النظام.':'اختر العائلة ثم المسمى والدرجة.';
  }
  [brand,family,job].forEach((c,i)=>{
   const change=()=>{refresh(i);dirty=true;};
   if(window.jQuery)jQuery(c).on('change',change);else c.onchange=change;
  });
  refresh(0);
  [brand,family,job,grade].forEach(window.erpSearchSelect);
  if(data.history.length){
   const log=el('details','mt-3');
   log.append(el('summary','text-primary fw-semibold','سجل التغييرات الوظيفية ('+data.history.length+')'));
   data.history.forEach(v=>{
    const row=el('div','py-2 border-bottom');
    row.append(el('strong','d-block',v.JobName+' · '+v.GradeName+' — '+v.Started),el('span','d-block',[v.Branch,v.Dept,v.Station].filter(Boolean).join(' / ')),el('small','text-muted',v.Actor+' · '+new Date(v.Stamp.replace(' ','T')+'Z').toLocaleString('ar-JO-u-nu-latn')));
    log.append(row);
   });
   box.append(log);
  }
  return ()=>{
   const invalid=[brand,family,job,grade,date].find(x=>!x.value||!x.checkValidity());
   if(!invalid)return true;
   warn('حدّد العائلة الوظيفية والمسمى والدرجة وتاريخ استلام الوظيفة قبل المتابعة.');
   (invalid===brand&&currentBrand?currentBrand:invalid).focus();return false;
  };
 }
 function employeeWizard() {
  const save=control('btnSave'), role=control('ddlUserType');
  if(folder!=='Users'||!save||!role||save.dataset.steps)return;
  save.dataset.steps='1';
  const main=role.closest('.card-body'), footer=save.parentElement;
  const career=main.querySelector('[data-career-fields]'),validateCareer=careerFields(main);
  const names=['البيانات الشخصية','البيانات الوظيفية','بيانات الحساب','المراجعة'];
  const groups=[
   ['ddlUserType','txtEmployeeNumber','txtFullNameAr','txtFullNameEn','txtPhone','txtMobile','txtEmail','ddlGender','ddlNationality','hdnUserImage','UserImageUpload','imgUser'],
   ['ddlBrand','ddlBranch','ddlDepartment','ddlJobTitle','ddlShift'],
   ['txtUserName','txtPassword','ddlStatus','cbIsHR','cbIsActive']
  ];
  const sections=groups.map(list=>new Set(list.map(id=>{
   const input=control(id);
   return input && (input.closest('.form-check')||input.closest('[class*="col-"]'));
  }).filter(Boolean)));
  const containers=sections.map((set,index)=>{
   const section=el('section','employee-step');
   const row=el('div','row g-3');
   section.append(el('h6','mb-3',['نوع الموظف وبياناته','موقع العمل','الدخول وحالة الحساب'][index]),row);
   set.forEach(node=>{
    if(node.classList.contains('form-check')){
     const col=el('div','col-sm-6');col.append(node);row.append(col);
    }else{
     if(node.classList.contains('col-md-4'))node.classList.replace('col-md-4','col-sm-6');
     row.append(node);
    }
   });
   const cells=Array.from(row.children);
   if(index===0){
    if(cells.length===1)cells[0].className='col-12';
    for(const c of cells.slice(4,7))c.classList.add('col-lg-4');
   }
   if(index===1){
    const last=cells.length===5?cells.slice(2):cells;
    if(last.length===3)last.forEach(c=>c.classList.add('col-lg-4'));
    if(!cells.length)section.firstChild.hidden=true;
    if(career)section.append(career);
   }
   if(index===2){
    section.classList.add('employee-account');
    const settings=el('div','col-12');
    const switches=el('div','employee-switches');
    for(const cell of cells){
     const input=cell.querySelector('input[type=checkbox]');
     if(!input){
      cell.className='col-12 col-lg-4';
      continue;
     }
     const label=el('label','form-switch employee-switch');
     label.htmlFor=input.id;
     input.className='form-check-input';input.setAttribute('role','switch');
     const hr=input.id.endsWith('_cbIsHR');
     const copy=el('span');
     copy.append(el('strong','d-block',hr?'موظف موارد بشرية':'تفعيل الحساب'),
      el('small','text-muted',hr?'تحديد الموظف ضمن فريق الموارد البشرية.':'السماح للموظف بتسجيل الدخول إلى النظام.'));
     label.append(input,copy);switches.append(label);cell.remove();
    }
    if(switches.childElementCount){
     settings.append(el('h6','mt-2 mb-3','إعدادات الحساب'),switches);row.append(settings);
    }
   }
   for(const label of row.querySelectorAll('label.form-label')){
    const block=label.parentElement,field=block.querySelector('input:not([type=hidden]),select');
    if(field&&field.id&&!label.htmlFor)label.htmlFor=field.id;
    if(field&&Array.from(window.Page_Validators||[]).some(v=>v.controltovalidate===field.id&&v.validationGroup==='SaveForm'&&v.enabled!==false)&&!label.textContent.includes('*')){
     label.append(el('span','text-danger',' *'));field.setAttribute('aria-required','true');
    }
   }
   footer.before(section);
   return section;
  });
  main.querySelectorAll('.row:empty').forEach(n=>n.hidden=true);
  const steps=el('nav','admin-steps');steps.setAttribute('aria-label','خطوات بيانات الموظف');
  const review=el('section','employee-review');
  let photo;
  function previewPhoto(file){
   if(!file||!/^image\/(jpeg|png)$/i.test(file.type))return;
   if(photo)URL.revokeObjectURL(photo);
   photo=URL.createObjectURL(file);
  }
  main.addEventListener('change',e=>{
   if(e.target.type==='file')previewPhoto(e.target.files?.[0]);
  },true);
  main.addEventListener('drop',e=>{
   if(e.target.closest('.ajax__fileupload'))previewPhoto(e.dataTransfer?.files?.[0]);
  },true);
  window.addEventListener('pagehide',()=>{if(photo)URL.revokeObjectURL(photo);},{once:true});
  main.querySelectorAll('h6.fw-normal').forEach(h=>h.hidden=true);
  main.prepend(steps);footer.before(review);
  Array.from(main.children).forEach(x=>{if(x.matches('.row')&&!x.querySelector('input,select,textarea,button'))x.hidden=true;});
  function summary(){
   review.replaceChildren();
   const labels={ddlUserType:'نوع الموظف',txtFullNameAr:'الاسم بالعربية',txtFullNameEn:'الاسم بالإنجليزية',txtPhone:'الهاتف',txtMobile:'الجوال',txtEmail:'البريد الإلكتروني',ddlGender:'الجنس',ddlNationality:'الجنسية',txtEmployeeNumber:'الرقم الوظيفي',ddlBrand:'العلامة التجارية',ddlBranch:'الفرع',ddlDepartment:'القسم',ddlJobTitle:'المحطة التعريفية',ddlShift:'الوردية',careerBrand:'العلامة الوظيفية',careerFamily:'العائلة الوظيفية',careerJob:'المسمى الوظيفي',careerGrade:'الدرجة الوظيفية',careerStarted:'تاريخ استلام الوظيفة',txtUserName:'اسم المستخدم',ddlStatus:'حالة الموظف',cbIsHR:'موظف موارد بشرية',cbIsActive:'حساب فعّال'};
   function value(key){
    const x=control(key);
    if(!x)return '';
    if(x.type==='checkbox')return x.checked?'نعم':'لا';
    return x.tagName==='SELECT'?(x.value?x.selectedOptions[0]?.text:''):x.value.trim();
   }
   const profile=el('header','employee-profile d-flex align-items-center gap-3 p-3 rounded mb-3');
   const avatar=el('div','employee-photo rounded-circle');
   const src=photo||control('imgUser')?.getAttribute('src');
   function fallback(){
    avatar.replaceChildren(el('i','bx bx-user fs-2'));
   }
   if(src){
    const img=el('img');img.alt='صورة الموظف';img.onerror=fallback;img.src=src;
    avatar.append(img);
   }else fallback();
   const identity=el('div','text-break');
   identity.append(el('h5','mb-1',value('txtFullNameAr')||value('txtUserName')));
   if(value('txtFullNameEn'))identity.append(el('div','text-muted mb-1',value('txtFullNameEn')));
   const brief=[value('txtEmployeeNumber')&&'#'+value('txtEmployeeNumber'),value('careerJob'),value('careerGrade')].filter(Boolean);
   identity.append(el('div','text-primary fw-semibold',brief.join(' · ')));
   profile.append(avatar,identity);review.append(profile);
   const grid=el('div','row g-3');
   function panel(title,icon,keys){
    const list=el('dl','mb-0');
    for(const key of keys){
     if(!control(key)||(key==='careerBrand'&&control('ddlBrand')))continue;
     const line=el('div','employee-detail');
     const val=value(key);
     const detail=el('dd','mb-0 text-break',val||'—');
     detail.dir='auto';
     if(control(key).type==='checkbox'){
      detail.replaceChildren(el('span',control(key).checked?'badge bg-label-success':'badge bg-label-secondary',val));
     }
     line.append(el('dt','text-muted fw-normal',labels[key]),detail);list.append(line);
    }
    if(!list.childElementCount)return;
    const col=el('div','col-12 col-lg-6'),box=el('section','border rounded p-3 h-100');
    const heading=el('h6','d-flex align-items-center gap-2 mb-2');
    const glyph=el('i','bx text-primary '+icon);glyph.setAttribute('aria-hidden','true');
    heading.append(glyph,title);box.append(heading,list);col.append(box);grid.append(col);
   }
   panel('البيانات الشخصية والتواصل','bx-user',['ddlGender','ddlNationality','txtMobile','txtPhone','txtEmail']);
   panel('موقع العمل','bx-map',['ddlBrand','careerBrand','ddlBranch','ddlDepartment','ddlJobTitle','ddlShift']);
   panel('البيانات الوظيفية','bx-briefcase',['ddlUserType','careerFamily','careerJob','careerGrade','careerStarted']);
   panel('بيانات الحساب','bx-lock-alt',['txtUserName','ddlStatus','cbIsHR','cbIsActive']);
   review.append(grid);
  }
  const prev=btn('السابق','btn-label-secondary',()=>show(step-1,true));
  const next=btn('التالي','btn-primary',()=>go(step+1));
  save.before(prev,next);
  function go(index) {
   if(index>step){
    let valid=true;
    for(const v of Array.from(window.Page_Validators||[])){
     const target=document.getElementById(v.controltovalidate);
     if(target&&v.validationGroup==='SaveForm'&&Array.from(sections[step]).some(c=>c.contains(target))){
      window.ValidatorValidate(v,'SaveForm');if(!v.isvalid)valid=false;
     }
    }
    if(step===1&&valid&&!validateCareer())return;
    if(!role.value||!valid){warn('أكمل الحقول المطلوبة في هذه الخطوة.');return;}
   }
   show(index,true);
  }
  function show(index,focus){
   if(index<0||index>3)return;
   step=index;highest=Math.max(highest,step);
   if(focus)document.querySelector('[data-editor-notice]')?.replaceChildren();
   containers.forEach((section,i)=>section.hidden=i!==step);
   if(career)career.hidden=step!==1;
   steps.replaceChildren();
   names.forEach((name,i)=>{
    const item=btn(name,i===step?'btn-primary':'btn-label-secondary',()=>go(i));
    const icon=el('i','bx '+['bx-user','bx-briefcase','bx-lock-alt','bx-check-circle'][i]);
    icon.setAttribute('aria-hidden','true');
    item.replaceChildren(icon,el('span','step-title',name),el('span','step-short',['الشخصية','الوظيفة','الحساب','المراجعة'][i]));
    item.setAttribute('aria-label',(i+1)+' – '+name);
    item.disabled=i>Math.min(highest,step+1);if(i===step)item.setAttribute('aria-current','step');steps.append(item);
   });
   review.hidden=step!==3;if(step===3)summary();
   prev.hidden=step===0;next.hidden=step===3;save.hidden=step!==3;
   if(focus){steps.querySelector('[aria-current]').focus();steps.scrollIntoView({block:'start'});}
  }
  if(!role.value){step=0;highest=0;}
  show(step,false);
  save.addEventListener('click',e=>{
   if(step!==3){e.preventDefault();e.stopImmediatePropagation();go(step+1);return;}
   if(!validateCareer()){e.preventDefault();e.stopImmediatePropagation();show(1,false);return;}
   if(window.Page_ClientValidate&&!window.Page_ClientValidate('SaveForm')){
    e.preventDefault();e.stopImmediatePropagation();
    const invalid=Array.from(window.Page_Validators||[]).find(v=>!v.isvalid);
    const target=invalid&&document.getElementById(invalid.controltovalidate);
    const index=sections.findIndex(set=>Array.from(set).some(c=>target&&c.contains(target)));
    show(Math.max(0,index),true);warn('راجع الحقول المطلوبة قبل الحفظ.');
   }
  },true);
 }
 function styleUploaders(main) {
  const english=document.documentElement.lang?.toLowerCase().startsWith('en')&&document.documentElement.dir==='ltr';
  main.querySelectorAll('input[type=file][data-pending-list],input[type=file]#contentImage').forEach(input=>{
   if(input.closest('.admin-upload'))return;
   const zone=el('div','admin-upload');
   const hint=el('span','d-block text-center p-3',english?'Drop files here or choose from your device':'اسحب الملف هنا أو اختره من الجهاز');
   const action=el('span','btn btn-primary w-100',english?(input.multiple?'Choose files':'Choose file'):(input.multiple?'اختيار ملفات':'اختيار ملف'));
   hint.setAttribute('aria-hidden','true');action.setAttribute('aria-hidden','true');
   input.before(zone);zone.append(hint,action,input);
   // The guide has its own sortable list. News shows the selected file next to its preview.
   if(!input.dataset.pendingList){
    const status=el('span','small text-muted d-block text-break');
    status.setAttribute('role','status');status.dir='auto';zone.append(status);
    const showFile=()=>{status.textContent=input.files[0]?.name||'';};
    input.addEventListener('change',showFile);
    input.closest('.offcanvas')?.addEventListener('show.bs.offcanvas',showFile);
   }
  });
 }
 function init() {
  const cfg=configNode()?JSON.parse(configNode().textContent):null;
  editor=!!cfg?.editor;
  const main=document.getElementById('erp-main-content');
  if(!main)return;
  if(!cfg && !['SupportDesk','SystemGuides','News','Correspondence','HR','Information_Pages'].some(n=>n.toLowerCase()===folder.toLowerCase()))return;
  document.body.classList.add('admin-theme');
  if(folder.toLowerCase()!=='correspondence')document.body.classList.add('admin-feedback');
  styleUploaders(main);

  // Web Forms puts CssClass on a generated span, while the template expects the input.
  main.querySelectorAll('label.switch > span.switch-input > input[type=checkbox]').forEach(input=>{
   const wrapper=input.parentNode;
   input.classList.add('switch-input');
   wrapper.replaceWith(input);
  });

  main.querySelectorAll('#contentEditor [data-editor-save],#categoryEditor [id$=saveCategoryButton],#sectionEditor #saveSection')
   .forEach(save=>save.parentElement.classList.add('admin-footer'));
  if(!editor)return;
  const save=control('btnSave')||control('btnSaveAll');
  if(save && !cfg.special){
   const footer=save.parentElement;
   footer.classList.add('admin-footer');
   const cancel=control('btnCancel')||footer.querySelector('[data-admin-cancel]');
   if(cancel){
    cancel.dataset.adminCancel='1';
    if(cancel.tagName==='INPUT')cancel.value='إلغاء';else cancel.textContent='إلغاء';
   }
   if(folder==='Users_Types')main.querySelectorAll('.card-header').forEach(n=>n.hidden=true);
   if(folder==='Users')employeeWizard();
   scopePicker();
  }
  if(cfg.special==='integration'){
   [[control('btnSave'),'يحفظ إعدادات الربط فقط.'],[control('btnSaveEmail'),'يحفظ إعدادات البريد فقط.']].forEach(([b,label])=>{
    if(b&&!b.dataset.label){b.dataset.label='1';b.after(el('small','text-muted d-block mt-1',label));}
   });
  }
  main.querySelectorAll('.ajax__fileupload').forEach(u=>{
   const auto=u.querySelector('.ajax__fileupload_topFileStatus');
   if(auto && /اختر الملف ثم/.test(auto.textContent)&&folder==='Users')auto.textContent='يبدأ الرفع تلقائيًا عند اختيار الصورة.';
  });
  main.querySelectorAll('input,select,textarea').forEach(field=>{
   const label=field.closest('[class*="col-"]')?.querySelector('label.form-label');
   if(field.id&&label&&!label.htmlFor&&field.type!=='hidden')label.htmlFor=field.id;
  });
 }
 function history(rows) {
  const dialog=el('dialog','admin-question admin-history');
  const title=el('h2','h5','سجل الحركات');title.id='adminHistoryTitle';dialog.setAttribute('aria-labelledby',title.id);
  dialog.append(title,el('p','text-muted','آخر 100 حركة مسجّلة في هذه الجزئية'));
  const actions={create:'إضافة',edit:'تعديل',delete:'حذف',activate:'تفعيل',deactivate:'إيقاف'};
  if(!rows.length)dialog.append(el('p','','لا توجد حركات مسجّلة بعد.'));
  rows.forEach(r=>{
   const item=el('div','border-top py-2 d-flex gap-2 flex-wrap align-items-center');
   const date=el('time','small text-muted ms-auto',new Date(r.when).toLocaleString('ar-JO-u-nu-latn'));
   item.append(el('span','badge bg-label-primary',actions[r.action]||r.action),el('strong','','السجل '+r.id),el('span','',r.actor),date);
   dialog.append(item);
  });
  dialog.append(btn('إغلاق','btn-label-secondary mt-3',()=>dialog.close()));
  document.body.append(dialog);dialog.addEventListener('close',()=>dialog.remove(),{once:true});dialog.showModal();
 }
 function changed(e){
  const t=e.target;
  if(!e.isTrusted&&e.type==='input')return;
  if(!t.matches('select,textarea,input:not([type=hidden]),[contenteditable=true]')||t.closest('.select2-search'))return;
  if(editor && t.closest('#erp-main-content'))dirty=true;
  const pane=t.closest('#contentEditor,#sectionEditor,#categoryEditor,#supportCatalogEditor');
  if(pane?.classList.contains('show') && (e.isTrusted || e.type.startsWith('select2:')))pane.dataset.adminDirty='1';

 }

 // Guard user-initiated closes. Successful saves and replacing a form must still be able to finish.
 document.addEventListener('hide.bs.offcanvas',e=>{
  const pane=e.target;
  if(e.defaultPrevented||!pane.matches('#contentEditor,#sectionEditor,#categoryEditor,#supportCatalogEditor'))return;
  if(pane.dataset.adminAllowClose==='1'){delete pane.dataset.adminAllowClose;return;}
  if(pane.dataset.adminDirty!=='1'&&!window.guideEditor?.hasChanges?.(pane))return;
  e.preventDefault();
  requestAnimationFrame(()=>confirmStep('تجاهل التغييرات؟','لم تُحفظ تعديلاتك بعد. يمكنك العودة لمتابعة العمل.','تجاهل التغييرات',()=>{
   delete pane.dataset.adminDirty;
   pane.dataset.adminAllowClose="1";
   window.bootstrap.Offcanvas.getOrCreateInstance(pane).hide();
  }));
 });
 document.addEventListener('hidden.bs.offcanvas',e=>{delete e.target.dataset.adminDirty;delete e.target.dataset.adminAllowClose;});
 document.addEventListener('input',changed,true);
 document.addEventListener('change',changed,true);
 document.addEventListener('error',e=>{
  if(e.target.matches?.('img[data-employee-avatar]')){
   const icon=el('span','admin-avatar bx bx-user');icon.setAttribute('role','img');icon.setAttribute('aria-label','صورة افتراضية');e.target.replaceWith(icon);
  }
 },true);
 document.addEventListener('DOMContentLoaded',()=>{
  init();
  document.querySelectorAll('img[data-employee-avatar]').forEach(img=>{if(img.complete&&!img.naturalWidth)img.dispatchEvent(new Event('error'));});
  if(window.jQuery)jQuery(document).on('select2:select select2:clear',function(e){changed(e);});
  if(window.Sys?.WebForms)Sys.WebForms.PageRequestManager.getInstance().add_endRequest(()=>init());
 });
 window.AdminForms={init,warn,history,targets(rows){choices=rows;scopePicker();},dirty:()=>dirty,
  discard(callback){confirmStep('تجاهل التغييرات؟','لم تُحفظ تعديلاتك بعد. يمكنك العودة لمتابعة العمل.','تجاهل التغييرات',callback);}
 };
})();
