jQuery(function () {
 'use strict';
 const $=id=>document.getElementById(id),root=document.querySelector('[data-workflow-root]'),kind=root.dataset.kind,isVacation=kind==='vacation',suffix=isVacation?'Vacation':'Leave';
 const esc=value=>String(value??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
 const boot=JSON.parse($('workflowBootstrap').textContent),data=boot.data;
 const branchNames=Object.fromEntries(data.branches.map(b=>[b.id,b.name])),roles=Object.fromEntries(data.roles.map(r=>[r.id,r.name]));
 const employees=data.employees,typeLabels=Object.fromEntries(data.types.map(t=>[t.id,t.name]));
 const selectedType=new URLSearchParams(location.search).get('type');
 const typeQuery=selectedType?'&type='+encodeURIComponent(selectedType):'';
 const preset=data.types.find(t=>t.id===selectedType);
 const examples=selectedType?data.rows.filter(row=>row.types.includes(selectedType)):data.rows,brandNames=Object.fromEntries(data.brands.map(b=>[b.id,b.name]));
 const roleStep=target=>({kind:'role',target});const hrStep=()=>({kind:'hr',target:'any'});
 const typeName=id=>typeLabels[id]||('نوع غير متاح #'+id);
 const branchName=id=>branchNames[id]||('فرع غير متاح #'+id);
 function searchSelect(select){const field=jQuery(select);if(field.data('select2'))return;field.wrap('<div class="position-relative"></div>');field.select2({width:'100%',dir:getComputedStyle(select).direction,minimumResultsForSearch:0,dropdownParent:field.parent(),placeholder:select.dataset.search,language:{noResults:()=> 'لا توجد نتائج مطابقة',searching:()=> 'جارٍ البحث...'}});field.on('select2:open',()=>{const input=field.parent()[0].querySelector('.select2-search__field');if(input){input.placeholder=select.dataset.search;input.setAttribute('aria-label',select.dataset.search);input.focus();}});}
 function initSearch(container=document){container.querySelectorAll('[data-search]').forEach(searchSelect);}
 const picked=id=>[...$(id).selectedOptions].map(o=>o.value).filter(Boolean);
 const employeeName=id=>employees.find(e=>e.id===id)?.name||'اختر الموظف المحدد';
 const stepText=step=>step.kind==='hr'?'موظف موارد بشرية مخوّل':step.kind==='employee'?employeeName(step.target):roles[step.target]||('نوع مستخدم غير متاح #'+(step.target||''));
 function skipControls(step,r,i){
  if(step.kind==='hr')return '<div class="small mt-2">الاعتماد النهائي إلزامي. عند تعذّر التوجيه يتوقف الطلب وتُنبّه الإدارة.</div>';
  const enabled=step.skipAbsent!==false||step.skipUnavailable||step.skipMissing;
  const key='skip-'+r+'-'+i;
  const field=(name,label,checked,toggle=false)=>'<div class="form-check '+(toggle?'form-switch':'')+' mb-1"><input class="form-check-input" type="checkbox" '+(toggle?'role="switch" aria-controls="'+key+'-options"':'')+' id="'+key+'-'+name+'" data-skip="'+name+'" data-rule="'+r+'" data-step="'+i+'" '+(checked?'checked':'')+'><label class="form-check-label" for="'+key+'-'+name+'">'+label+'</label></div>';
  return '<div class="border-top pt-3 mt-3">'+field('enabled','السماح بتجاوز المرحلة',enabled,true)+
   '<div class="mt-2" id="'+key+'-options" '+(enabled?'':'hidden')+'>'+
   field('skipAbsent','إجازة أو مغادرة معتمدة عند وصول الطلب',step.skipAbsent!==false)+
   field('skipUnavailable','توقف حساب المسؤول أو فقدانه الصلاحية',step.skipUnavailable)+
   (step.kind==='role'?field('skipMissing','عدم تعريف مسؤول للنطاق',step.skipMissing):'')+
   '</div><small class="text-muted">لا تُنقل الطلبات التي وصلت قبل الغياب. يُمنع اعتماد الطلب الشخصي دائمًا.</small></div>';
 }
 function policyLabel(step){
  if(step.kind==='hr')return 'اعتماد نهائي إلزامي';
  const reasons=[];
  if(step.skipAbsent!==false)reasons.push('غياب معتمد عند وصول الطلب');
  if(step.skipUnavailable)reasons.push('فقدان الصلاحية أو إيقاف الحساب');
  if(step.kind==='role'&&step.skipMissing)reasons.push('عدم تعريف مسؤول');
  return reasons.length?'التجاوز عند '+reasons.join('، أو '):'التجاوز غير مفعّل';
 }
 function routeHtml(rule,showPolicy=false){return '<div class="workflow-route"><div class="route-stop"><span class="text-muted small">مقدّم الطلب</span><strong class="d-block">'+esc(roles[rule.role]||'غير محدد')+'</strong></div>'+rule.steps.map((step,index)=>'<div class="route-stop"><span class="text-muted small">الخطوة '+(index+1)+'</span><strong class="d-block">'+esc(stepText(step))+'</strong><small class="text-muted">'+(step.kind==='role'?({'1':'على مستوى النظام','3':'حسب الفرع والوردية','6':'حسب الفرع والقسم'}[step.target]||'حسب الفرع'):step.kind==='employee'?'موظف محدد ضمن العلامة التجارية':'ضمن العلامة التجارية')+'</small>'+(showPolicy?'<small class="d-block mt-1">'+policyLabel(step)+'</small>':'')+'</div>').join('')+'</div>';}
 function modal(title,body){$('workflowModalTitle').textContent=title;$('workflowModalBody').innerHTML=body;bootstrap.Modal.getOrCreateInstance($('workflowModal')).show();}
 function exampleHtml(row){return '<dl class="row"><dt class="col-sm-3">اسم المسار</dt><dd class="col-sm-9">'+esc(row.name)+'</dd><dt class="col-sm-3">الأفرع</dt><dd class="col-sm-9">'+row.branches.map(b=>esc(branchName(b))).join('، ')+'</dd><dt class="col-sm-3">الأنواع المرتبطة</dt><dd class="col-sm-9">'+row.types.map(t=>esc(typeName(t))).join('، ')+'</dd></dl>'+row.rules.map(rule=>'<section class="border rounded p-3 mb-3"><h3 class="h6 mb-3">عندما يكون مقدّم الطلب: '+esc(roles[rule.role])+'</h3>'+routeHtml(rule,true)+'</section>').join('');}
 if(root.dataset.screen==='list'){
  if(selectedType){
   const header=root.querySelector('.card-header'),add=header.querySelector('a[href*="Workflow.aspx"]');
   const label=document.createElement('div');
   label.className='alert alert-primary d-flex align-items-center justify-content-between gap-2 flex-wrap mb-3';
   label.innerHTML='<strong>نوع الطلب — '+esc(typeName(selectedType))+'</strong><a href="Manage'+suffix+'Workflows.aspx">جميع المسارات</a>';
   header.parentElement.before(label);
   if(preset)add.href+='?type='+encodeURIComponent(selectedType);
   else add.hidden=true;
   if(!examples.length) $('workflowEmpty').querySelector('p').textContent=preset?'أضف مسارًا وحدد الأفرع والأدوار المسؤولة عن الموافقة.':'فعّل النوع من إعدادات الأنواع لإضافة مسار.';
  }
  $('workflowBranch').innerHTML='<option value="">جميع الأفرع</option>'+data.branches.map(b=>'<option value="'+b.id+'">'+esc(b.name)+'</option>').join('');
  $('workflowTotal').textContent=examples.length;$('workflowEnabled').textContent=examples.filter(r=>r.active).length;$('workflowDisabled').textContent=examples.filter(r=>!r.active).length;$('workflowBranchTotal').textContent=new Set(examples.flatMap(r=>r.branches)).size;
  initSearch();
  if(new URLSearchParams(location.search).has('saved')){const alert=document.createElement('div');alert.className='alert alert-success';alert.setAttribute('role','status');alert.textContent='تم حفظ المسار بنجاح.';root.querySelector('main').prepend(alert);}
  function render(){const term=$('workflowSearch').value.trim().toLocaleLowerCase('ar'),branch=$('workflowBranch').value,status=$('workflowStatus').value;const rows=examples.filter(row=>(!term||(row.name+' '+row.types.map(typeName).join(' ')).toLocaleLowerCase('ar').includes(term))&&(!branch||row.branches.includes(branch))&&(!status||(status==='active')===row.active));$('workflowRows').innerHTML=rows.map(row=>'<tr><td data-label="اسم المسار"><span><strong>'+esc(row.name)+'</strong><small class="text-muted d-block mt-1">'+esc(brandNames[row.brand]||'علامة غير متاحة')+'</small></span></td><td data-label="الأفرع"><span>'+row.branches.map(b=>'<span class="badge bg-label-secondary branch-tag">'+esc(branchName(b))+'</span>').join('')+'</span></td><td data-label="الأنواع">'+row.types.map(t=>esc(typeName(t))).join('، ')+'</td><td data-label="قواعد مقدّمي الطلب">'+row.rules.length+'</td><td data-label="الحالة"><span class="badge bg-label-'+(row.active?'success':'secondary')+'">'+(row.active?'فعال':'موقوف')+'</span></td><td data-label="الإجراءات"><span class="d-inline-flex gap-1"><button type="button" class="btn btn-sm btn-icon btn-label-primary" data-view="'+row.id+'" aria-label="معاينة المسار '+esc(row.name)+'"><i class="bx bx-show" aria-hidden="true"></i></button><a class="btn btn-sm btn-icon btn-label-secondary" href="Add'+suffix+'Workflow.aspx?id='+row.id+typeQuery+'" aria-label="تعديل المسار '+esc(row.name)+'"><i class="bx bx-edit" aria-hidden="true"></i></a></span></td></tr>').join('');$('workflowEmpty').classList.toggle('d-none',!!rows.length);$('workflowCount').textContent='عرض '+rows.length+' من '+examples.length+' مسارات';}
  $('workflowSearch').addEventListener('input',render);jQuery('#workflowBranch,#workflowStatus').on('change',render);$('workflowRows').addEventListener('click',event=>{const button=event.target.closest('[data-view]');if(button){const row=examples.find(r=>r.id===Number(button.dataset.view));modal('معاينة '+row.name,exampleHtml(row));}});render();return;
 }
 const exampleId=Number(new URLSearchParams(location.search).get('id')||0),example=examples.find(r=>r.id===exampleId);if(exampleId&&!example){modal('المسار غير متاح','لا يوجد مسار بهذا الرقم ضمن هذه القائمة.');return;}let rules=example?JSON.parse(JSON.stringify(example.rules)):[{role:roles['4']?'4':Object.keys(roles)[0],steps:[hrStep()]}];
 $('workflowBrand').innerHTML='<option value="">اختر العلامة التجارية</option>'+data.brands.map(b=>'<option value="'+b.id+'">'+esc(b.name)+'</option>').join('');initSearch();
 const options=(map,selected,blank)=>'<option value="">'+esc(blank)+'</option>'+Object.entries(map).map(([key,label])=>'<option value="'+key+'"'+(key===selected?' selected':'')+'>'+esc(label)+'</option>').join('');
 function renderRules(){
  jQuery('#workflowRules [data-search]').each(function(){if(jQuery(this).data('select2'))jQuery(this).select2('destroy');});
  const branches=picked('workflowBranches');
  $('workflowRules').innerHTML=rules.map((rule,r)=>'<section class="workflow-rule"><div class="d-flex align-items-end justify-content-between gap-2 flex-wrap mb-3"><div class="flex-grow-1"><label class="form-label" for="role-'+r+'">نوع المستخدم مقدّم الطلب</label><select class="form-select" id="role-'+r+'" data-rule="'+r+'" data-field="role">'+options(roles,rule.role,'اختر نوع المستخدم')+'</select></div><button class="btn btn-sm btn-outline-danger" type="button" data-action="delete-rule" data-rule="'+r+'" aria-label="حذف القاعدة '+(r+1)+'">حذف القاعدة</button></div>'+rule.steps.map((step,i)=>{
   let recipient='';
   if(step.kind==='role')recipient='<label class="form-label" for="target-'+r+'-'+i+'">نوع المستخدم المسؤول</label><select class="form-select" id="target-'+r+'-'+i+'" data-rule="'+r+'" data-step="'+i+'" data-field="target">'+options(roles,step.target,'اختر نوع المستخدم')+'</select>';
   if(step.kind==='employee'){const available=Object.fromEntries(employees.filter(e=>e.brand===$('workflowBrand').value).map(e=>[e.id,e.name]));recipient='<label class="form-label" for="target-'+r+'-'+i+'">الموظف المسؤول</label><select class="form-select" id="target-'+r+'-'+i+'" data-rule="'+r+'" data-step="'+i+'" data-field="target" data-search="ابحث عن الموظف المسؤول">'+options(available,step.target,'اختر موظفًا من العلامة التجارية')+'</select>';}
   if(step.kind==='hr')recipient='<p class="form-label mb-2">جهة الاعتماد</p><div class="form-control bg-light">موظف موارد بشرية مخوّل ضمن العلامة التجارية</div>';
   return '<div class="workflow-step"><div class="d-flex align-items-center justify-content-between gap-2 mb-3"><span class="d-flex align-items-center gap-2"><span class="step-number">'+(i+1)+'</span><strong class="small">خطوة الاعتماد</strong></span><span class="step-actions '+(step.kind==='hr'?'d-none':'')+'"><button type="button" class="btn btn-sm btn-icon btn-label-secondary" data-action="up" data-rule="'+r+'" data-step="'+i+'" aria-label="نقل الخطوة '+(i+1)+' لأعلى" '+(i===0?'disabled':'')+'><i class="bx bx-up-arrow-alt" aria-hidden="true"></i></button><button type="button" class="btn btn-sm btn-icon btn-label-secondary" data-action="down" data-rule="'+r+'" data-step="'+i+'" aria-label="نقل الخطوة '+(i+1)+' لأسفل" '+(i>=rule.steps.length-2?'disabled':'')+'><i class="bx bx-down-arrow-alt" aria-hidden="true"></i></button><button type="button" class="btn btn-sm btn-icon btn-label-danger" data-action="delete-step" data-rule="'+r+'" data-step="'+i+'" aria-label="حذف الخطوة '+(i+1)+'"><i class="bx bx-trash" aria-hidden="true"></i></button></span></div><div class="row g-3"><div class="col-md-5"><label class="form-label" for="kind-'+r+'-'+i+'">توجيه إلى</label><select class="form-select" '+(step.kind==='hr'?'disabled':'')+' id="kind-'+r+'-'+i+'" data-rule="'+r+'" data-step="'+i+'" data-field="kind">'+options((step.kind==='hr'?{hr:'الموارد البشرية HR'}:{role:'نوع مستخدم',employee:'موظف محدد'}),step.kind,'اختر الجهة')+'</select></div><div class="col-md-7">'+recipient+'</div></div>'+skipControls(step,r,i)+'</div>';
  }).join('')+'<button class="btn btn-sm btn-label-primary mt-2" type="button" data-action="add-step" data-rule="'+r+'"><i class="bx bx-plus me-1" aria-hidden="true"></i>إضافة خطوة اعتماد</button></section>').join('');
  initSearch($('workflowRules'));refreshPreview();
 }
 function refreshPreview(){const oldRole=$('previewRole').value,oldBranch=$('previewBranch').value,branches=picked('workflowBranches');$('previewRole').innerHTML=rules.map((rule,index)=>'<option value="'+index+'">'+esc(roles[rule.role]||'نوع غير محدد')+'</option>').join('');if([...$('previewRole').options].some(o=>o.value===oldRole))$('previewRole').value=oldRole;$('previewBranch').innerHTML=branches.length?branches.map(b=>'<option value="'+b+'">'+esc(branchName(b))+'</option>').join(''):'<option value="">اختر الأفرع أولًا</option>';if(branches.includes(oldBranch))$('previewBranch').value=oldBranch;const rule=rules[Number($('previewRole').value)];$('workflowRoutePreview').innerHTML=rule?routeHtml(rule):'<p class="text-muted small">أضف قاعدة لتظهر معاينة التوجيه.</p>';}
 function scopeChanged(){const branches=picked('workflowBranches');rules.forEach(rule=>rule.steps.forEach(step=>{if(step.kind==='employee'&&!employees.some(e=>e.id===step.target&&e.brand===$('workflowBrand').value))step.target='';}));renderRules();}
 function brandChanged(selected=[]){const brand=$('workflowBrand').value;
  const keep=picked('workflowTypes');
  $('workflowTypes').innerHTML=data.types.filter(t=>!t.brand||t.brand===brand).map(t=>'<option value="'+t.id+'">'+esc(t.name)+(t.core?' — Core '+t.core:'')+'</option>').join('');
  jQuery('#workflowTypes').val(keep).trigger('change.select2');
  $('workflowBranches').disabled=!brand;$('workflowBranches').innerHTML=data.branches.filter(b=>b.brand===brand).map(b=>'<option value="'+b.id+'">'+esc(b.name)+'</option>').join('');jQuery('#workflowBranches').val(selected).trigger('change.select2');scopeChanged();}
 jQuery('#workflowBrand').on('change',()=>brandChanged());
 jQuery('#workflowBranches').on('change',scopeChanged);
 let page=0, report=null, blocked=true, revision=0;
 const names=new Map(employees.map(e=>[String(e.id),e.name]));
 const personName=id=>names.get(String(id))||'موظف رقم '+id;
 const nav=root.querySelectorAll('[data-page]');
 const box=$('workflowError');
 function warning(message){
  box.textContent=message;
  box.classList.toggle('d-none',!message);
  if(message)box.scrollIntoView({block:'center'});
 }
 function preview(reset=true){
  const rule=rules[Number($('previewRole').value)],area=$('workflowRoutePreview');
  if(!rule){$('personField').hidden=true;return;}
  const group=report?.groups.find(g=>g.branch===$('previewBranch').value&&g.role===rule.role);
  const people=group?.people||[],select=$('previewPerson');
  $('personField').hidden=!people.length;
  if(reset){
   select.replaceChildren(...people.map(p=>new Option(personName(p.id)+(p.covered?'':' — ينقصه مسؤول'),p.id)));
   const firstMissing=people.find(p=>!p.covered);
   if(firstMissing)select.value=String(firstMissing.id);
  }
  area.innerHTML=routeHtml(rule);
  const person=people.find(p=>String(p.id)===select.value);
  if(!person)return;
  const stops=area.querySelectorAll('.route-stop');
  person.route.forEach((idx,i)=>{
   const ids=report.targets[idx],line=document.createElement('div');
   line.className='small mt-1 text-break '+(ids.length?'text-success':'text-danger');
   const step=rule.steps[i];
   const own=step.kind==='employee'&&String(person.id)===String(step.target);
   if(!ids.length&&person.skips?.includes(i))line.className='small mt-1 text-warning';
   line.textContent=ids.length?ids.map(personName).join('، '):own?'تجاوز تلقائي لأن المسؤول هو مقدم الطلب':person.skips?.includes(i)?'تجاوز وفق إعدادات المرحلة':step.kind==='hr'?'يتوقف الطلب حتى يتوفر معتمد مستقل':'لا يوجد مسؤول مؤهل';
   if(!ids.length&&!own&&!person.skips?.includes(i)){
    const issue=document.createElement('div');
    issue.className='alert alert-danger small py-2 mb-3';
    issue.textContent=stepText(step)+' — '+line.textContent;
    area.prepend(issue);
   }else stops[i+1].append(line);
  });
 }
 ['previewRole','previewBranch'].forEach(id=>$(id).addEventListener('change',()=>preview()));
 $('previewPerson').addEventListener('change',()=>preview(false));
 function syncSave(){
  $('saveWorkflow').disabled=!report||($('workflowActive').checked&&blocked);
  $('saveWorkflow').textContent=$('workflowActive').checked?'حفظ وتفعيل المسار':'حفظ كمسار موقوف';
 }
 $('workflowActive').addEventListener('change',syncSave);
 function payload(){
  return {id:exampleId,version:example?.version||0,kind,brand:$('workflowBrand').value,name:$('workflowName').value,notes:$('workflowNotes').value,active:$('workflowActive').checked,branches:picked('workflowBranches'),types:picked('workflowTypes'),rules};
 }
 async function checkCoverage(){
  const ticket=++revision,model=payload(),status=$('coverageStatus');
  report=null;syncSave();preview();warning('');
  $('coverageRows').replaceChildren();
  $('scopeSummary').textContent=[model.name,brandNames[model.brand],model.types.map(typeName).join('، ')].join(' · ');
  status.className='alert alert-info';status.textContent='جارٍ التحقق من المسؤولين في جميع الأفرع…';
  try{
   const response=await fetch('Data.aspx?preview=1',{method:'POST',headers:{'Content-Type':'application/json','X-HR-CSRF':boot.csrf},body:JSON.stringify(model)});
   const result=await response.json();
   if(ticket!==revision)return;
   if(!response.ok||!result.report)throw Error(result.message||'لم يكتمل الفحص.');
   report=result.report;
   blocked=!!(result.conflict||report.missing||!report.total);
   status.className='alert alert-'+(blocked?'warning':'success');
   status.textContent=[report.total?'اكتمل مسار الموافقة لـ '+(report.total-report.missing)+' من أصل '+report.total+'.':'لا يوجد مقدّمو طلبات ضمن النطاق.',result.conflict?'يتعارض مع المسار «'+result.conflict+'».':'',report.missing?'عدد الموظفين الذين ينقصهم مسؤول اعتماد هو '+report.missing+'. اختر «مراجعة» لعرض السبب.':''].join(' ');
   $('coverageRows').innerHTML=report.groups.map((g,i)=>{
    const n=g.people.length,m=g.people.filter(p=>!p.covered).length;
    return '<tr><td data-label="الفرع">'+esc(branchName(g.branch))+'</td><td data-label="مقدّم الطلب">'+esc(roles[g.role])+'</td><td data-label="عدد الموظفين">'+n+'</td><td data-label="النتيجة"><button type="button" class="btn btn-sm text-nowrap '+(m?'btn-danger':'btn-label-primary')+'" data-group="'+i+'" aria-label="'+esc((m?'مراجعة النقص':'معاينة')+' — '+branchName(g.branch)+' — '+roles[g.role])+'"'+(n?'':' disabled')+'>'+(m?'مراجعة ('+m+')':n?'معاينة':'لا يوجد موظفون')+'</button></td></tr>';
   }).join('');
   const missing=report.groups.find(g=>g.people.some(p=>!p.covered));
   if(missing)selectGroup(missing);else preview();
   syncSave();
  }catch(err){if(ticket===revision){report=null;syncSave();status.className='alert alert-danger';status.textContent=err.message;}}
 }
 function selectGroup(group){
  $('previewRole').value=String(rules.findIndex(r=>r.role===group.role));
  $('previewBranch').value=group.branch;
  preview();
 }
 $('coverageRows').addEventListener('click',e=>{
  const button=e.target.closest('[data-group]');if(!button)return;
  selectGroup(report.groups[Number(button.dataset.group)]);
  const target=$('personField').hidden?$('previewBranch'):$('previewPerson');
  target.focus({preventScroll:true});
  target.scrollIntoView({block:'center'});
 });
 function move(next){
  const m=payload();
  if(next>0&&(!m.name.trim()||!m.brand||!m.branches.length||!m.types.length))return warning('أدخل اسم المسار واختر العلامة والأفرع والأنواع.');
  if(next===2&&(!rules.length||rules.some(r=>!r.role||r.steps.some(st=>!st.target))))return warning('أكمل قواعد التوجيه وجهات الاعتماد أولًا.');
  revision++;report=null;page=next;warning('');
  ['scopeCard','rulesCard','reviewCard'].forEach((id,i)=>$(id).hidden=i!==page);
  nav.forEach((el,i)=>{el.classList.toggle('active',i===page);if(i===page)el.setAttribute('aria-current','step');else el.removeAttribute('aria-current');});
  $('previousPage').hidden=!page;$('nextPage').hidden=page===2;$('saveWorkflow').hidden=page!==2;
  $('nextPage').textContent=page?'فحص المسؤولين':'التالي: مراحل الموافقة';
  refreshPreview();preview();
  if(page===2)checkCoverage();
  if(page===1)renderRules();
  nav[page].focus({preventScroll:true});
  $('workflowForm').scrollIntoView({block:'start'});
 }
 nav.forEach(el=>el.addEventListener('click',()=>move(Number(el.dataset.page))));
 $('nextPage').addEventListener('click',()=>move(page+1));
 $('previousPage').addEventListener('click',()=>move(page-1));
 $('repeatCheck').addEventListener('click',checkCoverage);
 $('workflowRules').addEventListener('change',event=>{
  const el=event.target,field=el.dataset.skip;
  if(!field)return;
  const r=Number(el.dataset.rule),i=Number(el.dataset.step),step=rules[r].steps[i],prefix='skip-'+r+'-'+i+'-';
  if(field==='enabled'){
   step.skipAbsent=el.checked;step.skipUnavailable=false;step.skipMissing=false;
   for(const name of ['skipAbsent','skipUnavailable','skipMissing'])if($(prefix+name))$(prefix+name).checked=step[name];
  }else step[field]=el.checked;
  const enabled=!!(step.skipAbsent!==false||step.skipUnavailable||step.skipMissing);
  $(prefix+'enabled').checked=enabled;$(prefix+'options').hidden=!enabled;
  if(!enabled)$(prefix+'enabled').focus();
  refreshPreview();
 });
  jQuery('#workflowRules').on('change','select[data-field]',function(){const r=Number(this.dataset.rule),i=Number(this.dataset.step),field=this.dataset.field;if(field==='role'){rules[r].role=this.value;renderRules();}else if(field==='kind'){rules[r].steps[i]={kind:this.value,target:this.value==='hr'?'any':''};renderRules();}else{rules[r].steps[i].target=this.value;refreshPreview();}});
 $('workflowRules').addEventListener('click',event=>{const button=event.target.closest('[data-action]');if(!button)return;const r=Number(button.dataset.rule),i=Number(button.dataset.step),action=button.dataset.action;if(action==='delete-rule')rules.splice(r,1);if(action==='add-step'&&rules[r].steps.length>=20)return warning('الحد الأعلى 20 مرحلة لكل قاعدة.');if(action==='add-step')rules[r].steps.splice(Math.max(0,rules[r].steps.length-1),0,roleStep(''));if(action==='delete-step')rules[r].steps.splice(i,1);if(action==='up'&&i>0)[rules[r].steps[i-1],rules[r].steps[i]]=[rules[r].steps[i],rules[r].steps[i-1]];if(action==='down'&&i<rules[r].steps.length-1)[rules[r].steps[i+1],rules[r].steps[i]]=[rules[r].steps[i],rules[r].steps[i+1]];renderRules();});
 $('addRule').addEventListener('click',()=>{const next=Object.keys(roles).find(role=>!rules.some(r=>r.role===role));if(!next)return warning('تمت إضافة قواعد لجميع الأدوار المتاحة.');rules.push({role:next,steps:[hrStep()]});renderRules();$('role-'+(rules.length-1)).focus();});
 $('saveWorkflow').addEventListener('click',async event=>{event.preventDefault();if(!$('workflowName').value.trim()||!$('workflowBrand').value){modal('بيانات مطلوبة','أدخل اسم المسار واختر العلامة التجارية.');return;}const branches=picked('workflowBranches'),types=picked('workflowTypes'),errors=[];if(!branches.length)errors.push('اختر فرعًا واحدًا على الأقل.');if(!types.length)errors.push('اربط المسار بنوع واحد على الأقل.');if(!rules.length)errors.push('أضف قاعدة توجيه واحدة على الأقل.');const seenRoles=new Set();rules.forEach((rule,r)=>{if(!rule.role||seenRoles.has(rule.role))errors.push('يجب تحديد نوع مقدّم طلب مختلف لكل قاعدة.');seenRoles.add(rule.role);if(!rule.steps.length)errors.push('القاعدة '+(r+1)+' لا تحتوي على خطوات.');const seenSteps=new Set();rule.steps.forEach(step=>{if(!step.kind||!step.target)errors.push('أكمل جهة الاعتماد في القاعدة '+(r+1)+'.');if(step.kind==='role'&&step.target===rule.role)errors.push('لا يمكن تحويل الطلب مباشرة إلى نفس نوع مقدّم الطلب.');const key=step.kind+':'+step.target;if(seenSteps.has(key))errors.push('توجد جهة اعتماد مكررة داخل القاعدة '+(r+1)+'.');seenSteps.add(key);});if(rule.steps.length&&rule.steps[rule.steps.length-1].kind!=='hr')errors.push('يجب أن تنتهي القاعدة '+(r+1)+' بخطوة HR.');});if($('workflowActive').checked){const conflict=data.rows.find(row=>row.active&&row.id!==exampleId&&row.branches.some(b=>branches.includes(b))&&row.types.some(t=>types.includes(t)));if(conflict)errors.push('يوجد تعارض مع المسار '+conflict.name+' لنفس النوع والفرع. غيّر الربط أو أوقف هذا المسار.');}const box=$('workflowError');box.classList.toggle('d-none',!errors.length);box.innerHTML=errors.length?'<strong>راجع إعدادات المسار</strong><ul class="mb-0 mt-2">'+[...new Set(errors)].map(e=>'<li>'+esc(e)+'</li>').join('')+'</ul>':'';if(errors.length){box.scrollIntoView({behavior:'smooth',block:'center'});return;}if(!report||page!==2||($('workflowActive').checked&&blocked))return;const body=JSON.stringify(payload());const button=$('saveWorkflow');button.disabled=true;root.querySelectorAll('input,select,textarea,button,a.btn').forEach(el=>{if(el!==button){el.dataset.wasDisabled=el.disabled?'1':'0';if(el.tagName==='A'){el.dataset.wasPointer=el.style.pointerEvents;el.style.pointerEvents='none';}else el.disabled=true;}});try{const response=await fetch('Data.aspx',{method:'POST',headers:{'Content-Type':'application/json','X-HR-CSRF':boot.csrf},body});const result=await response.json();if(!response.ok||!result.id)throw new Error(result.message||'تعذر حفظ المسار.');location.href='Manage'+suffix+'Workflows.aspx?saved='+result.id+(picked('workflowTypes').includes(selectedType)?typeQuery:'');}catch(error){box.textContent=error.message;box.classList.remove('d-none');box.scrollIntoView({behavior:'smooth',block:'center'});}finally{button.disabled=false;root.querySelectorAll('[data-was-disabled]').forEach(el=>{if(el.tagName==='A')el.style.pointerEvents=el.dataset.wasPointer||'';else el.disabled=el.dataset.wasDisabled==='1';delete el.dataset.wasDisabled;});}});
 if(example){$('workflowName').value=example.name;$('workflowNotes').value=example.notes;$('workflowBrand').value=example.brand;brandChanged(example.branches);jQuery('#workflowTypes').val(example.types).trigger('change.select2');$('workflowActive').checked=example.active;root.querySelector('h1').textContent='تعديل مسار '+(isVacation?'الإجازات':'المغادرات');}

 else {
  if(preset?.brand)$('workflowBrand').value=preset.brand;
  brandChanged();
  if(preset)jQuery('#workflowTypes').val([preset.id]).trigger('change.select2');
 }
 renderRules();
 $('previousPage').hidden=true;
 $('nextPage').textContent="التالي: مراحل الموافقة";
});
