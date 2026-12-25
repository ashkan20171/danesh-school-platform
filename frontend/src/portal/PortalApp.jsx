import { useEffect, useState } from 'react';
import { apiRequest, clearSession, getSessionUser } from '../services/api';
import './portal.css';
import ReportsPage from '../admin/ReportsPage.jsx';
import ExamsPage from '../admin/ExamsPage.jsx';
import CommunicationsPage from '../communications/CommunicationsPage.jsx';
import CalendarPage from '../calendar/CalendarPage.jsx';
import HrPage from '../admin/HrPage.jsx';
import AiAssistantPage from '../ai/AiAssistantPage.jsx';
import LearningTutorPage from '../ai/LearningTutorPage.jsx';

export default function PortalApp() {
  const user = getSessionUser();
  const [profile,setProfile] = useState(null);
  const [students,setStudents] = useState([]);
  const [classes,setClasses] = useState([]);
  const [selected,setSelected] = useState('');
  const [grades,setGrades] = useState([]);
  const [attendance,setAttendance] = useState([]);
  const [invoices,setInvoices] = useState([]);
  const [transport,setTransport] = useState({assignments:[],trips:[]});
  const [error,setError] = useState('');
  const [loading,setLoading] = useState(true);
  const role = user?.role || '';
  const isFa = (profile?.language || 'fa') === 'fa';
  const reportKey = window.location.pathname.split('/portal/reports/')[1]?.split('/')[0];
  const isExamsPage = window.location.pathname === '/portal/exams';
  const isCommunicationsPage = window.location.pathname === '/portal/communications';
  const isCalendarPage = window.location.pathname === '/portal/calendar';
  const isHrPage = window.location.pathname === '/portal/hr';
  const isAiPage = window.location.pathname === '/portal/assistant';
  const isLearningPage = window.location.pathname === '/portal/learning';

  useEffect(() => {
    let alive = true;
    async function load() {
      try {
        const p = await apiRequest('/portal/profile');
        if (!alive) return;
        setProfile(p);
        if (role === 'Parent') {
          const list = await apiRequest('/portal/my-students');
          if (!alive) return;
          setStudents(list);
          if (list.length) setSelected(String(list[0].id));
        } else if (role === 'Student') {
          const student = await apiRequest('/portal/my-student');
          if (!alive) return;
          setStudents([student]);
          setSelected(String(student.id));
        } else if (role === 'Teacher') {
          setClasses(await apiRequest('/portal/my-classes'));
        }
      } catch(e) { if (alive) setError(e.message); }
      finally { if (alive) setLoading(false); }
    }
    if (user) load(); else setLoading(false);
    return () => { alive = false; };
  }, []);

  useEffect(() => {
    if (!selected) return;
    let alive = true;
    Promise.all([
      apiRequest(`/portal/students/${selected}/grades`),
      apiRequest(`/portal/students/${selected}/attendance`)
    ]).then(([g,a]) => { if (alive) { setGrades(g); setAttendance(a); } })
      .catch(e => { if (alive) setError(e.message); });
    return () => { alive = false; };
  }, [selected]);

  useEffect(() => {
    if (!['Parent','Student'].includes(role)) return;
    apiRequest('/billing/invoices').then(setInvoices).catch(e=>setError(e.message));
    apiRequest('/transport/my').then(setTransport).catch(e=>setError(e.message));
  }, [role]);

  if (reportKey) return <ReportsPage reportKey={reportKey} onBack={()=>{window.location.href='/portal';}} />;
  if (!user) return <main className="portal-shell"><section className="portal-card"><h1>برای ورود به پنل، ابتدا وارد حساب کاربری شوید.</h1><a href="/admin">ورود</a></section></main>;
  if (isCommunicationsPage) return <CommunicationsPage language={isFa?'fa':'en'} audience="portal" />;
  if (isCalendarPage) return <CalendarPage language={isFa?'fa':'en'} canManage={role==='Teacher'} />;
  if (isHrPage) return ['Teacher','Staff'].includes(role) ? <HrPage language={isFa?'fa':'en'} selfService /> : <main className="portal-shell"><section className="portal-card">Access denied.</section></main>;
  if (isAiPage) return <AiAssistantPage language={isFa?'fa':'en'} />;
  if (isLearningPage) return ['Student','Parent'].includes(role) ? <LearningTutorPage language={isFa?'fa':'en'} mode="learner" studentId={role==='Parent' && selected ? Number(selected) : undefined} isParent={role==='Parent'} /> : <main className="portal-shell"><section className="portal-card">Access denied.</section></main>;
  if (isExamsPage) return role==='Teacher' ? <ExamsPage mode="manage" /> : role==='Student' ? <ExamsPage mode="portal" /> : <main className="portal-shell"><section className="portal-card"><h2>دسترسی آزمون‌ها برای این نقش فعال نیست.</h2><a href="/portal">بازگشت</a></section></main>;
  const activeStudent = students.find(x => String(x.id) === selected);
  const title = role === 'Parent' ? 'پنل والدین' : role === 'Student' ? 'پنل دانش‌آموز' : role === 'Teacher' ? 'پنل معلم' : 'پنل مدرسه';
  return <main className="portal-shell" dir="rtl">
    <header className="portal-header"><div className="portal-brand"><span>✳</span><div><b>مدرسه دانش</b><small>{title}</small></div></div><div className="portal-user"><a href="/portal/communications" className="portal-comm-link">🔔 ارتباطات</a><a href="/portal/calendar" className="portal-comm-link">📅 تقویم</a><a href="/portal/assistant" className="portal-comm-link">✧ {isFa?'دستیار هوشمند':'AI assistant'}</a>{['Student','Parent'].includes(role)&&<a href="/portal/learning" className="portal-comm-link">📘 {isFa?'معلم خصوصی هوشمند':'AI tutor'}</a>}<a href="/admin/security" className="portal-comm-link">⌑ {isFa?'امنیت حساب':'Account security'}</a>{['Teacher','Staff'].includes(role)&&<a href="/portal/hr" className="portal-comm-link">👥 منابع انسانی</a>}{['Teacher','Staff'].includes(role)&&<a href="/admin/learning-studio" className="portal-comm-link">✎ {isFa?'استودیوی یادگیری':'Learning studio'}</a>}<span>{profile?.fullName || user.fullName}</span><button onClick={()=>{clearSession();window.location.href='/admin';}}>خروج</button></div></header>
    <section className="portal-welcome"><div><small>سامانه آموزشی دانش</small><h1>{title}، خوش آمدید {profile?.fullName || user.fullName}</h1><p>اطلاعات آموزشی و گزارش‌های مرتبط با حساب شما در این بخش نمایش داده می‌شود.</p></div><span className="portal-mark">✦</span></section>
    {error && <div className="portal-error" role="alert">{error}</div>}
    {loading ? <div className="portal-card">در حال بارگذاری…</div> : <>
      {role === 'Teacher' && <section className="portal-card"><h2>کلاس‌های من</h2><div className="portal-grid">{classes.map(c=><article className="portal-mini" key={c.id}><b>{c.name}</b><span>{c.gradeLevel}</span><small>{c.enrolled} دانش‌آموز از ظرفیت {c.capacity}</small></article>)}</div>{!classes.length&&<p>کلاسی به حساب شما تخصیص داده نشده است.</p>}</section>}
      {(role === 'Parent' || role === 'Student') && <section className="portal-card"><h2>{isFa?'یادگیری شخصی‌سازی‌شده':'Personalized learning'}</h2><p>{isFa?'با معلم خصوصی هوشمند، مفاهیم درسی را تمرین کن و برای یادگیری خود برنامه بگیر.':'Practice school topics and get a learning plan with your AI tutor.'}</p><a href="/portal/learning">{isFa?'ورود به معلم خصوصی هوشمند ←':'Open AI personal tutor →'}</a></section>}
      {(role === 'Parent' || role === 'Student') && <section className="portal-card">
        <div className="portal-section-heading"><div><h2>{role==='Parent'?'پرونده فرزند':'پرونده تحصیلی من'}</h2><p>نمرات و حضور و غیاب بر اساس ارتباط ثبت‌شده با حساب کاربری</p></div>
        {role==='Parent'&&<select value={selected} onChange={e=>setSelected(e.target.value)}>{students.map(s=><option key={s.id} value={s.id}>{s.firstName} {s.lastName}</option>)}</select>}
        </div>
        {activeStudent&&<div className="portal-student-summary"><b>{activeStudent.firstName} {activeStudent.lastName}</b><span>شماره دانش‌آموزی: {activeStudent.studentNumber}</span><span>پایه: {activeStudent.gradeLevel}</span></div>}
        <div className="portal-grid">
          <article className="portal-mini"><h3>نمرات</h3>{grades.length?grades.map(g=><p key={g.id}>{g.course}: <b>{g.score} / {g.maximumScore}</b> <small>{g.term}</small></p>):<p>هنوز نمره‌ای ثبت نشده است.</p>}</article>
          <article className="portal-mini"><h3>حضور و غیاب</h3>{attendance.length?attendance.slice(0,20).map(a=><p key={a.id}>{a.attendanceDate} · {a.className} · <b>{a.status}</b></p>):<p>هنوز سابقه‌ای ثبت نشده است.</p>}</article>
        </div>
      </section>}
      {(role === 'Parent' || role === 'Student') && <section className="portal-card"><h2>{isFa?'سرویس مدرسه':'School transport'}</h2><div className="portal-grid">{transport.assignments.filter(a=>!selected||String(a.studentId)===selected).map(a=><article className="portal-mini" key={a.id}><b>{a.student} · {a.route}</b><span>{isFa?'ایستگاه':'Stop'}: {a.stop}</span><span>{isFa?'ساعت حرکت':'Pickup time'}: {a.pickupTime}</span><span>{isFa?'راننده':'Driver'}: {a.driverName} · {a.driverPhone}</span><span>{isFa?'خودرو':'Vehicle'}: {a.vehicle} · {a.plate}</span><small>{a.direction==='Both'?(isFa?'رفت و برگشت':'Both'):a.direction==='Pickup'?(isFa?'رفت':'Pickup'):(isFa?'برگشت':'Drop-off')}</small></article>)}</div>{!transport.assignments.filter(a=>!selected||String(a.studentId)===selected).length&&<p>{isFa?'برای این پرونده سرویس فعالی ثبت نشده است.':'No active transport assignment is registered for this student.'}</p>}<h3>{isFa?'وضعیت سفرهای اخیر':'Recent trip status'}</h3>{transport.trips.map((t,i)=><p key={`${t.route}-${t.tripDate}-${t.direction}-${i}`}>{t.tripDate} · {t.route} · {t.direction} · <b>{({Planned:isFa?'برنامه‌ریزی‌شده':'Planned',InProgress:isFa?'در حال انجام':'In progress',Completed:isFa?'تکمیل‌شده':'Completed',Cancelled:isFa?'لغوشده':'Cancelled'})[t.status]||t.status}</b></p>)}</section>}
      {(role === 'Parent' || role === 'Student') && <section className="portal-card"><h2>شهریه و صورتحساب‌ها</h2><div className="portal-grid">{invoices.filter(i=>!selected||String(i.studentId)===selected).map(i=><article className="portal-mini" key={i.id}><b>{i.invoiceNumber}</b><span>سررسید: {i.dueDate}</span><p>مبلغ: {i.total} {i.currency}</p><p>پرداخت‌شده: {i.paid} · مانده: <b>{i.balance}</b></p><small>{({Issued:'صادرشده',PartiallyPaid:'پرداخت بخشی',Paid:'تسویه‌شده',Overdue:'معوق',Cancelled:'لغوشده'})[i.status]||i.status}</small></article>)}</div>{!invoices.filter(i=>!selected||String(i.studentId)===selected).length&&<p>صورتحسابی برای این پرونده ثبت نشده است.</p>}</section>}
    </>}
    {(role==='Teacher'||role==='Student')&&<section className="portal-card"><h2>{role==='Teacher'?'مدیریت آزمون‌های کلاس‌ها':'آزمون‌های آنلاین من'}</h2><a href="/portal/exams">{role==='Teacher'?'ورود به مرکز طراحی و ارزیابی آزمون‌ها':'مشاهده و شرکت در آزمون‌های فعال'}</a></section>}
    <section className="portal-card">
      <h2>گزارش‌های آموزشی من</h2>
      <div className="portal-report-links">
        {[['students','فهرست دانش‌آموزان'],['attendance','حضور و غیاب'],['grades','نمرات و کارنامه'],['enrollments','ثبت‌نام کلاس‌ها'],['exam-results','نتایج آزمون‌ها'],['fees','گزارش شهریه'],['transport','گزارش سرویس مدارس']].map(([key,label])=><a key={key} href={`/portal/reports/${key}`}><span>▤</span>{label}</a>)}
      </div>
    </section>
    <footer className="portal-footer">Danesh School · دسترسی بر اساس نقش و ارتباط‌های ثبت‌شده</footer>
  </main>;
}
