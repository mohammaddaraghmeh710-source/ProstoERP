"""Reproduce the original ProstoERP inventory directly from the pinned Git tree."""
import csv
import io
import re
import subprocess
import sys
import tarfile
import xml.etree.ElementTree as ET
from pathlib import Path

BASE = '70127d564d88ad6a0a765fc394f055ae08b5b706'
OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
if sys.argv[1:] not in (['--check'], ['--write']):
    raise SystemExit('Choose --check or --write')
files = {}
with subprocess.Popen(['git', 'archive', BASE, 'Portal', 'Database', 'Prosto_ERP_API',
                       'Prosto_ERP_ClassLibrary'], cwd=ROOT, stdout=subprocess.PIPE) as proc:
    with tarfile.open(fileobj=proc.stdout, mode='r|') as archive:
        for member in archive:
            if not member.isfile():
                continue
            name = member.name
            files[name] = ''
            if name.lower().endswith(('.cs','.vb','.dbml','.sql','.aspx','.ashx','.ascx','.master')):
                raw = archive.extractfile(member).read()
                codec = 'utf-16' if raw.startswith((b'\xff\xfe', b'\xfe\xff')) else 'utf-8-sig'
                files[name] = raw.decode(codec, errors='replace')
    if proc.wait():
        raise SystemExit('Cannot read baseline commit')

def emit(name, header, rows, expected=None):
    if expected is not None and len(rows) != expected:
        raise ValueError((name, len(rows), expected))
    stream = io.StringIO()
    writer = csv.writer(stream, lineterminator='\n')
    writer.writerow(header.split())
    writer.writerows(sorted(rows))
    target = OUT / (name + '.csv')
    payload = stream.getvalue().encode()
    if sys.argv[1] == '--write':
        target.write_bytes(payload)
    elif target.read_text(encoding='utf-8') != stream.getvalue():
        raise SystemExit('Inventory mismatch in ' + name)
    print(name, len(rows))

def group(path):
    for key, pattern in [
        ('Diagnostics','TestPages'), ('Reporting','HR_Workflows/.*Report'),
        ('HumanResources','Employees/Requests|HR_Leaves|HR_Vacations|/HR/|VacationsSchedule|HRProfile|HR_Requests|HR_Types'),
        ('Workflow','HR_Workflows'), ('Attendance','Attendance|BioTime|Shift|WorkSchedule'),
        ('Academy','Academy|AssessmentTraining|PolicyExecution|DeptVideo'),
        ('SystemManagement','SystemGuide|WorkGuides|GuideMedia|SystemAdmin|WorkGuide_Retirement'),
        ('Content','News|Information|Splash|ContentManagement'), ('Circulars','Circular'),
        ('SupportDesk','Support|Employee_Feedback'), ('Correspondence','Correspondence'),
        ('Customer','CustomerPortal|Customer.Master|CustomerAccess'),
        ('CRM','CRM_|/CRM/|QRCode_Reader'), ('Employee','Employees|Nationalities|Genders'),
        ('Organization','Branches|Brands|Departments|JobTitle|QRCode|Branch25'),
        ('Identity','Users|login|ForgotPassword|Password_Reset'), ('Notification','Email_Notification'),
        ('Shared','Mobile_API|Site.Master')]:
        if re.search(pattern,path,re.I):
            return key
    raise ValueError(path)

portal, scripts, checks, refs, ddl, mapping = [], [], [], [], [], []
for path, body in files.items():
    if path.startswith('Portal/') and path.lower().endswith(('.aspx','.ashx','.ascx','.master')):
        inherit = re.search(r'(?:Inherits|Class)\s*=\s*"([^"]+)"',body.split("%>",1)[0],re.I)
        host = ('Customer' if 'CustomerPortal/' in path or 'Customer.Master' in path
                else 'Employee' if '/Employees/' in path or 'SupportEmployeePage' in body else 'Review' if '/TestPages/' in path
                else 'Shared' if '/Controls/' in path or '/Modules/' not in path else 'Admin/shared')
        code = path+'.vb' if path+'.vb' in files else ''
        signs = [word for word in ('SessionManager','IsAdmin','Permission','Authorize','UserID','BrandID','HttpException')
                 if word.lower() in (body+files.get(code,'')).lower()]
        portal.append((path,group(path),host,inherit[1] if inherit else '',code,'|'.join(signs)))
    if path.startswith('Database/') and re.search('test',path.split('/')[-1],re.I):
        checks.append((path,group(path),'review historical expectations' if re.search(
            'Feedback|WorkGuide|Training|Suppliers|Retirement',path,re.I) else 'unexecuted'))
    if path.endswith('.dbml'):
        for fn in ET.fromstring(body).findall('{*}Function'):
            mapping.append((fn.get('Name'),fn.get('Method'),len(fn.findall('{*}Parameter'))))
    if path.endswith('.sql'):
        scripts.append((path,group(path),'review retirement' if re.search('retir|remove',path,re.I)
                        else 'test' if 'test' in path.lower() else 'review before use'))
        for m in re.finditer(r'\b(create(?:\s+or\s+alter)?|alter|drop)\s+(table|proc(?:edure)?|function|view|trigger|type)\s+(?:if\s+exists\s+)?((?:\[?\w+\]?\.)?\[?\w+\]?)',body,re.I):
            ddl.append((path,body.count('\n',0,m.start())+1,' '.join(m[1].upper().split()),m[2].upper(),m[3].replace('[','').replace(']','')))
    if path.endswith(('.sql','.vb','.cs','.ashx','.aspx','.ascx')) and not path.lower().endswith('.designer.vb'):
        seen = set()
        for i,line in enumerate(body.splitlines(),1):
            for obj in re.findall(r'\b(?:dbo\]?|\[dbo\])\.\[?([a-z_]\w*)',line,re.I):
                if obj.lower() not in seen:
                    refs.append((path,i,'dbo.'+obj))
                    seen.add(obj.lower())

emit('portal','path proposed_module audience_hint base_or_handler code_behind local_access_terms',portal,175)
emit('scripts','path proposed_module disposition',scripts,172)
emit('test-assets','path proposed_module status',checks)
emit('dbml','object method parameters',mapping,144)
emit('ddl','script line operation kind object',ddl)
emit('references','source first_line object',refs)

# These prefixes are declared on controller classes, including partial UsersController.
routes = []
controllers = {
    'AttendanceController': ('Attendance','AttendanceAuthentication'),
    'CircularsController': ('Circulars','MobileSession'),
    'CorrespondenceController': ('Correspondence','MobileSession'),
    'CustomerPortalController': ('Customer','MobileTransport'),
    'EmailNotificationController': ('Notification','IntegrationBasicAuthentication'),
    'ERPController': ('Content','Authentication'),
    'MobileController': ('Content','MobileTransport'),
    'RetiredFeedbackController': ('SupportDesk','MobileTransport'),
    'UsersController': ('Identity','MobileTransport'),
    'UsersPasswordReset': ('Identity','MobileTransport'),
}
directory = 'Prosto_ERP_API/Controllers/'
for controller,(owner,guard) in controllers.items():
    path = directory+controller+'.cs'
    body = files[path]
    parent = files[directory+'UsersController.cs'] if controller == 'UsersPasswordReset' else body
    prefix = re.search(r'RoutePrefix\("([^"]+)"',parent)
    for attr in re.finditer(r'\bRoute\("([^"]*)"\)',body):
        line = body.count('\n',0,attr.start())+1
        action = re.search(r'public\s+(?:async\s+)?[\w<>]+\s+(\w+)\s*\(',body[attr.end():])
        attrs = body[body.rfind('}',0,attr.start())+1:attr.end()+action.start()]
        method = re.search(r'Http(Get|Post)\b',attrs)
        verb = method[1].upper() if method else 'GET|POST|PUT|PATCH|DELETE'
        url = '/'+((prefix[1]+'/' if prefix else '')+attr[1]).strip('/')
        module = 'Identity' if action[1] in ('DeviceStatus','Logout') and controller=='MobileController' else owner
        guards = [guard]+[key for key in ('CustomerSession','MobileSession','IntegrationBasicAuthentication')
                          if key in attrs and key != guard]
        routes.append((verb,url,module,'+'.join(guards),action[1],path,line,
                       '410 FEEDBACK_MOVED' if action[1]=='Gone' else 'attribute'))
assert len(routes)==39, len(routes)
for verb, url, action, source in [
    ('GET','/api/values','Get','Values'),('GET','/api/values/{id}','Get','Values'),
    ('POST','/api/values','Post','Values'),('PUT','/api/values/{id}','Put','Values'),
    ('DELETE','/api/values/{id}','Delete','Values'),('MVC','/Home/Index','Index','Home'),
    ('MVC','/Help/Index','Index','Help'),('MVC','/Help/Api/{apiId}','Api','Help'),
    ('MVC','/Help/ResourceModel?modelName=…','ResourceModel','Help')]:
    path = ('Prosto_ERP_API/Areas/HelpPage/Controllers/' if source=='Help' else directory)+source+'Controller.cs'
    line = next(i for i,s in enumerate(files[path].splitlines(),1) if 'public ' in s and action+'(' in s
                and (action!='Get' or ('int id' in s)==('id' in url)))
    routes.append((verb,url,'Diagnostics','review',action,path,line,'conventional candidate'))
emit('routes','verb route proposed_module declared_filter_hint action source line behavior',routes)

# DBML references often appear as method calls without a schema name.
calls = []
functions = {method.lower(): obj for obj, method, _ in mapping}
for path,body in files.items():
    if not path.startswith(('Portal/', 'Prosto_ERP_API/', 'Prosto_ERP_ClassLibrary/')):
        continue
    if not path.lower().endswith(('.vb','.cs','.ashx','.aspx')) or path.lower().endswith('.designer.vb'):
        continue
    for line_no, line in enumerate(body.splitlines(),1):
        for method in re.findall(r'\.(\w+)\s*\(',line):
            if method.lower() in functions:
                calls.append((path,line_no,method,functions[method.lower()]))
emit('dbml-calls','source line method object',calls)

def require(condition, label):
    if not condition:
        raise ValueError(label)

pairs = {(row[0],row[1]):row for row in routes}
require(len(pairs)==len(routes),'duplicate routes')
require(pairs['GET','/api/Get_InfoPages'][3]=='MobileTransport+MobileSession','employee filter')
require(pairs['GET','/api/v1/customer/me'][3]=='MobileTransport+CustomerSession','customer filter')
require(sum(row[-1]=='410 FEEDBACK_MOVED' for row in routes)==5,'retired routes')
require('HttpStatusCode.Gone,"FEEDBACK_MOVED"' in files[directory+'RetiredFeedbackController.cs'],'retirement')
require('UserTypeIDs' in files[directory+'MobileController.cs'],'page audiences')
sql = files['Database/Mobile_API/002_Procedures.sql'].split('PROCEDURE dbo.MobileApi_InfoPages',1)[1].split('\nEND;',1)[0]
for token in ('@Now>=p.StartUtc AND @Now<p.EndUtc','Information_Pages_ForBrand(@Brand)',
              'ORDER BY Item_Order,ID','ORDER BY p.ID,t.ID','@Role=1 OR p.AllUserTypes=1'):
    require(token in sql, token)
for token in ('IsolationLevel.Serializable','input.submissionKey','HR_Workflows_Write'):
    require(token in files['Portal/AppCode/HRRequestData.vb'],token)
print('Baseline source checks passed')
