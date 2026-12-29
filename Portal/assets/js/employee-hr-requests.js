jQuery(function () {
 'use strict';
 const root=document.querySelector('[data-hr-request]');if(!root)return;
 const $=id=>document.getElementById(id),boot=JSON.parse($('requestBootstrap').textContent),data=boot.data,form=$('requestForm'),queue=root.dataset.screen==='queue';
 let kind=root.dataset.kind,page=0,total=0,busy=false,listSerial=0,detail=null;
 const labels={skipped:'تم التجاوز',waiting:'بانتظار توفر مسؤول',pending:'قيد المراجعة',approved:'مقبول',rejected:'مرفوض'},colors={pending:'warning',approved:'success',rejected:'danger'};
 const esc=x=>String(x??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
 const date=x=>x?String(x).slice(0,10).split('-').reverse().join('/'):'—',time=x=>x?String(x).slice(11,16):'';
 const period=r=>date(r.StartsAt)+(r.Kind==='vacation'?' – '+date(r.EndsAt):' / '+time(r.StartsAt)+' – '+time(r.EndsAt));
 const amount=r=>Number(r.Duration).toLocaleString('ar-JO',{maximumFractionDigits:2})+(r.Kind==='vacation'?' يوم':' ساعة');
 async function api(action,payload,files=[]){const body=new FormData();body.append('payload',JSON.stringify(payload));files.forEach(f=>body.append('files',f));const response=await fetch('Data.aspx?action='+action,{method:'POST',credentials:'same-origin',headers:{'X-HR-Request-CSRF':boot.csrf},body});let result;try{result=await response.json();}catch{throw new Error('تعذر قراءة الاستجابة. تحقق من اتصالك أو سجّل الدخول مجددًا.');}if(!response.ok)throw Object.assign(new Error(result.message||'تعذر تنفيذ العملية.'),{status:response.status});return result;}
 function searchSelect(select){const field=jQuery(select);if(field.data('select2'))return;field.wrap('<div class="position-relative"></div>').select2({width:'100%',dir:'rtl',dropdownParent:field.parent(),placeholder:select.options[0]?.text||'اختر',allowClear:true,minimumResultsForSearch:0,language:{noResults:()=> 'لا توجد نتائج'}});}
 function error(box,message){box.textContent=message||'';box.classList.toggle('d-none',!message);if(message)box.scrollIntoView({block:'center',behavior:'smooth'});}
 function refreshBell(){document.dispatchEvent(new Event('hr-request-updated'));}
 if(form){
  const vacation=kind==='vacation',profile=data.profile;
  if(data.pendingDuties>0){
   const notice=document.createElement('div');
   notice.className='alert alert-warning mb-3';
   notice.setAttribute('role','status');
   notice.textContent='عدد الطلبات التي تنتظر إجراءك حاليًا '+data.pendingDuties+'. يمكنك التقديم الآن، ويلزم إنهاؤها قبل الاعتماد النهائي وإنهاء أي طلب جديد قبل بدء الغياب. ';
   const link=document.createElement('a');
   link.className='alert-link';link.href='PendingRequests.aspx';link.textContent='مراجعة الطلبات';
   notice.append(link);form.prepend(notice);
  }
  $('employeeName').value=profile.name||'';$('employeeNumber').value=profile.number||'';$('employeeDepartment').value=[profile.branch,profile.department].filter(Boolean).join(' / ');$('employeeJob').value=profile.job||'';
  $('requestBalance').value=data.balance+(vacation?' أيام':' ساعات');
  $('requestType').innerHTML='<option value="">اختر نوع الطلب</option>'+data.types.map(t=>'<option value="'+t.id+'">'+esc(t.name)+'</option>').join('');
  $('alternateEmployee').innerHTML='<option value="">اختر الموظف البديل</option>'+data.employees.map(e=>'<option value="'+e.id+'">'+esc(e.name)+'</option>').join('');
  root.querySelectorAll('[data-request-search]').forEach(searchSelect);
  const policy=document.createElement('small');
  policy.className='form-text d-block';
  policy.setAttribute('role','status');
  $('requestType').closest('.col-12').append(policy);
  const currentType=()=>data.types.find(t=>String(t.id)===$('requestType').value);
  function applyPolicy(){
   const type=currentType(),alt=$('alternateEmployee'),hide=type?.alternate==='hidden';
   alt.closest('.col-12').hidden=hide;
   if(hide)jQuery(alt).val('').trigger('change.select2');
   alt.disabled=hide;
   alt.required=type?.alternate==='required';
   $('attachments').required=!!type?.attachment;
   root.querySelector('label[for="attachments"]').textContent=type?.attachment?'إرفاق مستند (مطلوب)':'إرفاق مستند (اختياري)';
   root.querySelector('label[for="alternateEmployee"]').textContent=alt.required?'اسم الموظف البديل (مطلوب)':'اسم الموظف البديل (اختياري)';
   $('requestBalance').value=type?.balanceKind==='none'?'لا يتطلب رصيدًا':data.balance+(vacation?' أيام':' ساعات');
   policy.textContent=!data.types.length?'لا يوجد مسار فعّال لنوع طلب يناسب فرعك ودورك. راجع الإدارة.':!type?'':[
    type.maximum?'الحد الأعلى '+type.maximum+(vacation?' يوم':' ساعة'):'',
    type.past?(type.pastLimit?'التقديم بأثر رجعي حتى '+type.pastLimit+' يوم':'يسمح بالتقديم بأثر رجعي'):type.advance?'التقديم قبل '+type.advance+' يوم على الأقل':'من اليوم فصاعدًا',
    type.attachment?'المرفق مطلوب':'',alt.required?'البديل مطلوب':'',vacation&&!type.holidays?'تستثنى العطلات المسجلة':''
   ].filter(Boolean).join(' · ');
  }
  jQuery('#requestType').on('change',applyPolicy);
  applyPolicy();
  function duration(){if(vacation){if(!$('startDate').value||!$('endDate').value)return 0;const excluded=currentType()?.holidays===false?data.holidays.filter(d=>d>=$('startDate').value&&d<=$('endDate').value).length:0;return (Date.parse($('endDate').value+'T00:00:00Z')-Date.parse($('startDate').value+'T00:00:00Z'))/86400000+1-excluded;}if(!$('startTime').value||!$('endTime').value)return 0;const minutes=x=>{const [h,m]=x.split(':').map(Number);return h*60+m;};return (minutes($('endTime').value)-minutes($('startTime').value))/60;}
  function update(){const type=data.types.find(t=>String(t.id)===$('requestType').value);$('summaryType').textContent=type?.name||'لم يُحدد';$('summaryAlternate').textContent=$('alternateEmployee').selectedOptions[0]?.text||'لم يُحدد';$('summaryPeriod').textContent=vacation?[date($('startDate').value),date($('endDate').value)].join(' – '):date($('leaveDate').value);const value=duration();$('summaryDuration').textContent=value>0?value.toLocaleString('ar-JO',{maximumFractionDigits:2})+(vacation?' يوم':' ساعة'):'—';$('attachmentNames').textContent=Array.from($('attachments').files).map(f=>f.name).join('، ');}
  form.addEventListener('input',update);form.addEventListener('change',update);jQuery('#requestType,#alternateEmployee').on('change',update);
  $('resetRequest').addEventListener('click',()=>{if(busy)return;form.querySelectorAll('input:not([readonly]),textarea').forEach(e=>e.value='');jQuery('#requestType,#alternateEmployee').val('').trigger('change');error($('formError'),'');update();});
  $('submitRequest').addEventListener('click',async()=>{
   if(busy)return;error($('formError'),'');const type=data.types.find(t=>String(t.id)===$('requestType').value),value=duration(),start=vacation?$('startDate').value:$('leaveDate').value;
   if(!type){error($('formError'),vacation?'اختر نوع الإجازة.':'اختر نوع المغادرة.');return;}
   if(!start||vacation&&!$('endDate').value){error($('formError'),vacation?'حدّد تاريخ بداية الإجازة ونهايتها.':'حدّد تاريخ المغادرة.');return;}
   if(!vacation&&(!$('startTime').value||!$('endTime').value)){
    const field=!$('startTime').value?$('startTime'):$('endTime');
    field.setAttribute('aria-invalid','true');
    field.setAttribute('aria-describedby','formError');
    field.focus();
    const message='أكمل '+(field.id==='startTime'?'وقت بداية المغادرة':'وقت العودة')+' وحدّد صباحًا أو مساءً إذا ظهر الخيار.';
    error($('formError'),message);
    if(!field.dataset.checkTime){
    field.dataset.checkTime='1';
    field.addEventListener('input',function clearTime(){
     if(field.value){field.removeAttribute('aria-invalid');field.removeAttribute('aria-describedby');field.removeEventListener('input',clearTime);delete field.dataset.checkTime;if($('formError').textContent===message)error($('formError'),'');}
    });
    }
    return;
   }
   if(!(value>0)){error($('formError'),vacation?'اختر فترة إجازة صحيحة تتضمن يومًا واحدًا على الأقل بعد استثناء العطل حسب السياسة.':'يجب أن يكون وقت العودة بعد وقت بداية المغادرة.');return;}
   if(!$('reason').value.trim()){error($('formError'),'أدخل سبب الطلب.');return;}
   if(!type.past&&start<data.today){error($('formError'),'هذا النوع لا يسمح بالتقديم بتاريخ قديم.');return;}
   const days=(Date.parse(start)-Date.parse(data.today))/86400000;
   if(days<0&&type.pastLimit&&-days>type.pastLimit)return error($('formError'),'تجاوزت مهلة التقديم بأثر رجعي.');
   if(days>=0&&days<type.advance)return error($('formError'),'لم تتحقق مهلة التقديم المسبق.');
   if(type.maximum&&value>type.maximum)return error($('formError'),'المدة تتجاوز الحد الأعلى لهذا النوع.');
   if(type.attachment&&!$('attachments').files.length)return error($('formError'),'أرفق مستندًا لهذا النوع.');
   if(type.alternate==='required'&&!$('alternateEmployee').value)return error($('formError'),'اختر الموظف البديل.');
   if(type.balanceKind!=='none'&&!type.insufficient&&value>data.balance){error($('formError'),'رصيدك غير كافٍ لمدة الطلب المختارة.');return;}
   const files=Array.from($('attachments').files);if(files.length>5||files.some(f=>f.size>5242880)||files.reduce((sum,f)=>sum+f.size,0)>10485760){error($('formError'),'يسمح بخمسة مرفقات، 5 ميجابايت لكل ملف و10 ميجابايت إجمالًا.');return;}
   const payload={kind,typeID:Number(type.id),submissionKey:boot.key,reason:$('reason').value,notes:$('notes').value,phone:$('phone').value,alternateID:Number($('alternateEmployee').value||0)};
   if(vacation){payload.startDate=$('startDate').value;payload.endDate=$('endDate').value;}else{payload.leaveDate=start;payload.startTime=$('startTime').value;payload.endTime=$('endTime').value;}
   busy=true;const button=$('submitRequest');button.disabled=true;root.querySelectorAll('input,select,textarea,button').forEach(e=>{e.dataset.wasDisabled=e.disabled?'1':'0';e.disabled=true;});
   try{const result=await api('submit',payload,files);location.assign((vacation?'Vacation':'Leave')+'Requests.aspx?submitted='+result.id+'&id='+result.id);}catch(e){error($('formError'),e.message);}finally{busy=false;root.querySelectorAll('[data-was-disabled]').forEach(e=>{e.disabled=e.dataset.wasDisabled==='1';delete e.dataset.wasDisabled;});button.disabled=false;}
  });update();return;
 }
 const modal=bootstrap.Modal.getOrCreateInstance($('requestModal'));$('requestModal').addEventListener('hide.bs.modal',event=>{if(busy)event.preventDefault();});
 let loading=false,lastRows='';
 function retireDecision(){
  const field=$('actionComment');
  if(!field)return;
  $('requestModalTitle').textContent='الطلب #'+detail.ID+' — لم يعد بانتظار إجراء منك';
  const notice=document.createElement('div');
  notice.className='alert alert-info mb-0';
  notice.setAttribute('role','status');
  notice.textContent='تغيّرت حالة الطلب. أُزيل من قائمة الإجراءات، ولا يمكن تسجيل قرار آخر على هذه المرحلة.';
  $('requestModalBody').replaceChildren(notice);
  notice.tabIndex=-1;
  notice.focus();
  refreshBell();
 }
 async function load(background=false){
  const serial=++listSerial;
  loading=true;
  try{const result=await api('list',{kind,queue,page,search:$('search').value,status:$('status').value,from:$('filterFrom').value,to:$('filterTo').value});if(serial!==listSerial)return;total=result.total;
  if(queue && page>0 && !result.rows.length && total<=page*50){
   page=Math.max(0,Math.ceil(total/50)-1);
   return load();
  }
  const signature=JSON.stringify([kind,page,total,result.rows]);
  if(background && signature===lastRows){error($('listError'),'');return;}
  lastRows=signature;
  $('requestRows').innerHTML=result.rows.map(r=>'<tr><td data-label="رقم الطلب">#'+r.ID+'<small class="text-muted d-block">'+date(r.CreatedUtc)+'</small>'+(queue?'<strong class="d-block">'+esc(r.ApplicantName)+'</strong>':'')+'</td><td data-label="النوع">'+esc(r.TypeName)+'</td><td data-label="الفترة">'+esc(period(r))+'</td><td data-label="المدة">'+esc(amount(r))+'</td><td data-label="الحالة"><span class="badge bg-label-'+colors[r.Status]+'">'+labels[r.Status]+'</span></td><td data-label="الإجراء"><button type="button" class="btn btn-sm btn-label-primary" data-request="'+r.ID+'">'+(queue?'عرض واتخاذ إجراء':'التفاصيل')+'</button></td></tr>').join('');
  $('noRequests').classList.toggle('d-none',!!result.rows.length);$('resultCount').textContent='عرض '+result.rows.length+' من '+total+' طلبًا — الصفحة '+(page+1);$('previousPage').disabled=page===0;$('nextPage').disabled=(page+1)*50>=total;error($('listError'),'');
 }catch(e){if(serial===listSerial)error($('listError'),e.message);}
 finally{if(serial===listSerial)loading=false;}
 }
 if(queue){
  // A second approver may finish this step while the dialog is open.
  async function syncPending(){
   if(document.hidden||busy||loading)return;
   const current=detail,field=$('actionComment');
   await load(true);
   if(!current||busy||current!==detail||!field||!field.isConnected||
      !$('requestModal').classList.contains('show'))return;
   if($('requestRows').querySelector('[data-request="'+current.ID+'"]'))return;
   // A filter or a page boundary can also hide a still-actionable item.
   try{
    const latest=await api('detail',{id:current.ID});
    if(!busy&&current===detail&&field.isConnected&&(!latest.canAct||latest.request.Version!==current.Version))retireDecision();
   }catch(e){
    if(!busy&&current===detail&&field.isConnected&&[403,404].includes(e.status))retireDecision();
   }
  }
  document.addEventListener('visibilitychange',syncPending);
  setInterval(syncPending,10000);
 }
 let timer;['search','status','filterFrom','filterTo'].forEach(id=>$(id).addEventListener(id==='search'?'input':'change',()=>{clearTimeout(timer);page=0;timer=setTimeout(load,id==='search'?250:0);}));
 $('clearFilters').addEventListener('click',()=>{['search','status','filterFrom','filterTo'].forEach(id=>$(id).value='');if(queue)$('status').value='pending';page=0;load();});$('previousPage').addEventListener('click',()=>{if(page>0){page--;load();}});$('nextPage').addEventListener('click',()=>{if((page+1)*50<total){page++;load();}});
 if(queue){const selected=new URLSearchParams(location.search).get('kind');if(['vacation','leave'].includes(selected)){kind=selected;$('requestKind').value=kind;}}
 if(queue)$('requestKind').addEventListener('change',()=>{kind=$('requestKind').value;page=0;load();});
 const summary=items=>'<dl>'+items.filter(([,value])=>String(value??'').trim()!=='').map(([title,value])=>'<div class="summary-line"><dt>'+esc(title)+'</dt><dd>'+esc(value??'—')+'</dd></div>').join('')+'</dl>';
 async function open(id){try{const result=await api('detail',{id});detail=result.request;$('requestModalTitle').textContent='الطلب #'+detail.ID+' — '+labels[detail.Status];
  $('requestModalBody').innerHTML=summary([['الموظف',detail.ApplicantName],['نوع الطلب',detail.TypeName],['الفترة',period(detail)],['المدة',amount(detail)],['الرصيد وقت التقديم',detail.BalanceSnapshot+(detail.Kind==='vacation'?' يوم':' ساعة')],['الموظف البديل',detail.AlternateName],['السبب',detail.Reason],['الملاحظات',detail.Notes],['التواصل',detail.Phone]])+
  '<h3 class="h6 mt-4">المرفقات</h3>'+(result.files.length?result.files.map(f=>'<a class="request-attachment" target="_blank" rel="noopener" href="File.aspx?id='+f.ID+'"><i class="bx bx-paperclip"></i><div class="file-info"><span>'+esc(f.OriginalName)+'</span></div><small>تنزيل</small></a>').join(''):'<p class="text-muted">لا توجد مرفقات.</p>')+
  '<h3 class="h6 mt-4">سير الموافقة</h3><ul class="request-timeline">'+result.steps.map(s=>{
   const recipients=s.TargetKind==='hr'?'الموارد البشرية HR':result.recipients.filter(r=>r.StepNo===s.StepNo).map(r=>r.NameSnapshot).join('، ');
   const status=s.Decision?labels[s.Decision]:detail.Status==='pending'&&s.StepNo===detail.CurrentStep?'بانتظار الإجراء':'لم تُنفذ';
   return '<li><strong>المرحلة '+s.StepNo+' — '+status+'</strong>'+
    (recipients&&recipients!==s.ActorName?'<p class="small text-muted mb-1">'+esc(recipients)+'</p>':'')+
    (s.ActionUtc?'<p class="small mb-1">'+(s.ActorName?esc(s.ActorName)+' · ':'')+date(s.ActionUtc)+'</p>':'')+
    (s.Comment?'<p class="small">'+esc(s.Comment)+'</p>':'')+'</li>';
  }).join('')+'</ul>'+
  (result.canAct?'<div class="border-top pt-3"><label class="form-label" for="actionComment">ملاحظات الإجراء (سبب الرفض إلزامي)</label><textarea id="actionComment" class="form-control mb-3" maxlength="2000" rows="3"></textarea><div id="actionError" class="alert alert-danger d-none" role="alert"></div><button class="btn btn-success me-2" type="button" data-decision="approved">موافقة</button><button class="btn btn-danger" type="button" data-decision="rejected">رفض</button></div>':'');modal.show();refreshBell();
 }catch(e){error($('listError'),e.message);}}
 $('requestRows').addEventListener('click',event=>{const button=event.target.closest('[data-request]');if(button)open(Number(button.dataset.request));});
 $('requestModalBody').addEventListener('click',async event=>{const button=event.target.closest('[data-decision]');if(!button||busy||!detail)return;const comment=$('actionComment').value;if(button.dataset.decision==='rejected'&&!comment.trim()){error($('actionError'),'اذكر سبب الرفض.');return;}busy=true;const buttons=Array.from($('requestModal').querySelectorAll('button'));buttons.forEach(b=>b.disabled=true);try{await api('decide',{id:detail.ID,version:detail.Version,decision:button.dataset.decision,comment});busy=false;modal.hide();refreshBell();await load();}catch(e){
  if(queue&&[403,404,409].includes(e.status)){retireDecision();await load();}
  else error($('actionError'),e.message);
 }finally{busy=false;buttons.forEach(b=>b.disabled=false);}});
 load();const params=new URLSearchParams(location.search);if(params.has('submitted')){$('listSuccess').textContent='تم تقديم الطلب وتوجيهه بنجاح.';$('listSuccess').classList.remove('d-none');}if(Number(params.get('id'))>0)open(Number(params.get('id')));
});
