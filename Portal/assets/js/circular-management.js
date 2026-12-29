(function () {
 'use strict';
 document.addEventListener('DOMContentLoaded',function(){jQuery(function(){
  var root=document.getElementById('circularManager');if(!root)return;
  var q=function(s){return root.querySelector(s);},all=function(s){return Array.from(root.querySelectorAll(s));},field=function(k){return q('[data-field="'+k+'"]');};
  var rows=[],lookups=[],editing={},busy=false,sequence=0,logSequence=0,pending=null,stateAction="toggle",logID=0,logPage=1;
  var editor=bootstrap.Offcanvas.getOrCreateInstance(q('#circularEditor')),stateModal=bootstrap.Modal.getOrCreateInstance(q('#circularStateModal')),logs=bootstrap.Offcanvas.getOrCreateInstance(q('#circularLogs'));
  var versions=bootstrap.Offcanvas.getOrCreateInstance(q('#circularVersions'));
  var editorStep='details', historyID=0, currentVersion=0, versionSequence=0, restoreVersion=0, logVersion=null, returnToHistory=false;
  var labels={archive:'نقل إلى المحذوفات',unarchive:'استعادة من المحذوفات',all:'جميع الموظفين',employees:'موظفون محددون بالاسم',allCustomers:'جميع العملاء',roles:'أنواع مستخدمين',organization:'الفرع والقسم والوردية',customers:'عملاء بالأسماء',customerTypes:'أنواع العملاء',active:'متاح',scheduled:'مجدول',expired:'منتهي',disabled:'موقوف',create:'إنشاء',update:'تعديل',restore:'استرجاع إصدار',view:'اطلاع',download:'تحميل',preview:'معاينة إدارية',email:'بريد إلكتروني',employee:'موظف',customer:'عميل',Portal:'بوابة الموظف',Mobile:'تطبيق الهاتف',CustomerPortal:'بوابة العميل',Service:'خدمة الإرسال',pending:'بانتظار الإرسال',sending:'جارٍ الإرسال',submitted:'قبله خادم البريد',failed:'تعذر الإرسال',unknown:'نتيجة الإرسال غير مؤكدة',cancelled:'أُلغي الإرسال'};
  var mailReasons={BRAND_EMAIL_NOT_CONFIGURED:'بريد العلامة التجارية غير مهيأ',MISSING_RECIPIENT_EMAIL:'بريد المستلم غير مسجل',INVALID_SENDER_EMAIL:'بريد المرسل غير صحيح',INVALID_PORTAL_ORIGIN:'رابط البوابة غير مهيأ',SMTP_OUTCOME_UNCERTAIN:'لم يتأكد الإرسال؛ لن يُعاد تلقائيًا',MAIL_PREPARATION_FAILED:'تعذر تجهيز الرسالة',UNAVAILABLE:'التعميم أو المستلم لم يعد متاحًا',SUPERSEDED:'تم حفظ إصدار أحدث',WORKER_INTERRUPTED:'توقفت الخدمة قبل تأكيد نتيجة الإرسال'};
  function message(target,text,error){target.replaceChildren();if(!text)return;var a=document.createElement('div');a.className='alert '+(error?'alert-danger':'alert-success');a.textContent=text;target.appendChild(a);}
  async function api(action,payload,file){var data=new FormData();data.append('payload',JSON.stringify(payload||{}));if(file)data.append('file',file);var response=await fetch('AdminAjax.aspx?action='+action,{method:'POST',credentials:'same-origin',headers:{'X-Circular-CSRF':root.dataset.token},body:data});var result;try{result=await response.json();}catch(error){throw new Error('تعذر الاتصال؛ تحقق من الدخول وأعد فتح الصفحة.');}if(!response.ok)throw new Error(result.message||'تعذر تنفيذ العملية.');return result;}
  function table(){return jQuery.fn.dataTable.isDataTable('#ERPTable')?jQuery('#ERPTable').DataTable():null;}
  function cell(tr,label,text){var td=document.createElement('td');td.dataset.title=label;td.textContent=text==null?'':text;tr.appendChild(td);return td;}
  function small(parent,text){var e=document.createElement('small');e.className='d-block text-muted';e.textContent=text;parent.appendChild(e);return e;}
  function action(parent,label,icon,callback,url){var b=document.createElement(url?'a':'button');if(url)b.href=url;else b.type='button';b.className='btn btn-sm btn-icon type-row-action text-secondary';b.title=label;b.setAttribute('aria-label',label);b.dataset.bsToggle='tooltip';var i=document.createElement('i');i.className='fa-solid '+icon;i.setAttribute('aria-hidden','true');b.appendChild(i);if(callback)b.addEventListener('click',callback);parent.appendChild(b);return b;}
  function textButton(parent,text,style,callback){
   var button=document.createElement('button');
   button.type='button';button.className='btn btn-sm '+style;button.textContent=text;
   button.addEventListener('click',callback);parent.appendChild(button);
   return button;
  }
  function showStep(step,focus){
   editorStep=step;
   var publishing=step==='publishing', heading=q('[data-circular-step-title]');
   all('[data-circular-step]').forEach(function(section){section.hidden=section.dataset.circularStep!==step;});
   q('[data-circular-next]').hidden=publishing;
   q('[data-circular-back]').hidden=q('[data-save]').hidden=!publishing;
   heading.textContent=publishing?'الخطوة 2 من 2 · الصلاحيات والنشر':'الخطوة 1 من 2 · بيانات التعميم';
   message(q('[data-editor-message]'),'');
   q('#circularEditor .offcanvas-body').scrollTop=0;
   if(focus)heading.focus();
  }
  function validateDetails(){
   var invalid=all('[data-circular-step="details"] [required]').find(function(input){return !input.value.trim()||!input.checkValidity();});
   var fileInput=q('#circularFile'),file=fileInput.files[0];
   var error=invalid?'استكمل بيانات التعميم المطلوبة.':!editing.id&&!file?'أرفق ملف PDF للتعميم.':
    file&&(!/\.pdf$/i.test(file.name)||file.size>10485760||file.size===0)?'اختر PDF صحيحًا حتى 10 ميجابايت.':'';
   if(!error)return true;
   if(editorStep!=='details')showStep('details',false);
   message(q('[data-editor-message]'),error,true);
   (invalid||fileInput).focus();
   return false;
  }
  q('[data-circular-next]').addEventListener('click',function(){if(!busy&&validateDetails()){showStep('publishing',true);panels();}});
  q('[data-circular-back]').addEventListener('click',function(){if(!busy)showStep('details',true);});

  function openLogs(id,version,fromHistory){
   logID=id;logVersion=version;logPage=1;returnToHistory=!!fromHistory;
   q('[data-log-version]').textContent=version?'حركات الإصدار '+version:'حركات جميع الإصدارات';
   q('[data-log-back]').hidden=!fromHistory;
   function showLogs(){logs.show();loadLogs();}
   if(fromHistory){
    q('#circularVersions').addEventListener('hidden.bs.offcanvas',showLogs,{once:true});
    versions.hide();
   }else showLogs();
  }
  q('[data-log-back]').addEventListener('click',function(){logs.hide();});
  q('#circularLogs').addEventListener('hidden.bs.offcanvas',function(){
   logSequence++;
   if(returnToHistory){returnToHistory=false;versions.show();}
  });

  async function loadVersions(){
   var request=++versionSequence;
   restoreVersion=0;q('[data-restore-panel]').hidden=true;
   q('[data-version-rows]').replaceChildren();message(q('[data-version-message]'),'جارٍ تحميل الإصدارات…');
   try{
    var data=await api('versions',{id:historyID});
    if(request!==versionSequence)return;
    currentVersion=data.currentVersion;
    data.rows.forEach(function(row){
     var tr=document.createElement('tr'), number=cell(tr,'الإصدار',row.Version);
     if(row.IsCurrent)small(number,'الإصدار الحالي');
     if(row.RestoredFromVersion)small(number,'استرجاع من الإصدار '+row.RestoredFromVersion);
     var title=cell(tr,'العنوان والملف',row.Title);
     if(row.Title_EN)small(title,row.Title_EN).dir='ltr';
     small(title,row.FileName||'ملف الإصدار غير محفوظ');
     cell(tr,'التاريخ',row.TimeText||'—');
     var buttons=document.createElement('div');buttons.className='d-flex flex-wrap gap-2';cell(tr,'الإجراءات','').append(buttons);
     textButton(buttons,'سجل الحركات','btn-label-secondary',function(){openLogs(historyID,row.Version,true);});
     if(row.CanRestore&&!rows.some(function(r){return r.ID===historyID&&r.IsArchived;}))textButton(buttons,'استرجاع','btn-label-primary',function(){
      if(busy)return;
      restoreVersion=row.Version;q('[data-restore-text]').textContent='استرجاع الإصدار '+row.Version+'؟';
      q('[data-restore-panel]').hidden=false;q('[data-restore-confirm]').focus();
     });
     q('[data-version-rows]').append(tr);
    });
    message(q('[data-version-message]'),'');
   }catch(e){if(request===versionSequence)message(q('[data-version-message]'),e.message,true);}
  }
  function openVersions(id){
   if(busy)return;
   historyID=id;versions.show();loadVersions();
  }
  q('[data-restore-cancel]').addEventListener('click',function(){restoreVersion=0;q('[data-restore-panel]').hidden=true;});
  q('[data-restore-confirm]').addEventListener('click',async function(){
   if(busy||!restoreVersion)return;
   busy=true;this.disabled=true;q('[data-restore-cancel]').disabled=true;
   var saved=false;
   try{
    var result=await api('restore',{id:historyID,version:currentVersion,fromVersion:restoreVersion});
    saved=true;
    await loadVersions();
    await refresh(result.id);
    message(q('[data-version-message]'),'تم الاسترجاع وحفظ الإصدار '+result.version+'.');
   }catch(e){message(q('[data-version-message]'),saved?'تم الاسترجاع، لكن تعذر تحديث القائمة. أعد فتح الإدارة.':e.message,true);}
   finally{busy=false;this.disabled=false;q('[data-restore-cancel]').disabled=false;}
  });
  function matches(r){var name=q('[data-filter="name"]').value.trim().toLowerCase(),brand=q('[data-filter="brand"]').value,state=q('[data-filter="state"]').value;return (!name||(r.Title+' '+(r.Title_EN||'')+' '+r.Summary+' '+(r.Summary_EN||'')).toLowerCase().includes(name))&&(!brand||String(r.BrandID)===brand)&&(state==='archive'?r.IsArchived:!r.IsArchived&&(!state||r.IsEnabled===(state==='1')));}
  function reset(){all('[data-filter]').forEach(function(e){e.value='';});var dt=table();if(dt)dt.search('');}
  function render(focus){var dt=table(),selected=rows.filter(matches),nodes=selected.map(function(r){var tr=document.createElement('tr');tr.dataset.recordId=r.ID;var name=cell(tr,'العنوان',r.Title);name.className='fw-semibold';small(name,r.Title_EN||'').dir='ltr';cell(tr,'العلامة التجارية',r.BrandName||'تعميم سابق — حدد العلامة عند التعديل');cell(tr,'الجمهور',labels[r.Audience]||r.Audience);var status=cell(tr,'الحالة',''),badge=document.createElement('span');badge.className='badge '+(r.Status==='active'?'bg-label-success':r.Status==='disabled'?'bg-label-secondary':'bg-label-warning');badge.textContent=r.IsArchived?'محذوف':labels[r.Status]||r.Status;status.appendChild(badge);var dates=cell(tr,'التاريخ / الفترة',r.DateText);small(dates,r.HasPeriod?(r.StartLocal.replace('T',' ')+' — '+r.EndLocal.replace('T',' ')):'دون فترة محددة');var version=cell(tr,'الإصدار / الاطلاع','');var versionLink=textButton(version,'','btn-label-primary',function(){openVersions(r.ID);});
   versionLink.setAttribute('aria-label','إصدارات التعميم، الإصدار '+r.Version);
   versionLink.title='إصدارات التعميم';
   versionLink.innerHTML='<i class="bx bx-history me-1" aria-hidden="true"></i><span dir="ltr"></span>';
   versionLink.lastChild.textContent='V'+String(r.Version).padStart(2,'0');
   small(version,'اطلع عليه '+r.ReadCount);var actions=cell(tr,'الإجراءات',''),group=document.createElement('div');group.className='type-flex type-row-actions';actions.appendChild(group);var preview=action(group,'عرض التعميم','fa-eye',null);preview.dataset.circularOpen='1';preview.dataset.circularId=String(r.ID);if(!r.IsArchived){action(group,'تعديل','fa-pen-to-square',function(){openEditor(r.ID);});if(r.BrandID)action(group,r.IsEnabled?'إيقاف':'تفعيل',r.IsEnabled?'fa-pause':'fa-play',function(){stateAction='toggle';pending=r;message(q('[data-state-message]'),'');q('[data-state-text]').textContent=(r.IsEnabled?'إيقاف':'تفعيل')+' «'+r.Title+'»؟';stateModal.show();});}
   action(group,'سجل العمليات والاطلاع','fa-clock-rotate-left',function(){openLogs(r.ID,r.Version,false);});
   action(group,r.IsArchived?'استعادة من المحذوفات':'نقل إلى المحذوفات',r.IsArchived?'fa-trash-arrow-up':'fa-trash-can',function(){
    pending=r;
    stateAction=r.IsArchived?'unarchive':'archive';
    message(q('[data-state-message]'),'');
    q('[data-state-text]').textContent=r.IsArchived?'استعادة «'+r.Title+'» بحالة موقوفة؟':'نقل «'+r.Title+'» إلى المحذوفات وإيقاف عرضه للمستفيدين؟';
    stateModal.show();
   }).classList.toggle('text-danger',!r.IsArchived);
   return tr;});
   all('#ERPTable [data-bs-toggle="tooltip"]').forEach(function(e){var t=bootstrap.Tooltip.getInstance(e);if(t)t.dispose();});if(dt){dt.clear();dt.rows.add(nodes);dt.draw(false);}else q('#ERPTable tbody').replaceChildren.apply(q('#ERPTable tbody'),nodes);all('#ERPTable [data-bs-toggle="tooltip"]').forEach(function(e){bootstrap.Tooltip.getOrCreateInstance(e,{trigger:'hover focus',container:'body'});});
   if(focus&&dt){dt.search('');var index=selected.findIndex(function(r){return r.ID===focus;});var ordered=dt.rows({order:'applied',search:'applied'}).indexes().toArray(),position=ordered.indexOf(index);if(position>=0&&dt.page.len()>0)dt.page(Math.floor(position/dt.page.len())).draw(false);}var saved=focus&&q('tr[data-record-id="'+focus+'"]');if(saved){saved.classList.add('table-primary');saved.scrollIntoView({block:'nearest',behavior:'smooth'});}
  }
  async function refresh(focus){var result=await api('list');rows=result.rows;var current=rows.filter(function(r){return !r.IsArchived;});var brands=q('[data-filter="brand"]'),value=brands.value;brands.replaceChildren(new Option('جميع العلامات التجارية',''));rows.forEach(function(r){if(r.BrandID&&!Array.from(brands.options).some(function(o){return o.value===String(r.BrandID);}))brands.add(new Option(r.BrandName||'علامة غير متاحة',r.BrandID));});brands.value=value;q('[data-stat="total"]').textContent=current.length;q('[data-stat="enabled"]').textContent=current.filter(function(r){return r.IsEnabled;}).length;q('[data-stat="disabled"]').textContent=current.filter(function(r){return !r.IsEnabled;}).length;var saved=rows.find(function(r){return r.ID===focus;});if(saved&&!matches(saved))reset();if(focus&&table())table().search('');render(focus);}
  function panels(){var audience=field('audience').value;all('[data-audience]').forEach(function(p){p.hidden=p.dataset.audience!==audience;});q('[data-period]').hidden=field('period').value!=='1';field('start').required=field('end').required=field('period').value==='1';all('[data-target]').forEach(function(s){if(jQuery(s).data('select2'))jQuery(s).trigger('change.select2');});}
  function scoped(selected){var removed=0;all('[data-target]').forEach(function(select){var kind=select.dataset.target,chosen=selected?selected.filter(function(t){return t.Kind===kind;}).map(function(t){return String(t.TargetID);}):Array.from(select.selectedOptions).map(function(o){return o.value;});if(jQuery(select).data('select2'))jQuery(select).select2('close');select.replaceChildren();lookups.filter(function(l){return l.Kind===kind&&(kind==='customer'?!!field('brand').value&&String(l.BrandIDs||'').split(',').includes(field('brand').value):(kind!=='branch'&&kind!=='employee')||String(l.BrandID)===field('brand').value);}).forEach(function(l){select.add(new Option(l.Title,l.ID,false,chosen.includes(String(l.ID))));});removed+=chosen.length-Array.from(select.selectedOptions).length;select.disabled=!select.options.length;if(!jQuery(select).data('select2'))jQuery(select).select2({dir:'rtl',width:'100%',dropdownParent:jQuery(q('#circularEditor')),placeholder:'ابحث واختر',language:{noResults:function(){return 'لا توجد نتائج';}}});jQuery(select).trigger('change.select2');});q('[data-scope-note]').textContent=(field('brand').value?'الأسماء والفروع ضمن العلامة المختارة فقط.':'اختر العلامة التجارية أولًا.')+(removed?' أُزيلت اختيارات غير متاحة للعلامة الحالية.':'');}
  async function openEditor(id){if(busy)return;var token=++sequence;q('[data-add]').disabled=true;try{var data=await api('editor',{id:id});if(token!==sequence)return;lookups=data.lookups;var item=data.item||{};editing={id:id,version:item.Version||0};message(q('[data-editor-message]'),'');field('brand').replaceChildren(new Option('اختر العلامة التجارية',''));lookups.filter(function(l){return l.Kind==='brand';}).forEach(function(l){field('brand').add(new Option(l.Title,l.ID));});if(item.BrandID&&!Array.from(field('brand').options).some(function(o){return o.value===String(item.BrandID);}))field('brand').add(new Option('العلامة السابقة غير متاحة — اختر علامة فعالة',item.BrandID));field('brand').value=item.BrandID||'';field('audience').value=item.Audience||'all';field('titleAr').value=item.Title||'';field('titleEn').value=item.Title_EN||'';field('summaryAr').value=item.Summary||'';field('summaryEn').value=item.Summary_EN||'';var now=new Date();now=new Date(now.getTime()-now.getTimezoneOffset()*60000);field('date').value=item.CircularDate?item.CircularDate.slice(0,10):now.toISOString().slice(0,10);field('period').value=item.HasPeriod?'1':'0';field('start').value=item.HasPeriod?(item.StartLocal||''):'';field('end').value=item.HasPeriod?(item.EndLocal||''):'';field('enabled').checked=id?item.IsEnabled:true;field('download').checked=!!item.AllowDownload;q('#circularFile').value='';q('[data-file-note]').textContent=item.FileName?'الملف الحالي: '+item.FileName+' — اترك الرفع فارغًا للاحتفاظ به.':'ملف PDF مطلوب، حتى 10 ميجابايت.';q('#circularEditorTitle').textContent=id?'تعديل التعميم':'إضافة تعميم';scoped(data.targets);panels();showStep('details',false);editor.show();}catch(e){message(q('[data-message]'),e.message,true);}finally{q('[data-add]').disabled=false;}}
  q('[data-add]').addEventListener('click',function(){openEditor(0);});field('brand').addEventListener('change',function(){scoped();});field('audience').addEventListener('change',panels);field('period').addEventListener('change',panels);q('#circularEditor').addEventListener('shown.bs.offcanvas',panels);
  q('[data-save]').addEventListener('click',async function(){
   if(busy||editorStep!=='publishing'||!validateDetails())return;
   var file=q('#circularFile').files[0];
   if(field('period').value==='1'&&(!field('start').value||!field('end').value||field('end').value<=field('start').value)){
    message(q('[data-editor-message]'),'حدد فترة نشر صحيحة تنتهي بعد وقت البدء.',true);
    (field('start').value?field('end'):field('start')).focus();return;
   }
var data=Object.assign({},editing);all('[data-field]').forEach(function(e){data[e.dataset.field]=e.type==='checkbox'?(e.checked?'1':'0'):e.value;});all('[data-target]').forEach(function(e){data[e.dataset.target]=e.closest('[data-audience]').dataset.audience===data.audience?Array.from(e.selectedOptions).map(function(o){return o.value;}).join(','):'';});if(!['all','allCustomers'].includes(data.audience)&&!['role','branch','department','shift','employee','customer','customerType'].some(function(k){return data[k];})){message(q('[data-editor-message]'),'اختر مستهدفًا واحدًا على الأقل.',true);return;}busy=true;var previous=all('#circularEditor input,#circularEditor select,#circularEditor textarea,#circularEditor button').map(function(e){var p=e.disabled;e.disabled=true;return [e,p];}),written=false;try{var saved=await api('save',data,file);written=true;editor.hide();await refresh(saved.id);message(q('[data-message]'),'تم حفظ التعميم وتحديث الجدول. تُرسل التنبيهات عند إتاحته.');}catch(e){message(q(written?'[data-message]':'[data-editor-message]'),written?'تم الحفظ، لكن تعذر عرض القائمة الجديدة. أعد فتح الإدارة قبل تكرار الحفظ.':e.message,true);}finally{busy=false;previous.forEach(function(p){p[0].disabled=p[1];});}});
  q('[data-state-confirm]').addEventListener('click',async function(){if(!pending||busy)return;busy=true;this.disabled=true;try{var result=await api(stateAction,{id:pending.ID,version:pending.Version,enabled:pending.IsEnabled?'0':'1'});stateModal.hide();pending=null;await refresh(stateAction==='archive'?null:result.id);
   message(q('[data-message]'),stateAction==='archive'?'تم نقل التعميم إلى المحذوفات.':stateAction==='unarchive'?'تمت استعادة التعميم بحالة موقوفة.':'تم تحديث الحالة وحفظ إصدار جديد.');}catch(e){message(q('[data-state-message]'),e.message,true);}finally{busy=false;this.disabled=false;}});
  async function loadLogs(){var token=++logSequence;q('[data-log-rows]').replaceChildren();message(q('[data-log-message]'),'جارٍ تحميل السجل…');q('[data-log-prev]').disabled=q('[data-log-next]').disabled=true;try{var data=await api(logVersion?'versionLogs':'logs',{id:logID,page:logPage,version:logVersion});if(token!==logSequence)return;q('[data-log-rows]').replaceChildren();data.rows.forEach(function(r){var tr=document.createElement('tr');cell(tr,'الإصدار',r.Version);cell(tr,'العملية',labels[r.Action]||r.Action);var actor=cell(tr,'المنفذ',r.ActorName);small(actor,(labels[r.ActorKind]||r.ActorKind)+' · '+r.ActorID+(r.EmployeeNumber?' · رقم الموظف '+r.EmployeeNumber:''));var source=cell(tr,'المصدر',labels[r.Source]||r.Source);if(r.DeviceID)small(source,'الجهاز: '+r.DeviceID+' · التطبيق: '+(r.AppVersion||'—'));var time=cell(tr,'التاريخ',r.TimeText);if(r.OccurredAtUtc)small(time,'وقت الجهاز: '+r.OccurredAtUtc.replace('T',' ')+' UTC');cell(tr,'حالة البريد',(labels[r.MailStatus]||r.MailStatus||'—')+(r.ErrorCode?' · '+(mailReasons[r.ErrorCode]||'تعذر الإرسال'):''));q('[data-log-rows]').appendChild(tr);});q('[data-log-count]').textContent=data.total?data.total+' عملية · الصفحة '+logPage:'لا توجد حركات مسجلة';q('[data-log-prev]').disabled=logPage<=1;q('[data-log-next]').disabled=logPage*50>=data.total;message(q('[data-log-message]'),'');}catch(e){if(token===logSequence)message(q('[data-log-message]'),e.message,true);}}
  q('[data-log-prev]').addEventListener('click',function(){if(logPage>1){logPage--;loadLogs();}});q('[data-log-next]').addEventListener('click',function(){logPage++;loadLogs();});all('[data-filter]').forEach(function(e){e.addEventListener(e.tagName==='SELECT'?'change':'input',function(){render();});});q('[data-reset]').addEventListener('click',function(){reset();render();});root.addEventListener('keydown',function(e){if(e.key==='Enter'&&e.target.matches('input,select'))e.preventDefault();});
  refresh().then(function(){var query=new URL(location.href).searchParams;if(query.get('new')==='1')openEditor(0);else if(query.get('edit'))openEditor(Number(query.get('edit')));else if(query.get('logs'))openLogs(Number(query.get('logs')),null,false);}).catch(function(e){message(q('[data-message]'),e.message,true);});
 });});
}());
