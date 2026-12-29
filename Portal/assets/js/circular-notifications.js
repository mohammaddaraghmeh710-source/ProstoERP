(function(){
 'use strict';
 document.addEventListener('DOMContentLoaded',function(){
  var button=document.querySelector('[data-circular-notifications]');if(!button)return;
  var list=document.querySelector('[data-notice-items]'),badge=document.querySelector('[data-notice-count]'),busy=false,refreshAgain=false;
  var feedbackLabels={1:'تم تقديم الطلب',2:'رد جديد على الطلب'},correspondenceLabels={soon:'أقل من 24 ساعة على موعد التكليف',overdue:'تجاوز موعد التكليف',created:'تم إنشاء المراسلة',reply:'رد جديد',read:'تمت قراءة الرسائل',closed:'تم إنهاء المراسلة',transfer:'تم نقل المسؤولية',archived:'تمت أرشفة المراسلة',updated:'تحديث على المراسلة'};
  async function refresh(){
   if(busy){refreshAgain=true;return;}busy=true;
   try{
    var response=await fetch('/CircularNotifications.aspx',{credentials:'same-origin',cache:'no-store'});if(!response.ok)throw new Error();
    var data=await response.json(),entries=(data.rows||[]).map(function(row){return {row:row,kind:'circular',time:row.ModifiedUtc};}).concat((data.feedback||[]).map(function(row){return {row:row,kind:'feedback',time:row.SendDate};})).concat((data.correspondence||[]).map(function(row){return {row:row,kind:'correspondence',time:row.SendDate};}));
    if(!data.customer && Number.isFinite(data.unreadCorrespondence)) document.querySelectorAll('[data-correspondence-count]').forEach(function(count){count.textContent=data.unreadCorrespondence;});
    entries=entries.concat((data.hr||[]).map(function(row){return {row:row,kind:'hr',time:row.SendDate};}));
    entries=entries.concat((data.guideNotes||[]).map(function(row){return {row:row,kind:'guide-note',time:row.CreatedUtc};}));
    entries.sort(function(a,b){return String(b.time||'').localeCompare(String(a.time||''));});
    list.replaceChildren();badge.hidden=!entries.length;badge.textContent=entries.length;button.setAttribute('aria-label','الإشعارات'+(entries.length?'، '+entries.length+' إشعار غير مقروء':''));
    list.className=entries.length?'list-group list-group-flush':'p-4 text-center text-muted';if(!entries.length)list.textContent='لا توجد إشعارات حاليًا.';
    entries.forEach(function(entry){
     var row=entry.row,feedback=entry.kind==='feedback',correspondence=entry.kind==='correspondence',link=document.createElement('a');link.className='list-group-item list-group-item-action py-3';link.dataset.noticeKind=entry.kind;
     link.href=(feedback?(data.customer?'/CustomerPortal/Support.aspx?id=':'/Modules/SupportDesk/Index.aspx?id='):(data.customer?'/CustomerPortal/Circulars.aspx?ID=':'/Modules/Circulars/Index.aspx?ID='))+encodeURIComponent(row.ID);
     if(correspondence){link.href='/Modules/Correspondence/ManageCorrespondence.aspx?ID='+encodeURIComponent(row.ID)+'&notice='+encodeURIComponent(row.NoticeID);link.dataset.correspondenceThread=row.ID;link.dataset.correspondenceNotice=row.NoticeID;}
     var title=document.createElement('strong');title.className='d-block';title.textContent=row.Title;
     var info=document.createElement('small');info.className='text-muted';info.textContent=feedback?(String(row.TypeName||'').trim()||'طلب')+' · '+(feedbackLabels[row.NotificationType]||'تحديث على الطلب'):'تعميم جديد · الإصدار '+row.Version;
     if(correspondence)info.textContent='مراسلة · '+(correspondenceLabels[row.EventType]||correspondenceLabels.updated)+(row.ActorName?' · '+row.ActorName:'');
     if(entry.kind==='hr'&&row.EventType==='waiting'){
      link.href='/Modules/HR_Workflows/'+(row.Kind==='vacation'?'Vacation':'Leave')+'Report.aspx?waiting='+encodeURIComponent(row.ID);
      info.textContent='الطلب رقم '+row.ID+' بانتظار توفر مسؤول اعتماد';
     }else if(entry.kind==='hr'){link.href='/Modules/Employees/Requests/'+(row.EventType==='action'?'PendingRequests':row.Kind==='vacation'?'VacationRequests':'LeaveRequests')+'.aspx?kind='+encodeURIComponent(row.Kind)+'&id='+encodeURIComponent(row.ID);info.textContent=(row.Kind==='vacation'?'إجازة':'مغادرة')+' · '+({action:'طلب بحاجة إلى إجراء',approved:'تمت الموافقة النهائية',rejected:'تم رفض الطلب'}[row.EventType]||'تحديث');}
     if(entry.kind==='guide-note'){
      link.href=row.Kind==='category'?'/Modules/SystemGuides/Manage.aspx?category='+encodeURIComponent(row.TargetID):'/Modules/SystemGuides/Sections.aspx?id='+encodeURIComponent(row.GuideID);
      link.href+='&notes='+encodeURIComponent(row.Kind)+'&noteTarget='+encodeURIComponent(row.TargetID);
      if(row.Kind==='section')link.href+='#guide-section-'+encodeURIComponent(row.TargetID);
      title.textContent='ملاحظة على '+(row.Kind==='category'?'التصنيف':'القسم')+' · '+row.Title;
      info.textContent=row.AuthorName+' · ملاحظة جديدة';
     }
     link.append(title,info);
     if(entry.kind==='hr' && row.EventType==='rejected' && row.RejectionReason && row.RejectionReason.trim()){
      var reason=document.createElement('small');
      reason.className='d-block mt-1 text-body';
      var label=document.createElement('strong');
      label.textContent='سبب الرفض';
      var comment=document.createElement('bdi');
      comment.dir='auto';
      comment.textContent=row.RejectionReason;
      reason.append(label,' · ',comment);
      link.appendChild(reason);
     }
     list.appendChild(link);
    });
   }catch(error){badge.hidden=true;list.className='p-4 text-center text-muted';list.textContent='تعذر تحميل الإشعارات حاليًا.';}finally{busy=false;if(refreshAgain){refreshAgain=false;refresh();}}
  }
  function openCorrespondence(link){
   bootstrap.Dropdown.getOrCreateInstance(button).hide();
   if(document.querySelector('.correspondence-workspace') && window.CorrespondenceChat){window.CorrespondenceChat.select(link.dataset.correspondenceThread,link.href,false,link.dataset.correspondenceNotice);return;}
   window.location.assign(link.href);
  }
  list.addEventListener('click',function(event){var link=event.target.closest('[data-correspondence-thread]');if(!link || event.button!==0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey)return;event.preventDefault();openCorrespondence(link);});
  document.addEventListener('hr-request-updated',refresh);
  document.addEventListener('guide-notes-updated',refresh);
  document.addEventListener('correspondence-read',refresh);
  button.addEventListener('click',refresh);document.addEventListener('circular-read',refresh);document.addEventListener('feedback-read',refresh);document.addEventListener('feedback-updated',refresh);document.addEventListener('visibilitychange',function(){if(!document.hidden)refresh();});setInterval(function(){if(!document.hidden)refresh();},30000);refresh();
 });
}());
