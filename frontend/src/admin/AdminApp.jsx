import { useEffect, useState } from 'react';
import { apiRequest, clearSession, getSessionUser, login } from '../services/api';
import './admin.css';
import ReportsPage from './ReportsPage.jsx';
import ExamsPage from './ExamsPage.jsx';
import BillingPage from './BillingPage.jsx';
import TransportPage from './TransportPage.jsx';
import ResourcesPage from './ResourcesPage.jsx';
import CommunicationsPage from '../communications/CommunicationsPage.jsx';
import CalendarPage from '../calendar/CalendarPage.jsx';
import HrPage from './HrPage.jsx';
import AnalyticsPage from './AnalyticsPage.jsx';
import AiAssistantPage from '../ai/AiAssistantPage.jsx';
import SubscriptionPage from './SubscriptionPage.jsx';
import LearningIntelligencePage from './LearningIntelligencePage.jsx';
import LearningTutorPage from '../ai/LearningTutorPage.jsx';

const copy = {
  fa: { title:'مدیریت مدرسه دانش', subtitle:'سامانه یکپارچه مدیریت آموزشی', email:'ایمیل', password:'گذرواژه', signIn:'ورود به سامانه', dashboard:'داشبورد', students:'دانش‌آموزان', teachers:'معلمان', classes:'کلاس‌ها', courses:'دروس', contacts:'درخواست‌های تماس', logout:'خروج', welcome:'خوش آمدید', totalStudents:'دانش‌آموز فعال', totalTeachers:'معلم فعال', totalClasses:'کلاس', totalCourses:'دوره', loadError:'دریافت اطلاعات با خطا مواجه شد.', addStudent:'ثبت دانش‌آموز', firstName:'نام', lastName:'نام خانوادگی', number:'شماره دانش‌آموزی', grade:'پایه تحصیلی', save:'ذخیره', cancel:'انصراف', search:'جست‌وجو در دانش‌آموزان', noData:'هنوز اطلاعاتی ثبت نشده است.', demo:'برای ورود از اطلاعات حساب سازمانی استفاده کنید.' },
  en: { title:'Danesh School Admin', subtitle:'School management workspace', email:'Email', password:'Password', signIn:'Sign in', dashboard:'Dashboard', students:'Students', teachers:'Teachers', classes:'Classes', courses:'Courses', contacts:'Contact requests', logout:'Sign out', welcome:'Welcome', totalStudents:'Active students', totalTeachers:'Active teachers', totalClasses:'Classes', totalCourses:'Courses', loadError:'Could not load data.', addStudent:'Add student', firstName:'First name', lastName:'Last name', number:'Student number', grade:'Grade', save:'Save', cancel:'Cancel', search:'Search students', noData:'No records yet.', demo:'Use your organization account credentials.' }
};

export default function AdminApp() {
  const [lang,setLang] = useState('fa');
  const t = copy[lang];
  const [user,setUser] = useState(getSessionUser());
  const [email,setEmail] = useState('');
  const [tenantSlug,setTenantSlug] = useState('danesh-school');
  const [password,setPassword] = useState('');
  const [mfaCode,setMfaCode] = useState('');
  const [mfaRequired,setMfaRequired] = useState(false);
  const [error,setError] = useState('');
  const [loading,setLoading] = useState(false);
  const [summary,setSummary] = useState(null);
  const [students,setStudents] = useState([]);
  const [query,setQuery] = useState('');
  const [showForm,setShowForm] = useState(false);
  const [form,setForm] = useState({firstName:'',lastName:'',studentNumber:'',gradeLevel:''});
  const [notice,setNotice] = useState('');
  const [users,setUsers] = useState([]);
  const [userForm,setUserForm] = useState({fullName:'',email:'',password:'',role:'Staff',preferredLanguage:'fa',relatedStudentId:'',relatedTeacherId:''});
  const [showUserForm,setShowUserForm] = useState(false);
  const reportKey = window.location.pathname.split('/admin/reports/')[1]?.split('/')[0];
  const isExamsPage = window.location.pathname === '/admin/exams';
  const isBillingPage = window.location.pathname === '/admin/billing';
  const isTransportPage = window.location.pathname === '/admin/transport';
  const isResourcesPage = window.location.pathname === '/admin/resources';
  const isCommunicationsPage = window.location.pathname === '/admin/communications';
  const isCalendarPage = window.location.pathname === '/admin/calendar';
  const isHrPage = window.location.pathname === '/admin/hr';
  const isAnalyticsPage = window.location.pathname === '/admin/analytics';
  const isAiPage = window.location.pathname === '/admin/ai-assistant';
  const isAuditPage = window.location.pathname === '/admin/audit';
  const isSecurityPage = window.location.pathname === '/admin/security';
  const isTenantPage = window.location.pathname === '/admin/tenant';
  const isAccessControlPage = window.location.pathname === '/admin/access-control';
  const isSubscriptionPage = window.location.pathname === '/admin/subscription';
  const isLearningIntelligencePage = window.location.pathname === '/admin/learning-intelligence';
  const isLearningStudioPage = window.location.pathname === '/admin/learning-studio';

  async function loadUsers() {
    try { setUsers(await apiRequest('/users')); } catch(e) { setError(e.message); }
  }
  async function createUser(e) {
    e.preventDefault(); setError(''); setNotice('');
    try {
      await apiRequest('/users',{method:'POST',body:JSON.stringify({
        ...userForm,
        relatedStudentId: userForm.relatedStudentId ? Number(userForm.relatedStudentId) : null,
        relatedTeacherId: userForm.relatedTeacherId ? Number(userForm.relatedTeacherId) : null
      })});
      setUserForm({fullName:'',email:'',password:'',role:'Staff',preferredLanguage:'fa',relatedStudentId:'',relatedTeacherId:''});
      setShowUserForm(false); setNotice(lang==='fa'?'حساب کاربری ایجاد شد.':'User account created.');
      await loadUsers();
    } catch(e) { setError(e.message); }
  }
  async function toggleUser(item) {
    try { await apiRequest(`/users/${item.id}/status`,{method:'PATCH',body:JSON.stringify(!item.isActive)}); await loadUsers(); }
    catch(e) { setError(e.message); }
  }
  async function loadDashboard() {
    setLoading(true); setError('');
    try {
      const [stats,list] = await Promise.all([apiRequest('/dashboard/summary'),apiRequest('/students?page=1&pageSize=50')]);
      setSummary(stats); setStudents(list.items || []);
    } catch (e) { setError(e.message || t.loadError); }
    finally { setLoading(false); }
  }
  useEffect(()=>{ if(user && ['Admin','Staff'].includes(user.role)) loadDashboard(); if(user?.role==='Admin') loadUsers(); },[user]);
  async function handleLogin(e) {
    e.preventDefault(); setLoading(true); setError('');
    try { const result = await login(email,password,mfaCode,tenantSlug); if (!['Admin','Staff','PlatformAdmin'].includes(result.role)) { window.location.href='/portal'; return; } setUser(getSessionUser()); }
    catch(e) { if(e.mfaRequired) setMfaRequired(true); setError(e.message); }
    finally { setLoading(false); }
  }
  async function saveStudent(e) {
    e.preventDefault(); setError(''); setNotice('');
    try {
      await apiRequest('/students',{method:'POST',body:JSON.stringify(form)});
      setForm({firstName:'',lastName:'',studentNumber:'',gradeLevel:''}); setShowForm(false); setNotice(lang==='fa'?'دانش‌آموز با موفقیت ثبت شد.':'Student created successfully.'); await loadDashboard();
    } catch(e) { setError(e.message); }
  }
  async function searchStudents(e) {
    e.preventDefault();
    try { const result=await apiRequest(`/students?search=${encodeURIComponent(query)}&page=1&pageSize=50`); setStudents(result.items || []); }
    catch(e) { setError(e.message); }
  }
  if (!user) return <main className="admin-login" dir={lang==='fa'?'rtl':'ltr'}>
    <button className="language-switch" onClick={()=>setLang(lang==='fa'?'en':'fa')}>{lang==='fa'?'English':'فارسی'}</button>
    <form className="login-card" onSubmit={handleLogin}>
      <div className="admin-mark">✳</div><h1>{t.title}</h1><p>{t.subtitle}</p>
      <label>{lang==='fa'?'شناسه فضای مدرسه':'School workspace'}<input value={tenantSlug} onChange={e=>setTenantSlug(e.target.value)} autoComplete="organization" required /></label>
      <label>{t.email}<input type="email" autoComplete="username" value={email} onChange={e=>setEmail(e.target.value)} required /></label>
      <label>{t.password}<input type="password" autoComplete="current-password" value={password} onChange={e=>setPassword(e.target.value)} required /></label>
      {mfaRequired && <label>{lang==='fa'?'کد برنامه احراز هویت':'Authenticator code'}<input inputMode="numeric" autoComplete="one-time-code" maxLength={6} value={mfaCode} onChange={e=>setMfaCode(e.target.value.replace(/\D/g,''))} required /></label>}
      {error && <div className="admin-error" role="alert">{error}</div>}
      <button className="admin-primary" disabled={loading}>{loading?'…':t.signIn}</button>
      <small>{lang==='fa'?'برای ورود از اطلاعات حساب سازمانی استفاده کنید.':'Use your organization account credentials.'}</small>
    </form>
  </main>;

  if (user.role==='PlatformAdmin' && window.location.pathname === '/admin/platform-finance') return <PlatformFinancePage language={lang} onBack={()=>{window.location.href='/admin';}} />;
  if (user.role==='PlatformAdmin') return <PlatformTenantManagementPage language={lang} onLogout={()=>{clearSession();setUser(null);}} />;
  if (isSubscriptionPage) return ['Admin','Staff'].includes(user.role) ? <SubscriptionPage language={lang} role={user.role} /> : <main className="admin-shell">Access denied.</main>;
  if (isLearningIntelligencePage) return ['Admin','Staff'].includes(user.role) ? <LearningIntelligencePage language={lang} /> : <main className="admin-shell">Access denied.</main>;
  if (isLearningStudioPage) return ['Admin','Staff','Teacher'].includes(user.role) ? <LearningTutorPage language={lang} mode="teacher" isAdmin={user.role==='Admin'} /> : <main className="admin-shell">Access denied.</main>;
  if (isAuditPage) return <AuditPage language={lang} />;
  if (isSecurityPage) return <MfaSettingsPage language={lang} />;
  if (isTenantPage) return <TenantManagementPage language={lang} />;
  if (isAccessControlPage) return user.role === 'Admin' ? <AccessControlPage language={lang} /> : <main className="admin-shell">Access denied.</main>;
  if (reportKey) return <ReportsPage reportKey={reportKey} onBack={()=>{window.location.href="/admin";}} />;
  if (isExamsPage) return <ExamsPage mode="manage" />;
  if (isBillingPage) return <BillingPage language={lang} />;
  if (isTransportPage) return <TransportPage language={lang} />;
  if (isResourcesPage) return <ResourcesPage language={lang} />;
  if (isCommunicationsPage) return <CommunicationsPage language={lang} audience="admin" />;
  if (isCalendarPage) return <CalendarPage language={lang} canManage={['Admin','Staff','Teacher'].includes(user.role)} />;
  if (isHrPage) return user.role === 'Admin' || user.role === 'Staff' ? <HrPage language={lang} /> : <main className="admin-shell">Access denied.</main>;
  if (isAnalyticsPage) return ['Admin','Staff'].includes(user.role) ? <AnalyticsPage language={lang} /> : <main className="admin-shell">Access denied.</main>;
  if (isAiPage) return <AiAssistantPage language={lang} />;

  return <div className="admin-shell" dir={lang==='fa'?'rtl':'ltr'}>
    <aside className="admin-sidebar">
      <div className="admin-brand"><span>✳</span><div><b>{t.title}</b><small>Danesh School</small></div></div>
      <nav><a className="selected" href="#dashboard">▦ {t.dashboard}</a><a href="#students">♙ {t.students}</a><a href="#teachers">♧ {t.teachers}</a><a href="#classes">▤ {t.classes}</a><a href="#courses">◇ {t.courses}</a><a href="#contacts">✉ {t.contacts}</a>{user.role === 'Admin' && <a href="#users">♙ User accounts</a>}<a href="/admin/exams">✎ {lang==='fa'?'آزمون‌ها':'Exams'}</a><a href="/admin/billing">€ {lang==='fa'?'شهریه و مالی':'Fees & Finance'}</a><a href="/admin/transport">🚐 {lang==='fa'?'سرویس مدارس':'Transport'}</a><a href="/admin/resources">📚 {lang==='fa'?'کتابخانه و انبار':'Library & Inventory'}</a><a href="/admin/communications">🔔 {lang==='fa'?'مرکز ارتباطات':'Communications'}</a><a href="/admin/calendar">📅 {lang==='fa'?'تقویم آموزشی':'School calendar'}</a>{['Admin','Staff'].includes(user.role)&&<a href="/admin/hr">👥 {lang==='fa'?'منابع انسانی و حقوق':'HR & Payroll'}</a>}{['Admin','Staff'].includes(user.role)&&<a href="/admin/analytics">✦ {lang==='fa'?'هوش تجاری و تحلیل':'Business intelligence'}</a>}{['Admin','Staff'].includes(user.role)&&<a href="/admin/learning-intelligence">🧠 {lang==='fa'?'هوشمندی یادگیری':'Learning intelligence'}</a>}{['Admin','Staff','Teacher'].includes(user.role)&&<a href="/admin/learning-studio">✎ {lang==='fa'?'استودیوی یادگیری':'Learning studio'}</a>}<a href="/admin/ai-assistant">✧ {lang==='fa'?'دستیار هوشمند':'AI assistant'}</a>{user.role==='Admin'&&<a href="/admin/audit">▣ {lang==='fa'?'تاریخچه فعالیت‌ها':'Audit trail'}</a>}<a href="/admin/security">⌑ {lang==='fa'?'امنیت حساب و MFA':'Account security & MFA'}</a><a href="/admin/tenant">🏫 {lang==='fa'?'مدیریت مدرسه و شعب':'School & campuses'}</a>{user.role==='Admin'&&<a href="/admin/access-control">🔐 {lang==='fa'?'نقش‌ها و سطح دسترسی':'Roles & permissions'}</a>}{user.role==='Admin'&&<a href="/admin/subscription">💳 {lang==='fa'?'اشتراک و پلن مدرسه':'Subscription & plan'}</a>}<a href="#reports">▤ Reports</a></nav>
      <button className="logout" onClick={()=>{clearSession();setUser(null);}}>↪ {t.logout}</button>
    </aside>
    <main className="admin-main">
      <header className="admin-topbar"><div><h1>{t.welcome}، {user.fullName}</h1><p>{t.subtitle}</p></div><div className="admin-actions"><button onClick={()=>setLang(lang==='fa'?'en':'fa')}>{lang==='fa'?'EN':'فا'}</button><button onClick={loadDashboard}>↻</button></div></header>
      {error && <div className="admin-error" role="alert">{error}</div>}{notice && <div className="admin-notice">{notice}</div>}
      <section className="admin-stats">
        {[[t.totalStudents,summary?.students ?? '—','♙'],[t.totalTeachers,summary?.teachers ?? '—','♧'],[t.totalClasses,summary?.classes ?? '—','▤'],[t.totalCourses,summary?.courses ?? '—','◇']].map(([label,value,icon])=><article key={label}><span>{icon}</span><small>{label}</small><strong>{value}</strong></article>)}
      </section>
      <section className="admin-panel" id="students">
        <div className="panel-heading"><div><h2>{t.students}</h2><p>{lang==='fa'?'مدیریت پرونده دانش‌آموزان':'Manage student records'}</p></div><button className="admin-primary compact" onClick={()=>setShowForm(v=>!v)}>{t.addStudent} +</button></div>
        <form className="student-search" onSubmit={searchStudents}><input value={query} onChange={e=>setQuery(e.target.value)} placeholder={t.search}/><button>{lang==='fa'?'جست‌وجو':'Search'}</button></form>
        {showForm && <form className="student-form" onSubmit={saveStudent}>{[['firstName',t.firstName],['lastName',t.lastName],['studentNumber',t.number],['gradeLevel',t.grade]].map(([key,label])=><label key={key}>{label}<input required value={form[key]} onChange={e=>setForm({...form,[key]:e.target.value})}/></label>)}<div><button className="admin-primary">{t.save}</button><button type="button" onClick={()=>setShowForm(false)}>{t.cancel}</button></div></form>}
        <div className="table-wrap"><table><thead><tr><th>{t.firstName}</th><th>{t.lastName}</th><th>{t.number}</th><th>{t.grade}</th><th>{lang==='fa'?'وضعیت':'Status'}</th></tr></thead><tbody>{students.map(s=><tr key={s.id}><td>{s.firstName}</td><td>{s.lastName}</td><td>{s.studentNumber}</td><td>{s.gradeLevel}</td><td><span className="status">{s.isActive?(lang==='fa'?'فعال':'Active'):(lang==='fa'?'غیرفعال':'Inactive')}</span></td></tr>)}</tbody></table>{!students.length && !loading && <p className="empty-state">{t.noData}</p>}</div>
      </section>
      {user.role === 'Admin' && <section className="admin-panel admin-users-panel" id="users">
        <div className="panel-heading"><div><h2>{lang==='fa'?'مدیریت حساب‌های کاربری':'User management'}</h2><p>{lang==='fa'?'ایجاد حساب و تعیین نقش دسترسی':'Create accounts and assign roles'}</p></div><button className="admin-primary compact" onClick={()=>setShowUserForm(v=>!v)}>{lang==='fa'?'حساب جدید +':'New account +'}</button></div>
        {showUserForm && <form className="student-form user-form" onSubmit={createUser}>
          <label>{lang==='fa'?'نام کامل':'Full name'}<input required value={userForm.fullName} onChange={e=>setUserForm({...userForm,fullName:e.target.value})}/></label>
          <label>Email<input type="email" required value={userForm.email} onChange={e=>setUserForm({...userForm,email:e.target.value})}/></label>
          <label>{lang==='fa'?'گذرواژه (حداقل ۱۲ نویسه)':'Password (12+ chars)'}<input type="password" minLength="12" required value={userForm.password} onChange={e=>setUserForm({...userForm,password:e.target.value})}/></label>
          <label>{lang==='fa'?'نقش':'Role'}<select value={userForm.role} onChange={e=>setUserForm({...userForm,role:e.target.value})}><option value="Admin">Admin</option><option value="Staff">Staff</option><option value="Teacher">Teacher</option><option value="Student">Student</option><option value="Parent">Parent</option></select></label>
          {(userForm.role==='Student'||userForm.role==='Parent')&&<label>{lang==='fa'?'شناسه دانش‌آموز مرتبط':'Related student ID'}<input type="number" required value={userForm.relatedStudentId} onChange={e=>setUserForm({...userForm,relatedStudentId:e.target.value})}/></label>}
          {userForm.role==='Teacher'&&<label>{lang==='fa'?'شناسه پروفایل معلم':'Teacher profile ID'}<input type="number" required value={userForm.relatedTeacherId} onChange={e=>setUserForm({...userForm,relatedTeacherId:e.target.value})}/></label>}
          <div><button className="admin-primary">{t.save}</button><button type="button" onClick={()=>setShowUserForm(false)}>{t.cancel}</button></div>
        </form>}
        <div className="table-wrap"><table><thead><tr><th>{lang==='fa'?'نام':'Name'}</th><th>Email</th><th>{lang==='fa'?'نقش':'Role'}</th><th>{lang==='fa'?'وضعیت':'Status'}</th><th>{lang==='fa'?'عملیات':'Actions'}</th></tr></thead><tbody>{users.map(item=><tr key={item.id}><td>{item.fullName}</td><td>{item.email}</td><td>{item.role}</td><td>{item.isActive?(lang==='fa'?'فعال':'Active'):(lang==='fa'?'غیرفعال':'Inactive')}</td><td><button className="user-status-button" onClick={()=>toggleUser(item)}>{item.isActive?(lang==='fa'?'غیرفعال‌سازی':'Disable'):(lang==='fa'?'فعال‌سازی':'Enable')}</button></td></tr>)}</tbody></table></div>
      </section>}
      <section className="admin-panel" id="reports">
        <div className="panel-heading"><div><h2>{lang==='fa'?'مرکز گزارش‌گیری':'Reporting center'}</h2><p>{lang==='fa'?'گزارش‌های رسمی با موتور Stimulsoft':'Official reports powered by Stimulsoft'}</p></div></div>
        <p><a className="report-card" href="/admin/exams">✎ {lang==='fa'?'مدیریت آزمون‌های آنلاین':'Online examination management'}</a> <a className="report-card" href="/admin/transport">🚐 {lang==='fa'?'مدیریت سرویس مدارس':'School transportation'}</a> <a className="report-card" href="/admin/resources">📚 {lang==='fa'?'کتابخانه و انبار':'Library & inventory'}</a> <a className="report-card" href="/admin/reports/calendar">📅 {lang==='fa'?'گزارش تقویم':'Calendar report'}</a> <a className="report-card" href="/admin/hr">👥 {lang==='fa'?'منابع انسانی و حقوق و دستمزد':'HR & Payroll'}</a> <a className="report-card" href="/admin/analytics">✦ {lang==='fa'?'هوش تجاری و تحلیل':'Business intelligence'}</a> <a className="report-card" href="/admin/learning-intelligence">🧠 {lang==='fa'?'هوشمندی یادگیری':'Learning intelligence'}</a> <a className="report-card" href="/admin/ai-assistant">✧ {lang==='fa'?'دستیار هوشمند':'AI assistant'}</a></p>
        <div className="report-cards">
          {[['students','فهرست دانش‌آموزان','Student directory','♙'],['attendance','حضور و غیاب','Attendance','◷'],['grades','نمرات و کارنامه','Grades & results','✎'],['enrollments','ثبت‌نام کلاس‌ها','Class enrollments','▤'],['exam-results','نتایج آزمون‌ها','Exam results','✎'],['fees','گزارش شهریه و دریافت‌ها','Fees & payments','€'],['transport','گزارش سرویس مدارس','Transport report','🚐'],['library','گزارش کتابخانه و امانت','Library & loans','📚'],['inventory','گزارش موجودی انبار','Inventory stock','📦'],['hr-employees','فهرست کارکنان','Employee directory','👥'],['hr-attendance','حضور و غیاب کارکنان','Staff attendance','◷'],['hr-leave','درخواست‌های مرخصی','Leave requests','🌴'],['payroll','گزارش حقوق و دستمزد','Payroll report','€'],['analytics-academic','تحلیل عملکرد تحصیلی','Academic analytics','◈'],['analytics-attendance','تحلیل روند حضور و غیاب','Attendance analytics','◷'],['analytics-finance','تحلیل مالی','Financial analytics','€'],['analytics-staff','تحلیل ظرفیت آموزشی','Teacher workload','♧'],['learning-intelligence','هوشمندی یادگیری','Learning intelligence','🧠']].map(([key,fa,en,ico])=><a className="report-card" key={key} href={`/admin/reports/${key}`}><span>{ico}</span><b>{lang==='fa'?fa:en}</b><small>Stimulsoft Viewer · PDF / Excel</small></a>)}
        </div>
      </section>
      <footer>Danesh School · API v1 · {user.role}</footer>
    </main>
  </div>;
}


function AuditPage({language}) {
  const [data,setData]=useState({items:[],total:0,page:1}); const [error,setError]=useState(''); const [loading,setLoading]=useState(true);
  async function load(page=1){setLoading(true);setError('');try{setData(await apiRequest(`/admin/audit?page=${page}&pageSize=50`));}catch(e){setError(e.message);}finally{setLoading(false);}}
  useEffect(()=>{load(1);},[]); const fa=language==='fa';
  return <main className="admin-shell"><section className="admin-panel"><div className="panel-heading"><div><h2>{fa?'تاریخچه فعالیت کاربران':'Audit trail'}</h2><p>{fa?'رویدادهای تغییر اطلاعات بدون ذخیره مقادیر حساس':'Change events without storing sensitive field values'}</p></div><a className="report-card" href="/admin">{fa?'بازگشت':'Back'}</a></div>{error&&<div className="admin-error">{error}</div>}{loading?<p>…</p>:<><div className="table-wrap"><table><thead><tr>{[fa?'زمان':'Time',fa?'کاربر':'Actor',fa?'عملیات':'Action',fa?'موجودیت':'Entity',fa?'فیلدهای تغییر‌یافته':'Changed fields',fa?'مسیر':'Path'].map(x=><th key={x}>{x}</th>)}</tr></thead><tbody>{data.items.map(x=><tr key={x.id}><td>{new Date(x.createdAtUtc).toLocaleString()}</td><td>{x.actorUserId??'—'}</td><td>{x.action}</td><td>{x.entityName} #{x.entityKey}</td><td>{x.changedFields}</td><td>{x.httpMethod} {x.requestPath}</td></tr>)}</tbody></table></div><div className="panel-heading"><span>{data.total} {fa?'رویداد':'events'}</span><button className="admin-primary" disabled={data.page<=1} onClick={()=>load(data.page-1)}>{fa?'قبلی':'Previous'}</button><button className="admin-primary" disabled={data.page*50>=data.total} onClick={()=>load(data.page+1)}>{fa?'بعدی':'Next'}</button></div></>}</section></main>;
}


function MfaSettingsPage({language}) {
  const [setup,setSetup]=useState(null); const [code,setCode]=useState(''); const [currentPassword,setCurrentPassword]=useState(''); const [enabled,setEnabled]=useState(false); const [message,setMessage]=useState(''); const [busy,setBusy]=useState(false); const fa=language==='fa';
  useEffect(()=>{apiRequest('/auth/mfa/status').then(result=>setEnabled(!!result.enabled)).catch(e=>setMessage(e.message));},[]);
  async function enroll(){setBusy(true);setMessage('');try{const result=await apiRequest('/auth/mfa/enroll',{method:'POST',body:JSON.stringify({currentPassword})});setSetup(result);}catch(e){setMessage(e.message);}finally{setBusy(false);}}
  async function confirm(){setBusy(true);setMessage('');try{await apiRequest('/auth/mfa/confirm',{method:'POST',body:JSON.stringify({code})});setEnabled(true);setSetup(null);setCode('');setMessage(fa?'احراز هویت دومرحله‌ای فعال شد.':'Multi-factor authentication enabled.');}catch(e){setMessage(e.message);}finally{setBusy(false);}}
  async function disable(){setBusy(true);setMessage('');try{await apiRequest('/auth/mfa/disable',{method:'POST',body:JSON.stringify({code})});setEnabled(false);setCode('');setMessage(fa?'MFA غیرفعال شد.':'MFA disabled.');}catch(e){setMessage(e.message);}finally{setBusy(false);}}
  return <main className="admin-shell"><section className="admin-panel"><div className="panel-heading"><div><h2>{fa?'امنیت حساب کاربری':'Account security'}</h2><p>{fa?'فعال‌سازی کد یک‌بارمصرف با برنامه Authenticator':'Time-based one-time passwords (TOTP)'}</p></div><a className="report-card" href="/admin">{fa?'بازگشت':'Back'}</a></div><p>{fa?'برای ورود امن‌تر، برنامه‌ای مانند Microsoft Authenticator یا Google Authenticator را به حساب متصل کنید.':'Connect an authenticator app such as Microsoft Authenticator or Google Authenticator.'}</p>{setup?<div className="admin-form"><p>{fa?'این کلید را در برنامه Authenticator وارد کنید. آن را محرمانه نگه دارید.':'Add this secret to your authenticator app. Keep it private.'}</p><code style={{wordBreak:'break-all'}}>{setup.secret}</code><p><a href={setup.otpauthUri}>{fa?'بازکردن لینک Authenticator':'Open authenticator link'}</a></p><label>{fa?'کد شش‌رقمی':'Six-digit code'}<input value={code} inputMode="numeric" maxLength={6} onChange={e=>setCode(e.target.value.replace(/\D/g,''))}/></label><button className="admin-primary" disabled={busy||code.length!==6} onClick={confirm}>{fa?'تأیید و فعال‌سازی':'Confirm and enable'}</button></div>:<div className="admin-form"><p>{enabled?(fa?'وضعیت: فعال':'Status: enabled'):(fa?'وضعیت: غیرفعال یا در انتظار راه‌اندازی':'Status: disabled or not configured')}</p>{!enabled?<><label>{fa?'گذرواژه فعلی':'Current password'}<input type="password" autoComplete="current-password" value={currentPassword} onChange={e=>setCurrentPassword(e.target.value)}/></label><button className="admin-primary" disabled={busy||!currentPassword} onClick={enroll}>{fa?'شروع راه‌اندازی MFA':'Set up MFA'}</button></>:<><label>{fa?'کد فعلی Authenticator':'Current authenticator code'}<input value={code} inputMode="numeric" maxLength={6} onChange={e=>setCode(e.target.value.replace(/\D/g,''))}/></label><button className="admin-primary" disabled={busy||code.length!==6} onClick={disable}>{fa?'غیرفعال‌کردن MFA':'Disable MFA'}</button></>}</div>}{message&&<p role="status">{message}</p>}<small>{fa?'کدهای بازیابی در این نسخه ارائه نشده‌اند؛ دستگاه یا کلید بازیابی حساب Authenticator را امن نگه دارید.':'Recovery codes are not included in this release. Keep your authenticator account/device recoverable.'}</small></section></main>;
}


function TenantManagementPage({language}) {
  const fa=language==='fa'; const [tenant,setTenant]=useState(null); const [settings,setSettings]=useState({defaultLanguage:'fa',timeZone:'Europe/Berlin',currency:'EUR'}); const [branches,setBranches]=useState([]); const [years,setYears]=useState([]); const [units,setUnits]=useState([]); const [error,setError]=useState(''); const [notice,setNotice]=useState('');
  const [branch,setBranch]=useState({name:'',code:'',address:'',phone:'',isMain:false});
  const [year,setYear]=useState({name:'',startsOn:'',endsOn:'',isCurrent:false});
  const [unit,setUnit]=useState({name:'',code:'',unitType:'Department'});
  async function load(){try{const [t,b,y,u]=await Promise.all([apiRequest('/tenant/current'),apiRequest('/tenant/branches'),apiRequest('/tenant/academic-years'),apiRequest('/tenant/organization-units')]);setTenant(t);setSettings({defaultLanguage:t.defaultLanguage,timeZone:t.timeZone,currency:t.currency});setBranches(b);setYears(y);setUnits(u);}catch(e){setError(e.message);}}
  useEffect(()=>{load();},[]);
  async function submit(path,body,reset){setError('');setNotice('');try{await apiRequest(path,{method:'POST',body:JSON.stringify(body)});reset();setNotice(fa?'اطلاعات با موفقیت ذخیره شد.':'Changes saved successfully.');await load();}catch(e){setError(e.message);}}
  async function saveSettings(e){e.preventDefault();setError('');setNotice('');try{await apiRequest('/tenant/settings',{method:'PUT',body:JSON.stringify(settings)});setNotice(fa?'تنظیمات ذخیره شد.':'Settings saved.');await load();}catch(e){setError(e.message);}}
  return <main className="admin-shell" dir={fa?'rtl':'ltr'}><section className="admin-panel"><div className="panel-heading"><div><h2>{fa?'مدیریت فضای مدرسه':'School workspace'}</h2><p>{fa?'تنظیمات مدرسه، شعب، سال تحصیلی و ساختار سازمانی':'Tenant settings, campuses, academic years and organization structure'}</p></div><a className="report-card" href="/admin">{fa?'بازگشت':'Back'}</a></div>{error&&<div className="admin-error">{error}</div>}{notice&&<p className="admin-success">{notice}</p>}{tenant&&<><div className="report-cards"><article className="report-card"><b>{tenant.name}</b><small>{tenant.slug}</small></article><article className="report-card"><b>{tenant.timeZone}</b><small>{fa?'منطقه زمانی':'Time zone'}</small></article><article className="report-card"><b>{tenant.currency}</b><small>{fa?'واحد پول':'Currency'}</small></article><article className="report-card"><b>{tenant.defaultLanguage==='fa'?'فارسی':'English'}</b><small>{fa?'زبان پیش‌فرض':'Default language'}</small></article></div><section className="report-card"><h3>{fa?'تنظیمات فضای مدرسه':'Workspace settings'}</h3><form onSubmit={saveSettings}><label>{fa?'زبان پیش‌فرض':'Default language'}<select value={settings.defaultLanguage} onChange={e=>setSettings({...settings,defaultLanguage:e.target.value})}><option value="fa">فارسی</option><option value="en">English</option></select></label><label>{fa?'منطقه زمانی':'Time zone'}<input required value={settings.timeZone} onChange={e=>setSettings({...settings,timeZone:e.target.value})}/></label><label>{fa?'واحد پول':'Currency'}<input required maxLength={3} value={settings.currency} onChange={e=>setSettings({...settings,currency:e.target.value.toUpperCase()})}/></label><button className="admin-primary">{fa?'ذخیره تنظیمات':'Save settings'}</button></form></section></>}<div className="report-cards"><section className="report-card"><h3>{fa?'افزودن شعبه':'Add campus'}</h3><form onSubmit={e=>{e.preventDefault();submit('/tenant/branches',branch,()=>setBranch({name:'',code:'',address:'',phone:'',isMain:false}));}}><label>{fa?'نام شعبه':'Campus name'}<input required value={branch.name} onChange={e=>setBranch({...branch,name:e.target.value})}/></label><label>{fa?'کد':'Code'}<input required value={branch.code} onChange={e=>setBranch({...branch,code:e.target.value})}/></label><label>{fa?'نشانی':'Address'}<input value={branch.address} onChange={e=>setBranch({...branch,address:e.target.value})}/></label><label>{fa?'تلفن':'Phone'}<input value={branch.phone} onChange={e=>setBranch({...branch,phone:e.target.value})}/></label><label><input type="checkbox" checked={branch.isMain} onChange={e=>setBranch({...branch,isMain:e.target.checked})}/>{fa?'شعبه اصلی':'Main campus'}</label><button className="admin-primary">{fa?'ثبت شعبه':'Save campus'}</button></form></section><section className="report-card"><h3>{fa?'تعریف سال تحصیلی':'Add academic year'}</h3><form onSubmit={e=>{e.preventDefault();submit('/tenant/academic-years',year,()=>setYear({name:'',startsOn:'',endsOn:'',isCurrent:false}));}}><label>{fa?'عنوان':'Name'}<input required value={year.name} onChange={e=>setYear({...year,name:e.target.value})}/></label><label>{fa?'شروع':'Starts'}<input type="date" required value={year.startsOn} onChange={e=>setYear({...year,startsOn:e.target.value})}/></label><label>{fa?'پایان':'Ends'}<input type="date" required value={year.endsOn} onChange={e=>setYear({...year,endsOn:e.target.value})}/></label><label><input type="checkbox" checked={year.isCurrent} onChange={e=>setYear({...year,isCurrent:e.target.checked})}/>{fa?'سال جاری':'Current year'}</label><button className="admin-primary">{fa?'ثبت سال':'Save year'}</button></form></section><section className="report-card"><h3>{fa?'افزودن واحد سازمانی':'Add organization unit'}</h3><form onSubmit={e=>{e.preventDefault();submit('/tenant/organization-units',unit,()=>setUnit({name:'',code:'',unitType:'Department'}));}}><label>{fa?'نام واحد':'Unit name'}<input required value={unit.name} onChange={e=>setUnit({...unit,name:e.target.value})}/></label><label>{fa?'کد واحد':'Unit code'}<input required value={unit.code} onChange={e=>setUnit({...unit,code:e.target.value})}/></label><label>{fa?'نوع واحد':'Unit type'}<select value={unit.unitType} onChange={e=>setUnit({...unit,unitType:e.target.value})}><option value="Department">Department</option><option value="Faculty">Faculty</option><option value="GradeGroup">Grade group</option><option value="Office">Office</option></select></label><button className="admin-primary">{fa?'ثبت واحد':'Save unit'}</button></form></section></div><h3>{fa?'شعب فعال':'Campuses'}</h3><ul>{branches.map(x=><li key={x.id}>{x.name} · {x.code} {x.isMain?'★':''}</li>)}</ul><h3>{fa?'سال‌های تحصیلی':'Academic years'}</h3><ul>{years.map(x=><li key={x.id}>{x.name} · {x.startsOn} — {x.endsOn} {x.isCurrent?'★':''}</li>)}</ul><h3>{fa?'واحدهای سازمانی':'Organization units'}</h3><ul>{units.map(x=><li key={x.id}>{x.name} · {x.code} ({x.unitType})</li>)}</ul></section></main>;
}


function PlatformTenantManagementPage({language,onLogout}) {
 const fa=language==='fa'; const [items,setItems]=useState([]); const [overview,setOverview]=useState(null); const [pendingInvoices,setPendingInvoices]=useState([]); const [error,setError]=useState(''); const [notice,setNotice]=useState(''); const [form,setForm]=useState({name:'',slug:'',adminFullName:'',adminEmail:'',adminPassword:'',defaultLanguage:'fa',timeZone:'Europe/Berlin',currency:'EUR'});
 async function load(){try{const [tenants,stats,invoices]=await Promise.all([apiRequest('/platform/tenants'),apiRequest('/saas/platform/overview'),apiRequest('/saas/platform/invoices?status=Pending')]);setItems(tenants);setOverview(stats);setPendingInvoices(invoices);}catch(e){setError(e.message);}} useEffect(()=>{load();},[]);
 async function create(e){e.preventDefault();setError('');setNotice('');try{await apiRequest('/platform/tenants',{method:'POST',body:JSON.stringify(form)});setForm({name:'',slug:'',adminFullName:'',adminEmail:'',adminPassword:'',defaultLanguage:'fa',timeZone:'Europe/Berlin',currency:'EUR'});setNotice(fa?'مدرسه جدید ایجاد شد.':'School tenant created.');await load();}catch(e){setError(e.message);}}
 async function toggleTenant(item){try{await apiRequest(`/platform/tenants/${item.id}/status`,{method:'PATCH',body:JSON.stringify(item.status==='Active'?'Suspended':'Active')});await load();}catch(e){setError(e.message);}}
 async function confirmInvoice(invoice){const amount=window.prompt(fa?`مبلغ تأییدشده برای ${invoice.invoiceNumber} (${invoice.currency})`:`Verified amount for ${invoice.invoiceNumber} (${invoice.currency})`,String(invoice.total));if(amount===null)return;const reference=window.prompt(fa?'شماره مرجع بانکی یا رسید':'Bank transfer / receipt reference','');if(reference===null)return;try{await apiRequest(`/saas/platform/invoices/${invoice.id}/confirm-payment`,{method:'POST',body:JSON.stringify({amount:Number(amount),currency:invoice.currency,reference})});setNotice(fa?'پرداخت با موفقیت تطبیق داده شد.':'Payment reconciled successfully.');await load();}catch(e){setError(e.message);}}
 return <main className="admin-shell" dir={fa?'rtl':'ltr'}><section className="admin-panel"><div className="panel-heading"><div><h2>{fa?'کنسول مرکزی Danesh School':'Danesh School · Platform Console'}</h2><p>{fa?'مدیریت سازمان‌ها، مدارس و اشتراک‌های تجاری':'Manage tenants, schools and commercial subscriptions'}</p></div><div><a className="user-status-button" href="/admin/platform-finance">{fa?'مرکز مالی':'Finance center'}</a> <button onClick={onLogout}>{fa?'خروج':'Sign out'}</button></div></div>{error&&<div className="admin-error">{error}</div>}{notice&&<p className="admin-success">{notice}</p>}
 <div className="report-cards">{[[fa?'کل مدارس':'Tenants',overview?.tenantCount??'—'],[fa?'اشتراک فعال':'Active subscriptions',overview?.activeSubscriptions??'—'],[fa?'دوره آزمایشی':'Trials',overview?.trialSubscriptions??'—'],[fa?'در انتظار پرداخت':'Pending payments',overview?.pendingSubscriptions??'—']].map(([label,value])=><article className="report-card" key={label}><small>{label}</small><h2>{value}</h2></article>)}</div>
 <section className="report-card"><h3>{fa?'صورتحساب‌های در انتظار تطبیق':'Invoices awaiting reconciliation'}</h3><div className="table-wrap"><table><thead><tr><th>{fa?'مدرسه':'Tenant ID'}</th><th>{fa?'شماره صورتحساب':'Invoice'}</th><th>{fa?'مبلغ':'Amount'}</th><th>{fa?'عملیات':'Action'}</th></tr></thead><tbody>{pendingInvoices.map(invoice=><tr key={invoice.id}><td>{invoice.tenantId}</td><td>{invoice.invoiceNumber}</td><td>{invoice.total} {invoice.currency}</td><td><button className="user-status-button" onClick={()=>confirmInvoice(invoice)}>{fa?'تطبیق پرداخت':'Reconcile payment'}</button></td></tr>)}</tbody></table>{!pendingInvoices.length&&<p>{fa?'صورتحساب معوقی وجود ندارد.':'No pending invoices.'}</p>}</div></section>
 <section className="report-card"><h3>{fa?'ایجاد مدرسه جدید':'Create a school tenant'}</h3><form onSubmit={create}><label>{fa?'نام مدرسه':'School name'}<input required value={form.name} onChange={e=>setForm({...form,name:e.target.value})}/></label><label>{fa?'شناسه فضای کاری':'Workspace slug'}<input required pattern="[a-zA-Z0-9-]{3,80}" value={form.slug} onChange={e=>setForm({...form,slug:e.target.value})}/></label><label>{fa?'نام مدیر مدرسه':'School admin name'}<input required value={form.adminFullName} onChange={e=>setForm({...form,adminFullName:e.target.value})}/></label><label>{fa?'ایمیل مدیر':'Admin email'}<input required type="email" value={form.adminEmail} onChange={e=>setForm({...form,adminEmail:e.target.value})}/></label><label>{fa?'گذرواژه مدیر (حداقل ۱۲ نویسه)':'Admin password (12+ characters)'}<input required type="password" minLength={12} value={form.adminPassword} onChange={e=>setForm({...form,adminPassword:e.target.value})}/></label><label>{fa?'زبان پیش‌فرض':'Default language'}<select value={form.defaultLanguage} onChange={e=>setForm({...form,defaultLanguage:e.target.value})}><option value="fa">فارسی</option><option value="en">English</option></select></label><label>{fa?'منطقه زمانی':'Time zone'}<input required value={form.timeZone} onChange={e=>setForm({...form,timeZone:e.target.value})}/></label><label>{fa?'واحد پول':'Currency'}<input required maxLength={3} value={form.currency} onChange={e=>setForm({...form,currency:e.target.value.toUpperCase()})}/></label><button className="admin-primary">{fa?'ایجاد مدرسه':'Create tenant'}</button></form></section><h3>{fa?'مدارس ثبت‌شده':'Registered schools'} · {items.length}</h3><div className="table-wrap"><table><thead><tr><th>{fa?'نام مدرسه':'School'}</th><th>Slug</th><th>{fa?'وضعیت':'Status'}</th><th>{fa?'زبان':'Language'}</th><th>{fa?'منطقه زمانی':'Time zone'}</th><th>{fa?'واحد پول':'Currency'}</th><th>{fa?'عملیات':'Actions'}</th></tr></thead><tbody>{items.map(x=><tr key={x.id}><td>{x.name}</td><td>{x.slug}</td><td>{x.status}</td><td>{x.defaultLanguage}</td><td>{x.timeZone}</td><td>{x.currency}</td><td><button className="user-status-button" onClick={()=>toggleTenant(x)}>{x.status==='Active'?(fa?'تعلیق':'Suspend'):(fa?'فعال‌سازی':'Activate')}</button></td></tr>)}</tbody></table></div></section></main>;
}


function AccessControlPage({language}) {
  const fa=language==='fa';
  const [roles,setRoles]=useState([]); const [permissions,setPermissions]=useState([]); const [selected,setSelected]=useState(null);
  const [name,setName]=useState(''); const [code,setCode]=useState(''); const [description,setDescription]=useState('');
  const [userId,setUserId]=useState(''); const [branchId,setBranchId]=useState(''); const [assignmentRole,setAssignmentRole]=useState('');
  const [message,setMessage]=useState(''); const [error,setError]=useState(''); const [busy,setBusy]=useState(false); const [assignments,setAssignments]=useState([]);
  async function load(){setBusy(true);setError('');try{const [r,p]=await Promise.all([apiRequest('/access-control/roles'),apiRequest('/access-control/permissions')]);setRoles(r);setPermissions(p);if(selected){const next=r.find(x=>x.id===selected.id);setSelected(next||r[0]||null);}else setSelected(r[0]||null);}catch(e){setError(e.message);}finally{setBusy(false);}}
  useEffect(()=>{load();},[]);
  async function createRole(e){e.preventDefault();setError('');setMessage('');try{await apiRequest('/access-control/roles',{method:'POST',body:JSON.stringify({name,code,description})});setName('');setCode('');setDescription('');setMessage(fa?'نقش جدید ایجاد شد.':'Role created.');await load();}catch(e){setError(e.message);}}
  async function togglePermission(id,checked){if(!selected)return;const ids=new Set(selected.permissionIds||[]);checked?ids.add(id):ids.delete(id);const next=[...ids];setSelected({...selected,permissionIds:next});try{await apiRequest(`/access-control/roles/${selected.id}/permissions`,{method:'PUT',body:JSON.stringify({permissionIds:next})});setMessage(fa?'مجوزهای نقش ذخیره شد.':'Role permissions saved.');}catch(e){setError(e.message);await load();}}
  async function loadAssignments(){if(!userId)return;setError('');try{setAssignments(await apiRequest(`/access-control/users/${Number(userId)}/assignments`));}catch(e){setError(e.message);}}
  async function revokeAssignment(id){try{await apiRequest(`/access-control/assignments/${id}`,{method:'DELETE'});await loadAssignments();setMessage(fa?'تخصیص نقش لغو شد.':'Role assignment revoked.');}catch(e){setError(e.message);}}
  async function toggleRole(role){try{await apiRequest(`/access-control/roles/${role.id}`,{method:'PUT',body:JSON.stringify({name:role.name,code:role.code,description:role.description,isActive:!role.isActive})});await load();}catch(e){setError(e.message);}}
  async function assign(e){e.preventDefault();setError('');setMessage('');try{await apiRequest(`/access-control/users/${Number(userId)}/assignments`,{method:'POST',body:JSON.stringify({roleId:Number(assignmentRole),branchId:branchId?Number(branchId):null})});setMessage(fa?'نقش به کاربر تخصیص یافت.':'Role assigned to user.');await loadAssignments();}catch(e){setError(e.message);}}
  const groups=permissions.reduce((acc,p)=>{(acc[p.module]??=[]).push(p);return acc;},{});
  return <main className="admin-shell" dir={fa?'rtl':'ltr'}><section className="admin-panel access-control-page"><div className="panel-heading"><div><h2>{fa?'مدیریت نقش‌ها و سطح دسترسی':'Roles & permission management'}</h2><p>{fa?'ساخت نقش اختصاصی، تعیین مجوز ماژول‌ها و تخصیص نقش به کاربران':'Create custom roles, configure module permissions and assign roles to users'}</p></div><a className="report-card" href="/admin">{fa?'بازگشت':'Back'}</a></div>{error&&<div className="admin-error">{error}</div>}{message&&<div className="admin-notice">{message}</div>}
    <div className="access-layout"><div className="access-sidebar"><h3>{fa?'نقش‌های موجود':'Existing roles'}</h3>{roles.map(role=><button key={role.id} className={selected?.id===role.id?'access-role active':'access-role'} onClick={()=>setSelected(role)}><b>{role.name}</b><small>{role.code} · {(role.permissionIds||[]).length} {fa?'مجوز':'permissions'}</small></button>)}{!roles.length&&!busy&&<p>{fa?'هنوز نقشی ایجاد نشده است.':'No roles created yet.'}</p>}</div>
    <div className="access-main">{selected&&<><div className="panel-heading"><div><h3>{selected.name}</h3><p>{selected.description||selected.code}</p></div><button type="button" className="user-status-button" disabled={selected.isSystem} onClick={()=>toggleRole(selected)}>{selected.isActive?(fa?'غیرفعال‌سازی نقش':'Disable role'):(fa?'فعال‌سازی نقش':'Enable role')}</button></div>{Object.entries(groups).map(([module,items])=><section className="permission-group" key={module}><h4>{module}</h4><div className="permission-grid">{items.map(item=><label key={item.id}><input type="checkbox" checked={(selected.permissionIds||[]).includes(item.id)} disabled={selected.isSystem} onChange={e=>togglePermission(item.id,e.target.checked)}/><span>{fa?item.nameFa:item.nameEn}</span><small>{item.code}</small></label>)}</div></section>)}</>}</div></div>
    <div className="access-bottom-grid"><form className="student-form" onSubmit={createRole}><h3>{fa?'ایجاد نقش جدید':'Create a role'}</h3><label>{fa?'نام نقش':'Role name'}<input required maxLength={120} value={name} onChange={e=>setName(e.target.value)}/></label><label>{fa?'کد یکتا':'Unique code'}<input required pattern="[a-z0-9-]{3,60}" value={code} onChange={e=>setCode(e.target.value)}/></label><label>{fa?'توضیحات':'Description'}<input value={description} onChange={e=>setDescription(e.target.value)}/></label><button className="admin-primary">{fa?'ایجاد نقش':'Create role'}</button></form>
    <form className="student-form" onSubmit={assign}><h3>{fa?'تخصیص نقش به کاربر':'Assign a role to a user'}</h3><label>{fa?'شناسه کاربر':'User ID'}<input type="number" min="1" required value={userId} onChange={e=>{setUserId(e.target.value);setAssignments([]);}}/></label><button type="button" className="user-status-button" onClick={loadAssignments}>{fa?'نمایش نقش‌های کاربر':'Load user assignments'}</button><label>{fa?'نقش':'Role'}<select required value={assignmentRole} onChange={e=>setAssignmentRole(e.target.value)}><option value="">{fa?'انتخاب نقش':'Select role'}</option>{roles.filter(x=>x.isActive).map(x=><option key={x.id} value={x.id}>{x.name}</option>)}</select></label><label>{fa?'شناسه شعبه (اختیاری)':'Branch ID (optional)'}<input type="number" min="1" value={branchId} onChange={e=>setBranchId(e.target.value)}/></label><button className="admin-primary">{fa?'تخصیص نقش':'Assign role'}</button></form></div>{assignments.length>0&&<div className="table-wrap"><h3>{fa?'نقش‌های تخصیص‌یافته':'Assigned roles'}</h3><table><thead><tr><th>{fa?'نقش':'Role'}</th><th>{fa?'شعبه':'Branch'}</th><th>{fa?'انقضا':'Expiry'}</th><th>{fa?'عملیات':'Action'}</th></tr></thead><tbody>{assignments.map(a=><tr key={a.id}><td>{a.roleName}</td><td>{a.branchId??(fa?'همه شعب':'All branches')}</td><td>{a.expiresAtUtc?new Date(a.expiresAtUtc).toLocaleString():(fa?'بدون انقضا':'Never')}</td><td><button className="user-status-button" onClick={()=>revokeAssignment(a.id)}>{fa?'لغو':'Revoke'}</button></td></tr>)}</tbody></table></div>}
    <p className="access-footnote">{fa?'مدیر مدرسه و مدیر پلتفرم همچنان دسترسی مدیریتی کامل دارند. نقش‌های تخصیص‌یافته برای کاربران دیگر، در API و بر اساس شعبه و تاریخ انقضا ارزیابی می‌شوند.':'School and platform administrators retain administrative access. Assigned roles for other users are evaluated by the API, branch scope and expiry.'}</p></section></main>;
}


function PlatformFinancePage({language,onBack}) {
  const fa=language==='fa';
  const [overview,setOverview]=useState(null),[invoices,setInvoices]=useState([]),[refunds,setRefunds]=useState([]),[disputes,setDisputes]=useState([]);
  const [error,setError]=useState(''),[busy,setBusy]=useState(false);
  async function load(){setBusy(true);setError('');try{const [o,i,r,d]=await Promise.all([apiRequest('/saas/platform/finance/overview'),apiRequest('/saas/platform/finance/invoices?take=100'),apiRequest('/saas/platform/finance/refunds'),apiRequest('/saas/platform/finance/disputes')]);setOverview(o);setInvoices(i);setRefunds(r);setDisputes(d);}catch(e){setError(e.message);}finally{setBusy(false);}}
  useEffect(()=>{load();},[]);
  async function resolveRefund(item,status){let providerRefundId=null;if(status==='Completed'){providerRefundId=window.prompt(fa?'شناسه بازپرداخت ثبت‌شده در درگاه':'Processor refund ID');if(!providerRefundId)return;}const note=window.prompt(fa?'توضیح تصمیم':'Resolution note','');try{await apiRequest(`/saas/platform/finance/refunds/${item.id}/resolve`,{method:'PATCH',body:JSON.stringify({status,providerRefundId,note})});await load();}catch(e){setError(e.message);}}
  const money=(rows)=>Array.isArray(rows)?rows.map(x=>`${Number(x.amount??x.mrr??x.arr??0).toLocaleString()} ${x.currency}`).join(' · ')||'—':'—';
  return <main className="admin-shell" dir={fa?'rtl':'ltr'}><section className="admin-panel"><div className="panel-heading"><div><h2>{fa?'مرکز مالی پلتفرم':'Platform finance center'}</h2><p>{fa?'تحلیل درآمد، فاکتورها، بازپرداخت‌ها و اختلاف پرداخت':'Revenue analytics, invoices, refunds and disputes'}</p></div><div><button onClick={onBack}>{fa?'بازگشت':'Back'}</button> <button onClick={load} disabled={busy}>{fa?'به‌روزرسانی':'Refresh'}</button></div></div>{error&&<div className="admin-error">{error}</div>}
    <div className="report-cards">{[[fa?'اشتراک فعال':'Active subscriptions',overview?.activeSubscriptions??'—'],[fa?'MRR به تفکیک ارز':'MRR by currency',money(overview?.mrrByCurrency)], [fa?'ARR به تفکیک ارز':'ARR by currency',money(overview?.mrrByCurrency?.map(x=>({currency:x.currency,amount:x.arr})))],[fa?'نرخ ریزش ۳۰ روزه':'30-day churn',`${overview?.churnRateLast30DaysPercent??'—'}%`],[fa?'بازپرداخت معوق':'Pending refunds',overview?.pendingRefunds??'—'],[fa?'اختلاف باز':'Open disputes',overview?.openDisputes??'—']].map(([label,value])=><article className="report-card" key={label}><small>{label}</small><h3>{value}</h3></article>)}</div>
    <section className="report-card"><h3>{fa?'فاکتورهای اشتراک':'Subscription invoices'}</h3><div className="table-wrap"><table><thead><tr><th>ID</th><th>Tenant</th><th>{fa?'شماره فاکتور':'Invoice'}</th><th>{fa?'خالص':'Subtotal'}</th><th>{fa?'مالیات':'Tax'}</th><th>{fa?'مبلغ کل':'Total'}</th><th>{fa?'ارز':'Currency'}</th><th>{fa?'وضعیت':'Status'}</th></tr></thead><tbody>{invoices.map(x=><tr key={x.id}><td>{x.id}</td><td>{x.tenantId}</td><td>{x.invoiceNumber}</td><td>{x.subtotal}</td><td>{x.taxAmount}</td><td>{x.total}</td><td>{x.currency}</td><td>{x.status}</td></tr>)}</tbody></table></div></section>
    <section className="report-card"><h3>{fa?'درخواست‌های بازپرداخت':'Refund requests'}</h3><div className="table-wrap"><table><thead><tr><th>ID</th><th>Tenant</th><th>{fa?'فاکتور':'Invoice'}</th><th>{fa?'مبلغ':'Amount'}</th><th>{fa?'دلیل':'Reason'}</th><th>{fa?'وضعیت':'Status'}</th><th>{fa?'عملیات':'Actions'}</th></tr></thead><tbody>{refunds.map(x=><tr key={x.id}><td>{x.id}</td><td>{x.tenantId}</td><td>{x.invoiceId}</td><td>{x.amount} {x.currency}</td><td>{x.reason}</td><td>{x.status}</td><td>{['Requested','Approved'].includes(x.status)&&<><button onClick={()=>resolveRefund(x,'Approved')}>{fa?'تأیید':'Approve'}</button> <button onClick={()=>resolveRefund(x,'Rejected')}>{fa?'رد':'Reject'}</button> <button onClick={()=>resolveRefund(x,'Completed')}>{fa?'ثبت انجام':'Mark completed'}</button></>}</td></tr>)}</tbody></table>{!refunds.length&&<p>{fa?'درخواستی وجود ندارد.':'No refund requests.'}</p>}</div></section>
    <section className="report-card"><h3>{fa?'اختلاف‌های پرداخت':'Payment disputes'}</h3><div className="table-wrap"><table><thead><tr><th>ID</th><th>Tenant</th><th>{fa?'شناسه درگاه':'Provider ID'}</th><th>{fa?'مبلغ':'Amount'}</th><th>{fa?'مهلت ارائه مدرک':'Evidence due'}</th><th>{fa?'وضعیت':'Status'}</th></tr></thead><tbody>{disputes.map(x=><tr key={x.id}><td>{x.id}</td><td>{x.tenantId}</td><td>{x.providerDisputeId}</td><td>{x.amount} {x.currency}</td><td>{x.evidenceDueAtUtc?new Date(x.evidenceDueAtUtc).toLocaleString(): '—'}</td><td>{x.status}</td></tr>)}</tbody></table>{!disputes.length&&<p>{fa?'اختلافی ثبت نشده است.':'No disputes registered.'}</p>}</div></section>
    <p className="admin-muted">{fa?'MRR و ARR به تفکیک ارز نمایش داده می‌شوند؛ این شاخص‌ها گزارش مدیریتی هستند و جایگزین دفاتر قانونی یا گزارش مالیاتی نیستند. تکمیل بازپرداخت در این صفحه فقط پس از انجام عملیات در درگاه و ثبت شناسه بازپرداخت مجاز است.':'MRR and ARR are separated by currency. These are management metrics, not statutory accounts or tax filings. Mark a refund completed only after the processor has executed it and supplied a refund reference.'}</p>
  </section></main>;
}
