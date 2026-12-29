(function () {
  'use strict';
  document.addEventListener('DOMContentLoaded', function () { jQuery(function () {
    var root=document.getElementById('contentManager');if(!root)return;
    var pages=root.dataset.kind==='pages',kind=root.dataset.kind,rows=[],customers=[],editing={},pendingDelete=null,opening=0,busy=false,imageUrl=null;
    var q=function(s){return root.querySelector(s);},all=function(s){return Array.from(root.querySelectorAll(s));},field=function(n){return q('[data-field="'+n+'"]');};
    var editor=bootstrap.Offcanvas.getOrCreateInstance(q('#contentEditor')),deleteModal=bootstrap.Modal.getOrCreateInstance(q('#contentDeleteModal')),linksModal=bootstrap.Modal.getOrCreateInstance(q('#contentLinksModal'));
    var historyModal=pages?null:bootstrap.Modal.getOrCreateInstance(q('#newsHistoryModal'));
    var pendingRestore=null,historySequence=0,restoreButton=null,previewButton=null;
    var pageSteps=pages?window.informationPageSteps.create(q('#contentEditor'),
      Object.fromEntries(all('[data-field]').map(function(input){return [input.dataset.field,input];}))):null;
    function message(target,text,error){target.replaceChildren();if(!text)return;var box=document.createElement('div');box.className='alert '+(error?'alert-danger':'alert-success');box.textContent=text;target.appendChild(box);}
    async function api(action,data,file){
      var body=new FormData();body.append('payload',JSON.stringify(data||{}));if(file)body.append('image',file);
      var response=await fetch('/Modules/ContentManagementAjax.aspx?kind='+kind+'&action='+action,{method:'POST',credentials:'same-origin',headers:{'X-Content-CSRF':root.dataset.token},body:body});
      var result;try{result=await response.json();}catch(e){throw new Error('تعذر الاتصال بالخادم؛ تحقق من الدخول وأعد المحاولة.');}
      if(!response.ok)throw new Error(result.message||'تعذر تنفيذ العملية.');return result;
    }
    function table(){return window.jQuery&&jQuery.fn.dataTable&&jQuery.fn.dataTable.isDataTable('#ERPTable')?jQuery('#ERPTable').DataTable():null;}
    function textCell(row,label,value){var td=document.createElement('td');td.dataset.title=label;td.textContent=value==null?'':value;row.appendChild(td);return td;}
    function action(container,name,icon,callback,url){var button=document.createElement(url?'a':'button');if(url)button.href=url;else button.type='button';button.className='btn btn-sm btn-icon type-row-action text-secondary';button.title=name;button.setAttribute('aria-label',name);button.setAttribute('data-bs-toggle','tooltip');var i=document.createElement('i');i.className='fa-solid '+icon;i.setAttribute('aria-hidden','true');button.appendChild(i);if(callback)button.addEventListener('click',callback);container.appendChild(button);}
    function matches(r){var search=q('[data-filter="name"]').value.trim().toLowerCase(),brand=q('[data-filter="brand"]').value,status=q('[data-filter="status"]').value,archive=q('[data-filter="archive"]').value;
      return r.deleted===(archive==='1')&&(!search||(r.nameAr+' '+r.nameEn+' '+r.summary).toLowerCase().includes(search))&&(!brand||r.brands.includes(Number(brand)))&&(!status||(pages?r.active===(status==='1'):r.status===status));
    }
    function render(focus){
      var dt=table(),visible=rows.filter(matches),nodes=visible.map(function(r){
        var tr=document.createElement('tr');tr.dataset.recordId=r.id;
        var title=textCell(tr,'العنوان',''),ar=document.createElement('div'),en=document.createElement('small');ar.className='fw-semibold type-record-name';ar.textContent=r.nameAr;en.className='text-muted d-block';en.dir='ltr';en.textContent=r.nameEn;title.append(ar,en);
        if(pages){var audience=document.createElement('small');audience.className='text-muted d-block';audience.textContent=r.audience;title.appendChild(audience);}
        else{
          var headline=document.createElement('div'),labels=document.createElement('div');
          headline.className='d-flex align-items-center gap-2';
          if(r.image){
            var image=document.createElement('img');image.src=r.image;image.alt='';image.width=40;image.height=32;
            image.loading='lazy';image.className='rounded';image.style.objectFit='cover';headline.appendChild(image);
          }
          labels.append(ar,en);
          if(r.articleDate){var articleDate=document.createElement('small');articleDate.className='text-muted d-block';articleDate.textContent=r.articleDate;labels.appendChild(articleDate);}
          headline.appendChild(labels);title.appendChild(headline);
        }
        textCell(tr,'العلامة التجارية',r.brandNames||'غير محددة');var state=textCell(tr,'الحالة',''),badge=document.createElement('span');badge.className='badge '+(r.deleted?'bg-label-secondary':r.status==='مجدول'?'bg-label-info':(pages?r.active:r.status==='منشور')?'bg-label-success':'bg-label-secondary');badge.textContent=r.status;state.appendChild(badge);
        textCell(tr,'فترة العرض',r.dateText);textCell(tr,'الترتيب',r.order);
        var version=textCell(tr,'الإصدار','');if(pages){var a=document.createElement('a');a.href='History.aspx?ID='+r.id;a.className='btn btn-sm btn-label-primary';a.title='إصدارات الصفحة';a.setAttribute('aria-label','إصدارات الصفحة، الإصدار '+r.version);a.innerHTML='<i class="bx bx-history me-1" aria-hidden="true"></i><span dir="ltr"></span>';a.lastChild.textContent='V'+String(r.version).padStart(2,'0');version.appendChild(a);}else{
          var versionButton=document.createElement('button');versionButton.type='button';versionButton.className='btn btn-sm btn-label-primary';
          versionButton.classList.add('news-version');versionButton.innerHTML='<i class="bx bx-history" aria-hidden="true"></i><span dir="ltr"></span>';versionButton.lastChild.textContent='V'+String(r.version).padStart(2,'0');versionButton.title='عرض إصدارات الخبر';versionButton.setAttribute('aria-label','إصدارات خبر '+r.nameAr+'، الإصدار الحالي '+r.version);
          versionButton.addEventListener('click',function(){openNewsHistory(r,false,versionButton);});version.appendChild(versionButton);
        }
        var actions=textCell(tr,'الإجراءات',''),group=document.createElement('div');group.className='type-flex type-row-actions';actions.appendChild(group);
        if(pages){action(group,'معاينة','fa-eye',null,'View.aspx?preview=1&ID='+r.id);action(group,'رابط الصفحة','fa-link',function(){q('#employeePageUrl').value=new URL('/Modules/Information_Pages/View.aspx?ID='+r.id,location.origin).href;q('#customerPageUrl').value=new URL('/CustomerPortal/InformationPage.aspx?id='+r.id,location.origin).href;q('[data-copy-status]').textContent='';linksModal.show();});}
        else{action(group,'سجل حركات الخبر','fa-clock-rotate-left',function(event){openNewsHistory(r,true,event.currentTarget);});}
        if(!r.deleted){action(group,'تعديل','fa-pen-to-square',function(){openEditor(r.id);});action(group,'حذف','fa-trash-can',function(){pendingDelete=r;q('[data-delete-name]').textContent=r.nameAr;message(q('[data-delete-message]'),'');deleteModal.show();});}
        return tr;
      });
      all('#ERPTable [data-bs-toggle="tooltip"]').forEach(function(el){var instance=bootstrap.Tooltip.getInstance(el);if(instance)instance.dispose();});
      if(dt){dt.clear();dt.rows.add(nodes);dt.draw(false);}else{q('#ERPTable tbody').replaceChildren.apply(q('#ERPTable tbody'),nodes);}
      all('[data-bs-toggle="tooltip"]').forEach(function(el){bootstrap.Tooltip.getOrCreateInstance(el,{trigger:'hover focus',container:'body'});});
      if(focus){var index=visible.findIndex(function(r){return r.id===focus;});if(index>=0){if(dt){dt.search('');var indexes=dt.rows({order:'applied',search:'applied'}).indexes().toArray(),position=indexes.indexOf(index);if(dt.page.len()>0)dt.page(Math.floor(position/dt.page.len())).draw(false);}var node=q('tr[data-record-id="'+focus+'"]');if(node){node.classList.add('table-primary');node.scrollIntoView({block:'nearest',behavior:'smooth'});}}}
    }
    async function refresh(focus){
      var data=await api('list');rows=data.rows;var filter=q('[data-filter="brand"]'),previous=filter.value;filter.replaceChildren(new Option('جميع العلامات التجارية',''));
      data.brands.forEach(function(b){filter.add(new Option(b.Title_Ar,b.ID));});rows.forEach(function(r){r.brands.forEach(function(id){if(!Array.from(filter.options).some(function(o){return o.value===String(id);}))filter.add(new Option(r.brandNames+' (غير فعالة)',id));});});filter.value=previous;
      var current=rows.filter(function(r){return !r.deleted;}),published=current.filter(function(r){return pages?r.active:r.status==='منشور';}).length;q('[data-stat="total"]').textContent=current.length;q('[data-stat="active"]').textContent=published;q('[data-stat="inactive"]').textContent=current.length-published;
      var revealed=false,record=rows.find(function(r){return r.id===focus;});if(record&&!matches(record)){resetFilters(false);revealed=true;}var dt=table();if(focus&&dt)dt.search('');render(focus);return revealed;
    }
    function resetFilters(draw){all('[data-filter]').forEach(function(el){el.value=el.dataset.filter==='archive'?'0':'';});var dt=table();if(dt)dt.search('');if(draw!==false)render();}
    function access(){
      var audience=field('audience').value;q('[data-employee-scope]').hidden=audience!=='employees';q('[data-customer-scope]').hidden=audience!=='customers';q('[data-everyone]').hidden=audience!=='all';q('[data-role-options]').hidden=field('employeeScope').value!=='selected';q('[data-customer-selection]').hidden=field('customerScope').value!=='selected';q('[data-schedule]').hidden=field('mode').value!=='scheduled';if(pages&&!q('[data-customer-scope]').hidden&&!q('[data-customer-selection]').hidden&&jQuery(q('#contentCustomers')).data('select2'))jQuery(q('#contentCustomers')).trigger('change.select2');
    }
    function scopedCustomers(selected){
      var select=q('#contentCustomers'),brands=new Set(Array.from(field('brands').selectedOptions).map(function(o){return Number(o.value);})),chosen=selected||Array.from(select.selectedOptions).map(function(o){return Number(o.value);});
      if(jQuery(select).data('select2'))jQuery(select).select2('close');select.replaceChildren();customers.filter(function(c){return String(c.Brand_IDs||'').split(',').some(function(id){return brands.has(Number(id));});}).forEach(function(c){var option=new Option(c.Name_AR+' — '+(c.BrandName||'')+(c.IsAvailable?'':' (غير متاح)'),c.ID,false,chosen.includes(c.ID));option.dataset.customerName=c.Name_AR;select.add(option);});
      select.disabled=!select.options.length;var retained=Array.from(select.selectedOptions).length;q('[data-customer-status]').textContent=(!brands.size?'اختر علامة تجارية أولًا.':!select.options.length?'لا يوجد عملاء للعلامات المختارة.':'ابحث باسم العميل ضمن العلامات المختارة.')+(retained<chosen.length?' أُزيلت اختيارات العملاء الخارجين عن العلامات المحددة.':'');jQuery(select).trigger('change.select2');
    }
    function setValue(name,value){field(name).value=value==null?'':value;}
    function initRichEditors(){
      ['ar','en'].forEach(function(language){
        var input=field(language==='ar'?'detailsAr':'detailsEn');
        input.dataset.guideRichText=language;
        input.dir=language==='ar'?'rtl':'ltr';
        window.guideEditor.initialize(input);
      });
    }
    function rich(name,value){
      var input=field(name);
      if(arguments.length>1){window.guideEditor.load(input,value||'');return;}
      window.guideEditor.sync(input);
      return input.value;
    }
    async function openEditor(id){
      if(busy)return;var sequence=++opening;message(q('[data-manager-message]'),'');q('[data-manager-add]').disabled=true;
      try{var data=await api('editor',{id:id});if(sequence!==opening)return;var item=data.item||{};editing={id:id,version:item.VersionNumber||0,accessRevision:item.AccessRevision||0,revision:data.revision||''};customers=data.customers||[];message(q('[data-editor-message]'),'');
        all('[data-field]').forEach(function(el){if(!['brands'].includes(el.dataset.field))el.value='';});
        var brands=field('brands');if(jQuery(brands).data('select2'))jQuery(brands).select2('destroy');brands.multiple=pages;brands.replaceChildren();if(!pages)brands.add(new Option('اختر العلامة التجارية',''));
        data.brands.forEach(function(b){brands.add(new Option(b.Title_Ar+(b.IsAvailable?'':' (غير متاحة)'),b.ID,false,pages?b.IsSelected:b.ID===item.Brand_ID));});
        if(!pages&&item.Brand_ID&&!Array.from(brands.options).some(function(o){return o.value===String(item.Brand_ID);}))brands.add(new Option((item.BrandName||'علامة غير متاحة')+' (غير فعالة)',item.Brand_ID,false,true));
        if(pages){jQuery(brands).select2({dir:'rtl',width:'100%',dropdownParent:jQuery(q('#contentEditor'))});var roleContainer=q('[data-role-options]');roleContainer.replaceChildren();data.roles.forEach(function(role){var div=document.createElement('div'),label=document.createElement('label'),input=document.createElement('input');div.className='col-12 col-md-6';label.className='form-check-label';input.type='checkbox';input.value=role.ID;input.checked=role.IsSelected;input.className='form-check-input me-2';label.append(input,document.createTextNode(role.Title_Ar+(role.IsActive?'':' (غير فعال)')));div.appendChild(label);roleContainer.appendChild(div);});}
        setValue('titleAr',pages?item.Title_Ar:item.Title_AR);setValue('titleEn',item.Title_En);setValue('summaryAr',pages?item.Summary_Ar:item.Brief_Ar);setValue('summaryEn',pages?item.Summary_En:item.Brief_En);setValue('order',item.Item_Order||0);
        var published = !id || (pages ? item.IsPublished : item.IsActive);
        setValue('active', published ? '1' : '0');
        setValue('audience',item.Audience||'employees');setValue('employeeScope',item.AllUserTypes===false?'selected':'all');setValue('customerScope',item.AllCustomers===false?'selected':'all');setValue('mode',pages?(item.PublishMode||'immediate'):(data.start?'scheduled':'immediate'));setValue('start',data.start||'');setValue('end',data.end||'');
        var local=new Date();local=new Date(local.getTime()-local.getTimezoneOffset()*60000);setValue('date',item.Date?item.Date.slice(0,16):local.toISOString().slice(0,16));
        if(pages)scopedCustomers(customers.filter(function(c){return c.IsSelected;}).map(function(c){return c.ID;}));
        q('#contentImage').value='';if(imageUrl){URL.revokeObjectURL(imageUrl);imageUrl=null;}var preview=q('#contentImagePreview');preview.hidden=!item.Image;preview.src=item.Image&&/^\/FileManager\/[a-zA-Z0-9_./-]+\.(png|jpe?g|gif|webp)$/i.test(item.Image)&&!item.Image.includes('..')?item.Image:'/assets/img/illustrations/customer-default.svg';
        q('#contentEditorTitle').textContent=(id?'تعديل ':'إضافة ')+(pages?'صفحة معلوماتية':'خبر');access();
        rich('detailsAr',pages?item.Details_Ar:item.Details);rich('detailsEn',item.Details_En||item.Details_EN);
        q('#contentEditor .offcanvas-body').scrollTop=0;
        if(pageSteps){
          pageSteps.reset();
          q('[data-editor-save]').textContent=id?'حفظ التعديلات':'حفظ الصفحة';
        }
        editor.show();initRichEditors();
      }catch(error){message(q('[data-manager-message]'),error.message,true);}finally{q('[data-manager-add]').disabled=false;}
    }
    var disabledBeforeSave=[];
    function lockEditor(locked){
      if(locked){disabledBeforeSave=Array.from(q('#contentEditor').querySelectorAll('input,select,textarea,button')).map(function(el){var previous=el.disabled;el.disabled=true;return [el,previous];});}
      else{disabledBeforeSave.forEach(function(pair){pair[0].disabled=pair[1];});disabledBeforeSave=[];}
      ['detailsAr','detailsEn'].forEach(function(name){window.guideEditor.setReadOnly(field(name),locked);});
    }
    async function save(){
      if(busy||(pageSteps&&!pageSteps.canSave()))return;
      if(!pages&&['detailsAr','detailsEn'].some(function(name){return window.guideEditor.hasPendingImages(field(name));})){
        message(q('[data-editor-message]'),'انتظر اكتمال إدراج الصور قبل الحفظ.',true);return;
      }
      var data=Object.assign({},editing);all('[data-field]').forEach(function(el){data[el.dataset.field]=el.value;});data.brands=Array.from(field('brands').selectedOptions).map(function(o){return o.value;}).join(',');data.brand=field('brands').value;data.roles=all('[data-role-options] input:checked').map(function(i){return i.value;}).join(',');data.customers=Array.from(q('#contentCustomers').selectedOptions).map(function(o){return o.value;}).join(',');data.detailsAr=rich('detailsAr');data.detailsEn=rich('detailsEn');
      var invalid=!pages&&['titleAr','order','date'].map(field).find(function(el){return !el.value.trim()||!el.checkValidity();});
      if(invalid){message(q('[data-editor-message]'),'يرجى استكمال الحقول المطلوبة بقيم صحيحة.',true);invalid.focus();return;}if(!data.brands||(pages&&data.audience==='customers'&&data.customerScope==='selected'&&!data.customers)||(pages&&data.audience==='employees'&&data.employeeScope==='selected'&&!data.roles)){message(q('[data-editor-message]'),'راجع العلامات التجارية واختيار العملاء أو أنواع الموظفين.',true);return;}
      if(!pages&&data.mode==='scheduled'&&(!data.start||!data.end||data.end<=data.start)){
        message(q('[data-editor-message]'),'أدخل بداية العرض ونهايته، على أن تكون النهاية بعد البداية.',true);
        field(data.start?'end':'start').focus();return;
      }
      busy=true;lockEditor(true);q('[data-editor-save]').disabled=true;message(q('[data-editor-message]'),'');
      var written=false;
      try{var result=await api('save',data,pages?null:q('#contentImage').files[0]);written=true;editing.id=result.id;q('#contentEditor').dataset.adminAllowClose='1';editor.hide();var revealed=await refresh(result.id);message(q('[data-manager-message]'),'تم حفظ التغييرات وتحديث الجدول والإحصائيات.'+(revealed?' أُعيد ضبط الفلاتر لإظهار السجل المحفوظ.':''));}
      catch(error){if(!written)message(q('[data-editor-message]'),error.message,true);if(written){message(q('[data-manager-message]'),'تم الحفظ، لكن تعذر عرض القائمة الجديدة. أعد فتح صفحة الإدارة قبل تكرار الحفظ.',true);q('[data-manager-add]').disabled=true;}}
      finally{busy=false;lockEditor(false);q('[data-editor-save]').disabled=false;}
    }
    function cancelRestore(restoreFocus){
      pendingRestore=null;
      q('[data-news-restore-panel]').hidden=true;
      if(restoreFocus&&restoreButton&&restoreButton.isConnected)restoreButton.focus();
      restoreButton=null;
    }
    function resetNewsPreview(returnFocus){
      q('[data-news-preview]').hidden=true;
      q('[data-news-history-name]').hidden=false;
      q('[data-news-history-results]').hidden=false;
      q('[data-news-preview-content]').replaceChildren();
      var image=q('[data-news-preview-image]');image.hidden=true;image.removeAttribute('src');
      if(returnFocus){
        q('#newsHistoryTitle').textContent='إصدارات الخبر';
        message(q('[data-news-history-message]'),'');
        if(previewButton&&previewButton.isConnected)previewButton.focus();
      }
      previewButton=null;
    }
    async function previewNewsVersion(record,number,trigger){
      if(busy)return;
      var sequence=++historySequence,feedback=q('[data-news-history-message]');
      cancelRestore(false);
      previewButton=trigger;
      q('#newsHistoryTitle').textContent='معاينة الإصدار '+number;
      q('[data-news-history-name]').hidden=true;
      q('[data-news-history-results]').hidden=true;
      q('[data-news-preview]').hidden=false;
      q('[data-news-preview-back]').focus();
      message(feedback,'جارٍ تحميل المعاينة…');
      try{
        var version=await api('preview',{id:record.id,version:number});
        if(sequence!==historySequence)return;
        var image=q('[data-news-preview-image]');
        if(version.image){image.src=version.image;image.hidden=false;}
        var result=q('[data-news-preview-content]');
        [['ar','rtl',version.titleAr,version.briefAr,version.detailsAr],['en','ltr',version.titleEn,version.briefEn,version.detailsEn]].forEach(function(content){
          if(!content[2]&&!content[3]&&!content[4])return;
          var section=document.createElement('section'),title=document.createElement('h3'),brief=document.createElement('p'),details=document.createElement('div');
          section.lang=content[0];section.dir=content[1];section.className='mb-4';
          title.textContent=content[2];title.className='h5';title.hidden=!content[2];
          brief.textContent=content[3];brief.className='text-muted';brief.hidden=!content[3];
          details.className='guide-rich-content ck-content overflow-auto';
          details.innerHTML=content[4]; // The preview endpoint sanitizes the stored snapshot.
          section.append(title,brief,details);result.appendChild(section);
        });
        message(feedback,'');
      }catch(error){if(sequence===historySequence)message(feedback,error.message,true);}
    }
    async function openNewsHistory(record,audit,trigger){
      if(busy)return;
      var sequence=++historySequence,feedback=q('[data-news-history-message]'),results=q('[data-news-history-results]');
      cancelRestore(false);
      resetNewsPreview(false);
      q('#newsHistoryTitle').textContent=audit?'سجل حركات الخبر':'إصدارات الخبر';
      q('[data-news-history-name]').textContent=record.nameAr;
      message(feedback,'جارٍ التحميل…');
      results.replaceChildren();
      historyModal.show(trigger);
      try{
        var data=await api('history',{id:record.id});
        if(sequence!==historySequence)return;
        var entries=audit?data.audit:data.versions;
        if(!entries.length){
          message(feedback,'لا توجد حركات مسجلة لهذا الخبر بعد.');
          return;
        }
        message(feedback,'');
        var historyTable=document.createElement('table'),header=historyTable.createTHead().insertRow(),body=historyTable.createTBody();
        historyTable.className='table table-hover align-middle news-history-table';
        historyTable.setAttribute('aria-labelledby','newsHistoryTitle');
        (audit?['الإصدار','العملية','نفّذها','التاريخ — عمّان']:['الإصدار','العنوان','تاريخ الحفظ — عمّان','الإجراء']).forEach(function(label){
          var th=document.createElement('th');th.scope='col';th.textContent=label;header.appendChild(th);
        });
        var actionNames={create:'إضافة خبر',update:'تعديل خبر',restore:'استرجاع إصدار',delete:'حذف خبر'};
        entries.forEach(function(entry){
          var row=body.insertRow();
          var numberCell=textCell(row,'الإصدار',''),tag=document.createElement('span');
          tag.className='badge bg-label-primary';tag.dir='ltr';tag.textContent='V'+String(entry.number).padStart(2,'0');numberCell.appendChild(tag);
          if(audit){
            textCell(row,'العملية',(actionNames[entry.action]||entry.action)+(entry.source?' '+entry.source:''));
            textCell(row,'نفّذها',entry.actor);
            textCell(row,'التاريخ',entry.dateText);
            return;
          }
          var title=textCell(row,'العنوان',entry.titleAr);
          if(entry.titleEn){var en=document.createElement('small');en.className='d-block text-muted';en.dir='ltr';en.textContent=entry.titleEn;title.appendChild(en);}
          textCell(row,'تاريخ الحفظ',entry.dateText);
          var option=textCell(row,'الإجراء',''),commands=document.createElement('div');
          commands.className='d-flex flex-wrap align-items-center gap-2';option.appendChild(commands);
          if(entry.number===record.version){var current=document.createElement('span');current.className='badge bg-label-success ms-2';current.textContent='الحالي';numberCell.appendChild(current);}
          var preview=document.createElement('button');preview.type='button';preview.className='btn btn-sm btn-label-secondary';
          preview.innerHTML='<i class="bx bx-show me-1" aria-hidden="true"></i>معاينة';preview.setAttribute('aria-label','معاينة الإصدار '+entry.number);
          preview.addEventListener('click',function(){previewNewsVersion(record,entry.number,preview);});
          commands.appendChild(preview);
          if(!record.deleted&&entry.number<record.version){
            var button=document.createElement('button');button.type='button';button.className='btn btn-sm btn-label-primary';
            button.innerHTML='<i class="bx bx-revision me-1" aria-hidden="true"></i>استرجاع';
            button.setAttribute('aria-label','استرجاع الإصدار '+entry.number);
            button.addEventListener('click',function(){
              pendingRestore={id:record.id,version:record.version,source:entry.number};restoreButton=button;
              q('[data-news-restore-text]').textContent='سيُحفظ محتوى الإصدار '+entry.number+' كإصدار جديد مع الإبقاء على العلامة التجارية وإعدادات النشر الحالية.';
              q('[data-news-restore-panel]').hidden=false;
              q('[data-news-restore-confirm]').focus();
            });
            commands.appendChild(button);
          }
        });
        results.appendChild(historyTable);
      }catch(error){if(sequence===historySequence)message(feedback,error.message,true);}
    }
    if(historyModal){
      q('#newsHistoryModal').addEventListener('hidden.bs.modal',function(event){
        historySequence++;
        cancelRestore(false);
        resetNewsPreview(false);
        if(event.target.historyTrigger&&event.target.historyTrigger.isConnected)event.target.historyTrigger.focus();
      });
      q('#newsHistoryModal').addEventListener('show.bs.modal',function(event){event.target.historyTrigger=event.relatedTarget;});
      q('#newsHistoryModal').addEventListener('hide.bs.modal',function(event){if(busy&&pendingRestore)event.preventDefault();});
      q('[data-news-preview-back]').addEventListener('click',function(){historySequence++;resetNewsPreview(true);});
      q('[data-news-restore-cancel]').addEventListener('click',function(){if(!busy)cancelRestore(true);});
      q('[data-news-restore-confirm]').addEventListener('click',async function(){
        if(!pendingRestore||busy)return;
        var request=pendingRestore,button=this,written=false;
        busy=true;button.disabled=true;message(q('[data-news-history-message]'),'');
        try{
          await api('restore',request);written=true;cancelRestore(false);historyModal.hide();
          await refresh(request.id);
          var currentVersion=q('tr[data-record-id="'+request.id+'"] button');
          if(currentVersion)currentVersion.focus({preventScroll:true});
          message(q('[data-manager-message]'),'تم استرجاع محتوى الإصدار '+request.source+' وحفظه كإصدار جديد.');
        }catch(error){
          message(q(written?'[data-manager-message]':'[data-news-history-message]'),written?'تم الاسترجاع وتعذر تحديث القائمة. أعد تحميل الصفحة.':error.message,true);
        }finally{busy=false;button.disabled=false;}
      });
    }
    q('[data-manager-add]').addEventListener('click',function(){openEditor(0);});q('[data-editor-save]').addEventListener('click',save);q('[data-filter-apply]').addEventListener('click',function(){render();});q('[data-filter-reset]').addEventListener('click',function(){resetFilters();});all('[data-filter]').forEach(function(el){el.addEventListener(el.tagName==='SELECT'?'change':'input',function(){render();});});
    ['audience','employeeScope','customerScope','mode'].forEach(function(name){field(name).addEventListener('change',access);});jQuery(field('brands')).on('change.contentCustomers',function(){if(pages)scopedCustomers();});
    jQuery(q('#contentCustomers')).select2({dir:'rtl',width:'100%',dropdownParent:jQuery(q('#contentEditor')),matcher:function(params,data){if(!params.term)return data;return jQuery.fn.select2.defaults.defaults.matcher(params,{text:data.element?data.element.dataset.customerName:data.text,id:data.id})?data:null;},language:{noResults:function(){return 'لا توجد أسماء عملاء مطابقة';}}});jQuery(q('#contentCustomers')).next('.select2').find('.select2-search__field').attr('aria-label','البحث باسم العميل');
    q('#contentEditor').addEventListener('shown.bs.offcanvas',function(){[field('brands'),q('#contentCustomers')].forEach(function(el){if(jQuery(el).data('select2'))jQuery(el).trigger('change.select2');});});
    q('#contentImage').addEventListener('change',function(){if(imageUrl)URL.revokeObjectURL(imageUrl);var file=this.files[0],preview=q('#contentImagePreview');preview.hidden=!file;if(file){if(!/^image\/(png|jpeg|gif|webp)$/.test(file.type)||file.size>10485760){this.value='';preview.hidden=true;message(q('[data-editor-message]'),'اختر صورة صحيحة حتى 10 ميجابايت.',true);return;}imageUrl=URL.createObjectURL(file);preview.src=imageUrl;}});
    q('[data-delete-confirm]').addEventListener('click',async function(){if(!pendingDelete||busy)return;busy=true;this.disabled=true;try{await api('delete',{id:pendingDelete.id,version:pendingDelete.version,revision:pendingDelete.revision});deleteModal.hide();pendingDelete=null;await refresh();message(q('[data-manager-message]'),'تم الحذف وتحديث البيانات.');}catch(error){message(q('[data-delete-message]'),error.message,true);}finally{busy=false;this.disabled=false;}});
    all('[data-copy-url]').forEach(function(button){button.addEventListener('click',async function(){var input=q('#'+button.dataset.copyUrl);try{if(navigator.clipboard&&window.isSecureContext)await navigator.clipboard.writeText(input.value);else{input.select();if(!document.execCommand('copy'))throw new Error();}q('[data-copy-status]').textContent='تم نسخ الرابط.';}catch(error){input.focus();input.select();q('[data-copy-status]').textContent='تعذر النسخ التلقائي؛ يمكنك نسخ الرابط المحدد يدويًا.';}});});
    root.addEventListener('keydown',function(event){if(event.key==='Enter'&&event.target.matches('input,select'))event.preventDefault();});
    all('[data-pages-only]').forEach(function(el){el.hidden=!pages;});all('[data-news-only]').forEach(function(el){el.hidden=pages;});all('[data-manager-title]').forEach(function(el){el.textContent=pages?'إدارة الصفحات المعلوماتية':'إدارة الأخبار';});q('[data-manager-add] span').textContent=pages?'إضافة صفحة':'إضافة خبر';q('[data-date-heading]').textContent='فترة العرض';if(pages){q('[data-active-label]').textContent='الصفحات المنشورة';q('[data-inactive-label]').textContent='المسودات';field('active').options[0].text='منشورة';field('active').options[1].text='مسودة';q('[data-filter="status"]').options[1].text='منشورة';q('[data-filter="status"]').options[2].text='مسودة';}
    else{
      q('[data-active-label]').textContent='الأخبار المنشورة';q('[data-inactive-label]').textContent='الأخبار غير المعروضة';
      q('[data-filter="archive"]').options[0].text='الأخبار الحالية';
      var statuses=['جميع الحالات','منشور','مجدول','انتهى النشر','موقوف','محذوف'];
      q('[data-filter="status"]').replaceChildren.apply(q('[data-filter="status"]'),statuses.map(function(status,index){return new Option(status,index?status:'');}));
    }
    if(pageSteps)pageSteps.reset();
    access();refresh().then(function(){
      var legacyOpen=!pages&&new URLSearchParams(location.search).get('editor');
      if(typeof legacyOpen==='string'&&/^\d+$/.test(legacyOpen)&&Number(legacyOpen)<=2147483647){
        window.history.replaceState(null,'',location.pathname);
        openEditor(Number(legacyOpen));
      }
    }).catch(function(error){message(q('[data-manager-message]'),error.message,true);});
  }); });
}());
