(() => {
 'use strict';
 const page=document.body,kind=page.dataset.kind,isVacation=kind==='vacation',form=document.getElementById('requestForm');
 const $=id=>document.getElementById(id);
 const esc=value=>String(value??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
 const dateText=value=>value?value.split('-').reverse().join('/'):'';
 const day=value=>{const [y,m,d]=value.split('-').map(Number);return Date.UTC(y,m-1,d);};
 const duration=()=>{
  if(isVacation){if(!$('startDate').value||!$('endDate').value)return '';const days=(day($('endDate').value)-day($('startDate').value))/86400000+1;return days>0?(days===1?'يوم واحد':days===2?'يومان':days+' '+(days<=10?'أيام':'يومًا')):'';}
  if(!$('startTime').value||!$('endTime').value)return '';const minutes=t=>t.split(':').reduce((h,m)=>Number(h)*60+Number(m));const total=minutes($('endTime').value)-minutes($('startTime').value);if(total<=0)return '';const hours=Math.floor(total/60),mins=total%60;const parts=[];if(hours)parts.push(hours===1?'ساعة':hours===2?'ساعتان':hours+' ساعات');if(mins)parts.push(mins+' دقيقة');return parts.join(' و');
 };
 function showModal(title,body){$('requestModalTitle').textContent=title;$('requestModalBody').innerHTML=body;bootstrap.Modal.getOrCreateInstance($('requestModal')).show();}
 const details=items=>'<dl class="mb-0">'+items.map(([name,value])=>'<div class="summary-line"><dt>'+esc(name)+'</dt><dd>'+esc(value||'—')+'</dd></div>').join('')+'</dl>';
 const selectedAttachments=[];
 const attachmentMarkup=files=>files.length?'<h3 class="h6 mt-4 mb-3">المرفقات</h3>'+files.map(file=>'<div class="request-attachment"><i class="bx bx-paperclip bx-sm text-primary" aria-hidden="true"></i><div class="file-info"><span>'+esc(file.name)+'</span><small class="d-block text-muted">'+esc(file.description||'ملف مختار للمعاينة المحلية فقط')+'</small></div><a class="btn btn-sm btn-label-primary" href="'+esc(file.url)+'" target="_blank" rel="noopener noreferrer" aria-label="معاينة المرفق '+esc(file.name)+'">معاينة</a></div>').join(''):'<div class="text-muted small mt-4"><i class="bx bx-paperclip me-1" aria-hidden="true"></i>لا توجد مرفقات لهذا الطلب.</div>';
 function clearAttachments(){selectedAttachments.forEach(file=>URL.revokeObjectURL(file.url));selectedAttachments.length=0;}
 document.querySelectorAll('[data-request-search]').forEach(select=>{
  const field=jQuery(select);field.wrap('<div class="position-relative"></div>');
  field.select2({width:'100%',dir:'rtl',minimumResultsForSearch:0,dropdownParent:field.parent(),placeholder:select.options[0].text,allowClear:true,language:{noResults:()=> 'لا توجد نتائج مطابقة',searching:()=> 'جارٍ البحث...'}});
  field.on('select2:open',()=>{const search=field.parent()[0].querySelector('.select2-search__field');if(search){search.placeholder=select.dataset.requestSearch;search.setAttribute('aria-label',select.dataset.requestSearch);search.focus();}});
  field.on('change',()=>select.dispatchEvent(new Event('input',{bubbles:true})));
 });
 if(form){
  const period=()=>isVacation?[$('startDate').value,$('endDate').value].filter(Boolean).map(dateText).join(' – '):dateText($('leaveDate').value);
  const update=()=>{
   $('summaryType').textContent=$('requestType').value||'لم يُحدد';$('summaryAlternate').textContent=$('alternateEmployee').value?$('alternateEmployee').selectedOptions[0].text:'لم يُحدد';$('summaryPeriod').textContent=period()||'لم تُحدد';$('summaryDuration').textContent=duration()||'—';
   const files=[...$('attachments').files];$('attachmentNames').textContent=files.map(f=>f.name).join('، ');
  };
  form.addEventListener('input',update);form.addEventListener('change',update);
  $('attachments').addEventListener('change',()=>{clearAttachments();for(const file of $('attachments').files){const safe=/\.(pdf|png|jpe?g)$/i.test(file.name)&&['application/pdf','image/png','image/jpeg',''].includes(file.type);if(safe)selectedAttachments.push({name:file.name,url:URL.createObjectURL(file)});}update();});
  form.addEventListener('reset',()=>setTimeout(()=>{clearAttachments();jQuery('[data-request-search]').trigger('change.select2');$('formError').classList.add('d-none');update();},0));
  form.addEventListener('submit',event=>{
   event.preventDefault();const error=$('formError');error.classList.add('d-none');
   if(!$('requestType').value){error.textContent='اختر نوع الإجازة أو المغادرة.';error.classList.remove('d-none');jQuery('#requestType').select2('open');return;}
   if(!duration()){error.textContent=isVacation?'يجب أن يكون تاريخ نهاية الإجازة مساويًا لتاريخ البداية أو بعده.':'يجب أن يكون وقت العودة بعد وقت المغادرة في اليوم المحدد.';error.classList.remove('d-none');error.scrollIntoView({block:'center',behavior:'smooth'});return;}
   const values=[['نوع الطلب',isVacation?'إجازة':'مغادرة'],['التصنيف',$('requestType').value],['الموظف البديل',$('alternateEmployee').value?$('alternateEmployee').selectedOptions[0].text:'لم يُحدد'],['التاريخ / الفترة',period()]];
   if(!isVacation)values.push(['وقت المغادرة',$('startTime').value],['وقت العودة',$('endTime').value]);
   values.push(['المدة'+(isVacation?' التقويمية':''),duration()],['سبب الطلب',$('reason').value],['ملاحظات',$('notes').value],['رقم التواصل',$('phone').value],['المرفقات',[...$('attachments').files].map(f=>f.name).join('، ')]);
   showModal('معاينة طلب '+(isVacation?'إجازة':'مغادرة'),'<div class="alert alert-info">هذه معاينة فقط؛ لم يتم إرسال الطلب أو حفظه.</div>'+details(values)+attachmentMarkup(selectedAttachments));
  });
  update();return;
 }
 const samples=isVacation?[
  {id:'DEMO-VAC-001',type:'إجازة سنوية',date:'2026-10-25',start:'2026-11-02',end:'2026-11-04',duration:'3 أيام',status:'قيد المراجعة'},
  {attachments:[{name:'مرفق طبي — مثال توضيحي.svg',url:'SampleAttachment.svg',description:'مرفق توضيحي للواجهة؛ لا يتضمن بيانات طبية'}],id:'DEMO-VAC-002',type:'إجازة مرضية خارج المستشفى',date:'2026-10-20',start:'2026-10-21',end:'2026-10-21',duration:'يوم واحد',status:'مقبول'},
  {id:'DEMO-VAC-003',type:'إجازة متفرقة',date:'2026-10-14',start:'2026-10-18',end:'2026-10-19',duration:'يومان',status:'مرفوض'},
  {id:'DEMO-VAC-004',type:'إجازة سنوية',date:'2026-10-10',start:'2026-10-15',end:'2026-10-16',duration:'يومان',status:'ملغى'}
 ]:[
  {attachments:[{name:'مستند توضيحي للمغادرة.svg',url:'SampleAttachment.svg',description:'مرفق توضيحي للواجهة'}],id:'DEMO-LV-001',type:'مغادرة شخصية',date:'2026-10-30',start:'2026-11-01',time:'10:00 – 12:00',duration:'ساعتان',status:'قيد المراجعة'},
  {id:'DEMO-LV-002',type:'مغادرة عمل',date:'2026-10-24',start:'2026-10-25',time:'09:00 – 10:30',duration:'ساعة و30 دقيقة',status:'مقبول'},
  {id:'DEMO-LV-003',type:'مغادرة مرضية',date:'2026-10-18',start:'2026-10-19',time:'11:00 – 12:00',duration:'ساعة',status:'مرفوض'},
  {id:'DEMO-LV-004',type:'مغادرة شخصية غير مقطوعة من الإجازات',date:'2026-10-12',start:'2026-10-13',time:'13:00 – 14:00',duration:'ساعة',status:'ملغى'}
 ];
 const colors={'قيد المراجعة':'warning','مقبول':'success','مرفوض':'danger','ملغى':'secondary'};
 function render(){
  const term=$('search').value.trim().toLocaleLowerCase('ar'),status=$('status').value,from=$('filterFrom').value,to=$('filterTo').value;
  const invalid=from&&to&&from>to;$('filterError').textContent=invalid?'تاريخ البداية يجب ألا يتجاوز تاريخ النهاية.':'';
  const rows=invalid?[]:samples.filter(r=>(!term||(r.id+' '+r.type).toLocaleLowerCase('ar').includes(term))&&(!status||r.status===status)&&(!from||r.date>=from)&&(!to||r.date<=to));
  $('requestRows').innerHTML=rows.map(r=>'<tr><td data-label="رقم الطلب"><span><span dir="ltr" class="fw-semibold">'+esc(r.id)+'</span><small class="text-muted">تاريخ التقديم: '+dateText(r.date)+'</small></span></td><td data-label="النوع">'+esc(r.type)+'</td><td data-label="'+(isVacation?'الفترة':'التاريخ والوقت')+'"><span>'+dateText(r.start)+(isVacation?' – '+dateText(r.end):'<small dir="ltr">'+esc(r.time)+'</small>')+'</span></td><td data-label="المدة">'+esc(r.duration)+'</td><td data-label="الحالة"><span class="badge bg-label-'+colors[r.status]+'">'+esc(r.status)+'</span></td><td data-label="الإجراء"><button type="button" class="btn btn-sm btn-label-primary" data-request="'+r.id+'" aria-label="عرض تفاصيل الطلب '+r.id+'"><i class="bx bx-show me-1"></i>التفاصيل</button></td></tr>').join('');
  $('noRequests').classList.toggle('d-none',rows.length!==0);$('resultCount').textContent='عرض '+rows.length+' من '+samples.length+' طلبات توضيحية';
 }
 ['search','status','filterFrom','filterTo'].forEach(id=>$(id).addEventListener(id==='search'?'input':'change',render));
 $('clearFilters').addEventListener('click',()=>{['search','status','filterFrom','filterTo'].forEach(id=>$(id).value='');render();});
 $('requestRows').addEventListener('click',event=>{
  const button=event.target.closest('[data-request]');if(!button)return;const row=samples.find(r=>r.id===button.dataset.request);if(!row)return;
  const decision=row.status==='قيد المراجعة'?'الطلب بانتظار المراجعة.':row.status==='مقبول'?'تم قبول الطلب في هذا المثال.':row.status==='مرفوض'?'تم رفض الطلب في هذا المثال.':'أُلغي الطلب في هذا المثال.';
  showModal('تفاصيل الطلب '+row.id,'<p class="text-muted small">بيانات توضيحية لمعاينة واجهة المتابعة</p>'+details([['رقم الطلب',row.id],['النوع',row.type],['تاريخ التقديم',dateText(row.date)],['الفترة',dateText(row.start)+(isVacation?' – '+dateText(row.end):' / '+row.time)],['المدة',row.duration],['الحالة',row.status],['الموظف البديل','أحمد — موظف توضيحي']])+attachmentMarkup(row.attachments||[])+'<h3 class="h6 mt-4 mb-3">متابعة حالة الطلب</h3><ul class="request-timeline"><li><strong>تم تسجيل الطلب</strong><small class="text-muted d-block mt-1">'+dateText(row.date)+'</small></li><li><strong>'+esc(row.status)+'</strong><p class="text-muted small mt-1 mb-0">'+decision+'</p></li></ul>');
 });
 render();
})();
