(function(){
 'use strict';
 var node=document.getElementById('systemAdminConfiguration');if(!node)return;
 var english=new URLSearchParams(location.search).get("lang")==="en";
 var config=JSON.parse(node.textContent),confirmed=new WeakSet(),pending=null,refreshPending=false,counts=null,localName='',filterText='',localState='',searchHook=false,requestHook=false,focusID='',beforeIDs=new Set(),suspendedModal=null,confirmationAccepted=false;
 var singulars={Brands:'علامة تجارية',Branches:'فرع',Departments:'قسم',JobTitles:'محطة تعريفية',JobTitle_Items_Types:'نوع أداة',JobTitle_Items:'أداة',Maintenance_Companies:'شركة صيانة',Shift:'فترة عمل',HR_Vacations_Types:'نوع إجازة',HR_Leaves_Types:'نوع مغادرة',Genders:'جنس',Nationalities:'جنسية',Users_Types:'نوع موظف',Users:'موظف',Employee_Feedback_Types:'نوع طلب',Employee_Feedback_Topics:'موضوع'};
 var folder=config.manage.split('/')[2],addCaption=config.special==='permissions'?'تعديل الصلاحيات':config.special==='integration'?'إعداد علامة تجارية':'إضافة '+(singulars[folder]||'عنصر'),editCaption=config.special==='permissions'?'تعديل الصلاحيات':config.special==='integration'?'تعديل إعدادات العلامة التجارية':'تعديل '+(singulars[folder]||'البيانات');
 function element(tag,css,text){var e=document.createElement(tag);if(css)e.className=css;if(text!==undefined)e.textContent=text;return e;}
 function normalizedText(value){return String(value||'').toLowerCase().replace(/[\u064b-\u065f\u0670\u0640]/g,'').replace(/[أإآ]/g,'ا').replace(/ى/g,'ي').replace(/[\s_-]+/g,' ').trim();}
 function normalized(url){return new URL(url,location.href).pathname.toLowerCase();}
 function permitted(url){var path=normalized(url);return [config.add,config.edit,config.special?config.manage:''].some(function(p){return p&&path===p.toLowerCase();});}
 function notice(text,error){var host=document.querySelector(config.editor?'[data-editor-notice]':'[data-admin-notice]');if(!host){host=element('div');host.dataset.editorNotice='1';document.getElementById('erp-main-content').prepend(host);}host.replaceChildren();var alert=element('div','alert alert-'+(error?'danger':'success')+' alert-dismissible',text);alert.setAttribute('role','alert');var close=element('button','btn-close');close.type='button';close.setAttribute('data-bs-dismiss','alert');close.setAttribute('aria-label','إغلاق');alert.appendChild(close);host.appendChild(alert);}
 // Navigate to a normal Web Forms page so the editor uses the site's single master layout.
 var returnKey='system-admin-return:'+config.manage;
 function open(url){
  if(!permitted(url))return;
  var target=new URL(url,location.href);
  if(target.origin!==location.origin)return;
  if(english)target.searchParams.set('lang','en');
  target.searchParams.set('saEditor',config.token);
  var rows=window.jQuery&&jQuery.fn.dataTable&&jQuery.fn.dataTable.isDataTable('#ERPTable')?jQuery('#ERPTable').DataTable().rows().nodes().toArray():[];
  try{sessionStorage.setItem(returnKey,JSON.stringify({ids:rows.map(function(r){return r.dataset.adminId;}),filter:filterText,state:localState}));}catch(ignore){}
  var query=new URL(location.href).searchParams;
  if(query.has('new')||query.has('edit'))location.replace(target.href);
  else location.assign(target.href);
 }
 function finish(result){
  if(!config.editor)return;
  try{
   var state=JSON.parse(sessionStorage.getItem(returnKey)||'{}');
   state.result=result;
   sessionStorage.setItem(returnKey,JSON.stringify(state));
  }catch(ignore){}
  location.replace(config.manage+(english?'?lang=en':''));
 }
 function restoreList(){
  var state;
  try{state=JSON.parse(sessionStorage.getItem(returnKey)||'{}');sessionStorage.removeItem(returnKey);}catch(ignore){return;}
  if(!state.result)return;
  if(state.result.cancelled){
   filterText=state.filter||'';localName=normalizedText(filterText);localState=state.state||'';
  }else{
   refreshPending=true;beforeIDs=new Set(state.ids||[]);
   focusID=state.result.recordId>0?String(state.result.recordId):'';
   notice('تم حفظ البيانات بنجاح.');
  }
 }
 function cancelEditor(){
  var back=function(){finish({cancelled:true});};
  if(window.AdminForms&&AdminForms.dirty())AdminForms.discard(back);else back();
 }
 function icon(link,name,label,destructive){link.className='btn btn-icon';link.title=label;link.setAttribute('aria-label',label);link.setAttribute('data-bs-toggle','tooltip');if(destructive)link.setAttribute('data-admin-destructive','');link.replaceChildren();var i=element('i','fa-solid '+name);i.setAttribute('aria-hidden','true');link.appendChild(i);}
 function actions(table){var headers=Array.from(table.querySelectorAll('thead tr:first-child th')),indexes=[];headers.forEach(function(th,index){if(/^(تعديل|حذف|الإجراءات|الاجراءات|QR\s?Code|رابط صفحة القسم|أجهزة|الأجهزة|أجهزة التطبيق|إدارة الأجهزة)$/.test(th.textContent.trim()))indexes.push(index);});
  if(indexes.length>1){var last=indexes[indexes.length-1];Array.from(table.tBodies[0].rows).forEach(function(row){if(row.cells.length!==headers.length)return;var target=row.cells[last],group=element('div','type-flex type-row-actions');indexes.forEach(function(index){Array.from(row.cells[index].children).forEach(function(child){group.appendChild(child);});});target.replaceChildren(group);target.dataset.title='الإجراءات';indexes.slice(0,-1).reverse().forEach(function(index){row.deleteCell(index);});});headers[last].textContent='الإجراءات';indexes.slice(0,-1).forEach(function(index){headers[index].remove();});}
  if(indexes.length===1)headers[indexes[0]].textContent='الإجراءات';
  Array.from(table.querySelectorAll('tbody tr')).forEach(function(row){Array.from(row.querySelectorAll('a,button,input[type=submit]')).forEach(function(link){var description=(link.title+' '+(link.getAttribute('aria-label')||'')+' '+link.textContent+' '+(link.value||'')+' '+link.id).trim(),href=link.getAttribute('href')||'',onclick=link.getAttribute('onclick')||'';
    if(/confirm\(/.test(onclick)){link.dataset.adminConfirm=(onclick.match(/confirm\(['"]([^'"]*)/)||[])[1]||'هل تريد تنفيذ هذه العملية؟';link.setAttribute('onclick',onclick.replace(/return\s+confirm\([\s\S]*?\);?/,'').replace(/if\s*\(!confirm\([\s\S]*?\)\)\s*return false;?/g,''));}
    if(/حذف|Delete/i.test(description)){icon(link,'fa-trash-can','حذف',true);link.dataset.adminConfirm=link.dataset.adminConfirm||'هل تريد حذف هذا العنصر؟';}
    else if(/QRCode|QR|طباعة/i.test(description)){icon(link,'fa-qrcode','طباعة QR');}
    else if(/تعديل|مشاهدة|btnEdit|lnkEdit/i.test(description)||permitted(href)&&href.indexOf('ID=')>=0){icon(link,'fa-pen-to-square','تعديل');link.dataset.adminEdit='1';}
    else if(/رابط/.test(description)){icon(link,'fa-link','عرض الرابط');}
    else if(/جهاز|أجهزة|Devices/i.test(description)){var badge=link.querySelector('.badge'),count=badge?Number(badge.textContent.trim()):0;icon(link,'fa-mobile-screen-button','إدارة الأجهزة'+(count?' · '+count+' طلبات معلقة':''));if(count){link.classList.add('position-relative');link.appendChild(element('span','badge bg-warning text-dark system-admin-pending',String(count)));}}
    else if(/إيقاف|Deactivate/i.test(description)){icon(link,'fa-pause','إيقاف');link.dataset.adminConfirm='هل تريد إيقاف هذا العنصر؟';}
    else if(/تفعيل|Activate/i.test(description)){icon(link,'fa-play','تفعيل');}
  });var cells=Array.from(row.cells);cells.forEach(function(td,index){if(!td.dataset.title&&table.tHead.rows[0].cells[index])td.dataset.title=table.tHead.rows[0].cells[index].textContent.trim();});var cell=cells[cells.length-1];if(cell&&cell.querySelector('a,button')){cell.dataset.title='الإجراءات';if(!cell.querySelector('.type-row-actions')){var group=element('div','type-flex type-row-actions');Array.from(cell.children).forEach(function(child){group.appendChild(child);});cell.appendChild(group);}}});
 }
 function metric(title,value,color,iconName){var column=element('div','col-12 col-md-4'),card=element('div','card type-stat-card'),body=element('div','card-body type-flex align-items-start justify-content-between'),text=element('div'),label=element('span','',title),count=element('div','type-stat-count',String(value)),badge=element('span','badge bg-label-'+color+' rounded type-stat-icon'),i=element('i','bx '+iconName);i.setAttribute('aria-hidden','true');text.append(label,count);badge.appendChild(i);body.append(text,badge);card.appendChild(body);column.appendChild(card);return column;}
 function initializeList(){var main=document.getElementById('erp-main-content'),root=main.querySelector('.container-xxl')||main;root.classList.add('crm-types','crm-shell','system-admin-list');var table=document.getElementById('ERPTable');if(!table&&config.special==='permissions')table=main.querySelector('table');if(!table)return;
  if(table.dataset.adminPrepared==='1'){if(window.CRMList)CRMList.initializeTable();updateMetrics(root,table);return;}
  if(window.jQuery&&jQuery.fn.dataTable&&jQuery.fn.dataTable.isDataTable(table))jQuery(table).DataTable().destroy();
  table.id='ERPTable';table.dataset.enhanced='1';table.className='table type-table';table.dataset.adminPrepared='1';actions(table);
  Array.from(table.tBodies[0].rows).forEach(function(row){if(row.dataset.adminName&&row.cells[0])row.cells[0].setAttribute('data-search',row.cells[0].textContent+' '+row.dataset.adminName);});var head=table.tHead.rows[0],hasState=Array.from(head.cells).some(function(c){return c.textContent.trim()==='الحالة';});if(!config.special&&(!hasState||normalized(config.manage).includes('/users/'))){var position=Math.max(0,head.cells.length-1),th=document.createElement('th');th.textContent=normalized(config.manage).includes('/users/')?'حالة الحساب':'الحالة';head.insertBefore(th,head.cells[position]);Array.from(table.tBodies[0].rows).forEach(function(row){if(!row.dataset.adminId)return;var td=row.insertCell(position),badge=element('span','badge '+(row.dataset.adminActive==='1'?'bg-label-success':'bg-label-secondary'),row.dataset.adminActive==='1'?'فعال':'موقوف');td.dataset.title=th.textContent;td.appendChild(badge);});}

  if(hasState&&!config.special&&!normalized(config.manage).includes('/users/')){var index=Array.from(head.cells).findIndex(function(c){return c.textContent.trim()==='الحالة';});Array.from(table.tBodies[0].rows).forEach(function(row){if(row.dataset.adminId&&row.cells[index])row.cells[index].replaceChildren(element('span','badge '+(row.dataset.adminActive==='1'?'bg-label-success':'bg-label-secondary'),row.dataset.adminActive==='1'?'فعال':'موقوف'));});}
  if(config.special==='integration')Array.from(table.tBodies[0].rows).forEach(function(row){[2,3].forEach(function(index){var cell=row.cells[index];if(cell){var text=cell.textContent;cell.replaceChildren(element('span','badge '+(text==='فعال'?'bg-label-success':text==='موقوف'?'bg-label-secondary':'bg-label-warning'),text));}});});
  if(!config.special && !/^HR_/.test(folder) && table.tHead && !table.querySelector('[data-row-number]')){var h=table.tHead.rows[0],serial=element('th','admin-serial','#');serial.setAttribute('aria-label','التسلسل');h.prepend(serial);table.dataset.numberVisibleRows='1';Array.from(table.tBodies[0].rows).forEach(function(r){var n=r.insertCell(0);n.dataset.rowNumber='1';n.dataset.title='التسلسل';n.className='admin-serial';});}
  var pageHeader=root.querySelector('[data-admin-page-header]');if(!pageHeader){pageHeader=element('div','type-page-header type-flex align-items-center justify-content-between');pageHeader.dataset.adminPageHeader='1';pageHeader.appendChild(element('h1','h4 mb-0',config.title));var crumb=element('nav','text-muted small','إدارة النظام / '+config.title);crumb.setAttribute('aria-label','مسار التنقل');pageHeader.appendChild(crumb);root.prepend(pageHeader);}
  var rows=Array.from(table.tBodies[0].rows).filter(function(r){return r.dataset.adminId;});
  updateMetrics(root,table);
  if(!config.special&&!root.querySelector('[data-admin-filter]')){var controls=Array.from(root.querySelectorAll('input[type=text],select.form-select')).filter(function(x){return !x.closest('table,.modal,#ERPTable_wrapper');}),filter=controls.map(function(x){return x.closest('.row');}).find(function(x){return x&&!x.contains(table);});if(filter){filter.dataset.adminFilter='1';filter.classList.add('type-filter-header');}}
  var local=root.querySelector('[data-admin-local-filters]');if(!local){local=element('div','card-header type-filter-header');local.dataset.adminLocalFilters='1';local.appendChild(element('h2','h5 card-title','تصفية البحث'));var line=element('div','row g-3'),nameColumn=element('div','col-12 col-md'),input=element('input','form-control');input.type='search';input.addEventListener('keydown',function(e){if(e.key==='Enter')e.preventDefault();});input.placeholder=config.special==='permissions'?'ابحث باسم نوع الموظف':'ابحث بالاسم أو في بيانات الجدول';input.setAttribute('aria-label','البحث بالاسم');input.value=filterText;input.addEventListener('input',function(){filterText=input.value;localName=normalizedText(filterText);jQuery(table).DataTable().draw();});nameColumn.appendChild(input);line.appendChild(nameColumn);if(!config.special){var stateColumn=element('div','col-12 col-md-4'),state=element('select','form-select');state.setAttribute('aria-label',normalized(config.manage).includes('/users/')?'حالة الحساب':'الحالة');[['',normalized(config.manage).includes('/users/')?'جميع حالات الحساب':'جميع الحالات'],['1','فعال'],['0','موقوف']].forEach(function(x){state.add(new Option(x[1],x[0]));});state.value=localState;state.addEventListener('change',function(){localState=state.value;jQuery(table).DataTable().draw();});stateColumn.appendChild(state);line.appendChild(stateColumn);}local.appendChild(line);var card=table.closest('.card');if(card)card.prepend(local);else table.before(local);}
  var toolbar=document.getElementById('pnlTableActions');if(!toolbar){toolbar=element('div','type-flex type-toolbar-controls system-admin-toolbar');toolbar.id='pnlTableActions';var add=element('button','btn btn-primary');add.type='button';add.dataset.adminAdd='1';add.append(element('i','fa-solid fa-plus me-2'),document.createTextNode(addCaption));toolbar.appendChild(add);if(!config.special&&!/^HR_/.test(folder)){var log=element('button','btn btn-label-secondary','سجل الحركات');log.type='button';log.addEventListener('click',function(){document.getElementById('loadHistory').click();});toolbar.appendChild(log);}table.before(toolbar);}
  root.querySelectorAll('[id$=btnAddNewItem],a[href]').forEach(function(link){if(link.closest('#ERPTable'))return;var href=link.getAttribute('href');if(link.id.endsWith('btnAddNewItem')||(config.add&&href&&normalized(href)===config.add.toLowerCase())){link.hidden=true;}});
  var card=table.closest('.card');if(card){var oldHeader=card.querySelector(':scope>.card-header:not([data-admin-local-filters])');if(oldHeader){oldHeader.querySelectorAll('a[href]').forEach(function(a){if(!a.hidden&&!a.id.endsWith('btnAddNewItem')&&a.getAttribute('href').indexOf('javascript:')!==0)toolbar.appendChild(a);});oldHeader.hidden=true;}}
  var filters=root.querySelector('[data-admin-filter]');if(filters){filters.querySelectorAll('[id$=txtKeyword],[id$=txtName],[id$=txtSearch]').forEach(function(x){var col=x.closest('[class*=col-]');if(col)col.hidden=true;});if(!normalized(config.manage).includes('/users/'))filters.querySelectorAll('[id$=ddlStatus],[id$=ddlActive]').forEach(function(x){var col=x.closest('[class*=col-]');if(col)col.hidden=true;});var shown=Array.from(filters.querySelectorAll('input,select')).some(function(x){return !x.closest('[hidden]')&&x.type!=='hidden'&&x.type!=='submit';});if(!shown)filters.hidden=true;filters.classList.add('type-filter-header','card-header');filters.querySelectorAll('label,.control-label,.form-label').forEach(function(label){var col=label.closest('[class*=col-]'),control=document.getElementById(label.htmlFor)||(col&&col.querySelector('select,input[type=text],input[type=search]'));if(!control||control.type==='checkbox')return;label.classList.add('visually-hidden');control.setAttribute('aria-label',label.textContent.trim());if(control.tagName==='INPUT'&&!control.placeholder)control.placeholder=label.textContent.trim();if(control.tagName==='SELECT'&&control.options.length&&!control.dataset.adminPlaceholder){var captions={ddlUserType:'جميع أنواع الموظفين',ddlStatus:'جميع حالات الموظفين',ddlBrand:'جميع العلامات التجارية',ddlBranch:'جميع الأفرع',ddlDepartment:'جميع الأقسام',ddlJobTitle:'جميع المحطات التعريفية',ddlShift:'جميع فترات العمل',ddlType:'جميع الأنواع',ddlSupplier:'جميع الموردين'};var key=Object.keys(captions).find(function(k){return control.id.endsWith(k)||control.id.endsWith(k+'Filter');});if(key&&['','0','-1'].includes(control.options[0].value)){if(window.jQuery&&jQuery(control).data('select2'))jQuery(control).select2('destroy');control.options[0].textContent=captions[key];control.dataset.adminPlaceholder='1';control.classList.remove('form-control');control.classList.add('form-select');}}});}
  if(filters){Array.from(filters.children).forEach(function(col){if(!col.querySelector('input,select,button,a'))col.hidden=true;});var line=local.querySelector('.row,.employee-filter-row');Array.from(filters.children).forEach(function(col){if(!col.hidden&&col.matches('[class*=col-]'))line.appendChild(col);});filters.hidden=true;}root.querySelectorAll('small.text-muted').forEach(function(x){if(/^يمكنك البحث/.test(x.textContent.trim()))x.parentElement.hidden=true;});
  root.querySelectorAll('[id$=lblEmpty]').forEach(function(x){x.hidden=true;});
  if(window.jQuery&&jQuery.fn.select2)jQuery(function(){root.querySelectorAll('select.select2, [data-admin-filter] select.form-select').forEach(function(select){if(!jQuery(select).data('select2'))jQuery(select).select2({dir:getComputedStyle(select).direction,width:'100%',dropdownParent:jQuery(select).parent()});});});
  if(folder==='Users'&&!local.dataset.employee){
   var line=local.querySelector('.row'),search=line.querySelector('input[type=search]'),account=line.querySelector('select[aria-label="حالة الحساب"]');
   var type=line.querySelector('[id$=ddlUserType]'),status=line.querySelector('[id$=ddlStatus]'),pending=line.querySelector('[id$=chkPendingDevices]'),submit=line.querySelector('[id$=btnSearch]');
   if(type&&status&&account&&pending){
    local.dataset.employee='1';
    line.className='employee-filter-row';
    search.placeholder='الاسم أو الرقم الوظيفي أو اسم المستخدم';
    if(submit)submit.closest('[class*="col-"]').hidden=true;
    [search,type,status,account].forEach(function(control,i){
     var col=control.closest('[class*="col-"]');
     control.id=control.id||'employeeFilter'+i;
     var label=col.querySelector('label')||element('label');
     label.htmlFor=control.id;label.className='employee-filter-label';label.textContent=['البحث عن موظف','نوع الموظف','حالة الموظف','حالة الحساب'][i];
     col.prepend(label);line.append(col);
    });
    var check=pending.closest('.col-12');check.classList.add('employee-devices');line.append(check);
   }
  }
  if(window.CRMList)CRMList.initializeTable();
  if(config.special){var settings=root.querySelector('[data-admin-settings-panel]');if(settings)settings.hidden=true;}
  if(refreshPending){
   refreshPending=false;
   function revealSavedRow(){
    if(!window.jQuery||!jQuery.fn.dataTable||!jQuery.fn.dataTable.isDataTable(table))return;
    var dt=jQuery(table).DataTable();
    var ordered=dt.rows({order:'applied',search:'applied'}).nodes().toArray();
    var selected=focusID?ordered.find(function(r){return r.dataset.adminId===focusID;}):
     ordered.filter(function(r){return r.dataset.adminId&&!beforeIDs.has(r.dataset.adminId);})
      .sort(function(a,b){return Number(b.dataset.adminId)-Number(a.dataset.adminId);})[0];
    if(!selected)return;
    var size=dt.page.len();
    if(size>0)dt.page(Math.floor(ordered.indexOf(selected)/size)).draw('page');
    selected.classList.add('table-primary');
    selected.scrollIntoView({block:'center'});
   }
   // Wait for the template to finish initializing and paginating the grid.
   if(document.readyState==='complete')revealSavedRow();
   else window.addEventListener('load',revealSavedRow,{once:true});
  }
 }
 function updateMetrics(root,table){var header=root.querySelector('[data-admin-page-header]');if(!header)return;root.querySelectorAll('[data-admin-stats]').forEach(function(x){x.remove();});var rows=Array.from(table.tBodies[0].rows).filter(function(r){return r.dataset.adminId;}),stats=element('div','row g-4 system-admin-stats'),c=counts||{total:rows.length,active:rows.filter(function(r){return r.dataset.adminActive==='1';}).length,inactive:rows.filter(function(r){return r.dataset.adminActive==='0';}).length};stats.dataset.adminStats='1';if(config.special==='permissions')stats.append(metric('أنواع الموظفين',c.total,'primary','bx-group'),metric('يمكنها إرسال الطلبات',c.active,'success','bx-check-circle'),metric('يمكنها تحويل الطلبات',c.inactive,'warning','bx-transfer'));else stats.append(metric(config.special==='integration'?'العلامات التجارية':'إجمالي العناصر',c.total,'primary','bx-grid-alt'),metric(config.special==='integration'?'تكامل API الفعال':'العناصر الفعالة',c.active,'success','bx-check-circle'),metric(config.special==='integration'?'تكامل API الموقوف':'العناصر الموقوفة',c.inactive,'warning','bx-pause-circle'));header.after(stats);}
 function initializeEditor(){
  var main=document.getElementById('erp-main-content');if(!main)return;
  var root=main.querySelector('.container-xxl')||main;
  root.classList.add('crm-types','crm-shell','system-admin-form');
  var query=new URL(location.href).searchParams;
  var caption=(query.has('ID')||query.has('brand')||normalized(location.href)===normalized(config.edit||'/'))?editCaption:addCaption;
  if(!root.querySelector('[data-admin-form-header]')){
   var header=element('div','type-page-header type-flex align-items-center justify-content-between');
   header.dataset.adminFormHeader='1';
   var back=element('a','btn btn-label-secondary');
   back.href=config.manage;back.dataset.adminCancel='1';
   back.append(element('i','bx bx-arrow-back me-2'),document.createTextNode('العودة إلى القائمة'));
   header.append(element('h1','h4 mb-0',caption),back);
   root.prepend(header);
  }
  var title=root.querySelector('.card-header');
  if(title&&!title.querySelector('input,select,textarea,button,a'))title.hidden=true;
  main.querySelectorAll('input,textarea').forEach(function(x){if(/(?:NameEn|TitleEn|txtEn|_En|English)$/i.test(x.id))x.dir='ltr';});main.querySelectorAll('.ajax__fileupload_selectFileButton').forEach(function(x){x.textContent='اختيار ملف';});main.querySelectorAll('.ajax__fileupload_dropzone').forEach(function(x){x.textContent='اسحب الملف هنا أو اختره من الجهاز';});main.querySelectorAll('.ajax__fileupload_topFileStatus').forEach(function(x){if(/Please select/.test(x.textContent))x.textContent=folder==='Brands'||folder==='Users'?'يبدأ الرفع تلقائيًا عند اختيار الصورة.':'اختر الملف ثم اضغط رفع الملف.';});main.querySelectorAll('a[href]').forEach(function(link){if(normalized(link.href)===config.manage.toLowerCase()){link.dataset.adminCancel='1';}});if(config.special){var summary=main.querySelector('[data-admin-summary]');if(summary)summary.hidden=true;}
  if(window.jQuery&&jQuery.fn.select2){jQuery(function(){main.querySelectorAll('select.form-select').forEach(function(select){if(jQuery(select).data('select2'))return;jQuery(select).select2({dir:getComputedStyle(select).direction,width:'100%',dropdownParent:jQuery(select).parent(),minimumResultsForSearch:0,language:{noResults:function(){return 'لا توجد نتائج';}}});});});}
  main.querySelectorAll('[onclick]').forEach(function(link){var code=link.getAttribute('onclick');if(/confirm\(/.test(code)){link.dataset.adminConfirm=(code.match(/confirm\(['"]([^'"]*)/)||[])[1]||'هل تريد تنفيذ هذه العملية؟';link.setAttribute('onclick',code.replace(/return\s+confirm\([\s\S]*?\);?/,''));}});
  var save=main.querySelector('[id$=btnSave]');if(save&&folder!=='Users'&&!main.querySelector('[data-admin-flags]')){var candidates=Array.from(main.querySelectorAll('input[type=checkbox]')).filter(function(box){return !box.closest('table')&&(!config.special||box.id.endsWith('chkEnabled'));});var flags=element('div','col-12 system-admin-flags');flags.dataset.adminFlags='1';candidates.forEach(function(box){var wrap=box.closest('.form-check')||box.closest('[class*=col-]');if(wrap&&!wrap.querySelector('input:not([type=checkbox]),select,textarea'))flags.appendChild(wrap);});var action=save.closest('[class*=col-]')||save.parentElement;if(flags.children.length&&action)action.before(flags);}
  main.querySelectorAll('nav[aria-label="إعدادات الشكاوى والاقتراحات"]').forEach(function(x){x.hidden=true;});
 }
 function initialize(){bindRequests();bindSearch();document.querySelectorAll('nav[aria-label="إعدادات الشكاوى والاقتراحات"]').forEach(function(x){x.hidden=true;});document.querySelectorAll('#erp-main-content [onclick]').forEach(function(link){var code=link.getAttribute('onclick');if(/confirm\(/.test(code)){link.dataset.adminConfirm=(code.match(/confirm\(['"]([^'"]*)/)||[])[1]||'هل تريد تنفيذ هذه العملية؟';link.setAttribute('onclick',code.replace(/return\s+confirm\([\s\S]*?\);?/,''));}});if(config.editor)initializeEditor();else initializeList();if(window.AdminForms)AdminForms.init();document.querySelectorAll('[data-bs-toggle=tooltip]').forEach(function(e){if(window.bootstrap)bootstrap.Tooltip.getOrCreateInstance(e,{trigger:'hover focus',container:'body'});});}
 document.addEventListener('click',function(event){var link=event.target.closest('a,button,input[type=submit]');if(!link)return;
  if(config.editor){if(/btnSave/i.test(link.id)&&Array.from(document.querySelectorAll('.ajax__fileupload')).some(function(x){return /\((pending|uploading|error)\)/i.test(x.textContent); })){event.preventDefault();event.stopImmediatePropagation();notice('انتظر اكتمال رفع الملفات أو أزل الملف الذي تعذر رفعه.',true);return;}if(link.dataset.adminCancel||link.id.endsWith('btnCancel')){event.preventDefault();event.stopImmediatePropagation();cancelEditor();return;}}
  if(link.dataset.adminAdd){event.preventDefault();open(config.add||config.manage,addCaption);return;}
  if(link.dataset.adminEdit){event.preventDefault();event.stopImmediatePropagation();var href=link.getAttribute('href'),row=link.closest('tr');if(href&&href.indexOf('javascript:')!==0&&permitted(href)){open(href,editCaption);return;}if(row&&row.dataset.adminId)open((config.edit||config.manage)+'?'+(config.special==='permissions'?'role=':config.special==='integration'?'brand=':'ID=')+encodeURIComponent(row.dataset.adminId),editCaption);return;}
  if(link.dataset.adminConfirm&&!confirmed.has(link)){event.preventDefault();event.stopImmediatePropagation();pending=link;confirmationAccepted=false;var active=document.querySelector('#erp-main-content .modal.show');suspendedModal=active?bootstrap.Modal.getInstance(active):null;if(suspendedModal)suspendedModal.hide();document.querySelector('[data-confirm-message]').textContent=link.dataset.adminConfirm;bootstrap.Modal.getOrCreateInstance(document.getElementById('systemAdminConfirm')).show();}
 },true);
 document.querySelector('[data-confirm-action]').addEventListener('click',function(){confirmationAccepted=true;var link=pending;pending=null;bootstrap.Modal.getOrCreateInstance(document.getElementById('systemAdminConfirm')).hide();if(link){confirmed.add(link);link.click();confirmed.delete(link);}});
 document.getElementById('systemAdminConfirm').addEventListener('hidden.bs.modal',function(){if(suspendedModal&&!confirmationAccepted)suspendedModal.show();suspendedModal=null;pending=null;});
 if(config.editor)document.addEventListener('keydown',function(e){if(!e.defaultPrevented&&e.key==='Escape'&&!document.querySelector('dialog[open]')&&!document.querySelector('.modal.show,.select2-container--open')){e.preventDefault();cancelEditor();}});
 window.SystemAdministration={notice:notice,finish:finish,initialize:initialize,open:open,setCounts:function(value){counts=value;}};
 function bindSearch(){if(searchHook||!window.jQuery||!jQuery.fn.dataTable)return;searchHook=true;jQuery.fn.dataTable.ext.search.push(function(settings,data,index){if((!localName&&!localState)||!settings.nTable||settings.nTable.id!=='ERPTable'||config.editor)return true;var row=settings.aoData[index].nTr;if(!row)return false;if(localState&&row.dataset.adminActive!==localState)return false;var indexes=config.special==='permissions'?[0]:config.special==='integration'?[0,1]:Array.from(settings.nTable.tHead.rows[0].cells).map(function(c,i){return /الاسم|العنوان|اسم |^المستخدم$/.test(c.textContent.trim())&&!/^نوع /.test(c.textContent.trim())?i:-1;}).filter(function(i){return i>=0;});var text=(row.dataset.adminName||'')+' '+row.textContent+' '+(indexes.length?indexes.map(function(i){return data[i];}):data.slice(0,2)).join(' ');return !localName||normalizedText(text).includes(localName);});}
 if(!config.editor)restoreList();
 function firstLoad(){
  initialize();
  if(!config.editor){
   if((localName||localState)&&window.jQuery&&jQuery.fn.dataTable&&jQuery.fn.dataTable.isDataTable('#ERPTable')){
    jQuery('#ERPTable').DataTable().draw();
   }
   document.querySelectorAll('nav[aria-label="إعدادات الشكاوى والاقتراحات"]').forEach(function(x){x.hidden=true;});var query=new URL(location.href).searchParams;if(query.get('new')==='1')open(config.add||config.manage,addCaption);else if(query.get('edit')&&/^\d+$/.test(query.get('edit')))open((config.special==='integration'?config.manage+'?brand=':config.edit+'?ID=')+query.get('edit'),editCaption);}}
 if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',firstLoad);else firstLoad();
 function bindRequests(){if(requestHook||!window.Sys||!Sys.WebForms)return;requestHook=true;var manager=Sys.WebForms.PageRequestManager.getInstance();manager.add_initializeRequest(function(sender,args){if(manager.get_isInAsyncPostBack())args.set_cancel(true);});manager.add_beginRequest(function(sender,args){var source=args.get_postBackElement();if(!source||(!source.id.includes('ContentPlaceHolder1')&&source.id!=='reloadAdmin'))return;var controls=document.getElementById('pnlTableActions'),t=document.getElementById('ERPTable');if(controls&&t)t.before(controls);document.querySelectorAll('#erp-main-content .modal.show').forEach(function(x){var modal=bootstrap.Modal.getInstance(x);if(modal)modal.hide();});if(window.jQuery&&jQuery.fn.dataTable&&jQuery.fn.dataTable.isDataTable('#ERPTable'))jQuery('#ERPTable').DataTable().destroy();document.querySelectorAll('[data-bs-toggle=tooltip]').forEach(function(e){var tip=bootstrap.Tooltip.getInstance(e);if(tip)tip.dispose();});});manager.add_endRequest(function(sender,args){if(args.get_error()){notice('تعذر إكمال العملية. أعد المحاولة.',true);args.set_errorHandled(true);}initialize();});}
}());
