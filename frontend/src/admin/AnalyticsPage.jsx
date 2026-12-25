import { useEffect, useMemo, useState } from 'react';
import { apiRequest } from '../services/api';
import './analytics.css';

const labels = {
  fa: { title:'هوش تجاری و تحلیل مدرسه', subtitle:'نمایی یکپارچه از شاخص‌های آموزشی، حضور و غیاب و امور مالی', refresh:'به‌روزرسانی', students:'دانش‌آموزان فعال', teachers:'معلمان فعال', classes:'کلاس‌ها', employees:'کارکنان', grade:'میانگین نمرات (%)', attendance:'وضعیت حضور این ماه', academic:'عملکرد دروس', atRisk:'دانش‌آموزان نیازمند بررسی', insights:'دستیار تحلیلی مدرسه', finance:'وضعیت مالی به تفکیک ارز', teacher:'ظرفیت آموزشی معلمان', noData:'داده‌ای برای نمایش وجود ندارد.', reports:'گزارش‌های تحلیلی Stimulsoft', generated:'آخرین به‌روزرسانی', method:'تحلیل مبتنی بر قواعد شفاف', disclaimer:'این پیشنهادها ابزار پشتیبان تصمیم‌گیری هستند؛ پیش از هر اقدام، اطلاعات اصلی را بررسی کنید.' },
  en: { title:'School Intelligence & Analytics', subtitle:'A unified view of academic, attendance and financial indicators', refresh:'Refresh', students:'Active students', teachers:'Active teachers', classes:'Classes', employees:'Employees', grade:'Average grade (%)', attendance:'Attendance this month', academic:'Course performance', atRisk:'Students needing review', insights:'School analytics assistant', finance:'Finance by currency', teacher:'Teacher workload', noData:'No data available.', reports:'Stimulsoft analytics reports', generated:'Last updated', method:'Explainable rules-based analysis', disclaimer:'These suggestions support decisions; verify source records before taking action.' }
};
const pct = n => `${Number(n || 0).toFixed(1)}%`;

export default function AnalyticsPage({ language='fa' }) {
  const lang = language === 'en' ? 'en' : 'fa'; const t = labels[lang];
  const [data,setData] = useState(null); const [academic,setAcademic] = useState(null); const [attendance,setAttendance] = useState([]);
  const [finance,setFinance] = useState([]); const [teachers,setTeachers] = useState([]); const [assistant,setAssistant] = useState(null);
  const [loading,setLoading] = useState(true); const [error,setError] = useState('');
  async function load() {
    setLoading(true); setError('');
    try {
      const [o,a,at,te,ai] = await Promise.all([
        apiRequest('/analytics/overview'), apiRequest('/analytics/academic'), apiRequest('/analytics/attendance'),
        apiRequest('/analytics/teachers'), apiRequest('/analytics/assistant/insights')
      ]);
      setData(o); setAcademic(a); setAttendance(at); setFinance(o.financeByCurrency || []); setTeachers(te); setAssistant(ai);
    } catch(e) { setError(e.message || 'Analytics could not be loaded.'); }
    finally { setLoading(false); }
  }
  useEffect(()=>{ load(); },[]);
  const maxCourse = useMemo(()=>Math.max(100,...(academic?.coursePerformance || []).map(x=>Number(x.averagePercent))),[academic]);
  return <main className="analytics-page" dir={lang==='fa'?'rtl':'ltr'}>
    <header className="analytics-header"><div><span className="analytics-eyebrow">DANESH SCHOOL · INTELLIGENCE</span><h1>{t.title}</h1><p>{t.subtitle}</p></div><button onClick={load} disabled={loading}>↻ {t.refresh}</button></header>
    {error && <div className="analytics-error" role="alert">{error}</div>}
    <section className="analytics-kpis">
      {[[t.students,data?.students,'♙'],[t.teachers,data?.teachers,'♧'],[t.classes,data?.classes,'▤'],[t.employees,data?.employees,'♧'],[t.grade,pct(data?.gradeAveragePercent),'◈']].map(([label,value,icon])=><article className="analytics-kpi" key={label}><span>{icon}</span><small>{label}</small><strong>{loading?'…':(value ?? '—')}</strong></article>)}
    </section>
    <section className="analytics-grid">
      <article className="analytics-card"><div className="analytics-card-head"><div><h2>{t.academic}</h2><p>{lang==='fa'?'میانگین نمره نرمال‌شده نسبت به سقف هر ارزیابی':'Scores normalized to each assessment maximum'}</p></div></div>
        {(academic?.coursePerformance || []).length ? <div className="analytics-bars">{academic.coursePerformance.map(x=><div className="analytics-bar-row" key={x.course}><span title={x.course}>{x.course}</span><div className="analytics-track"><i style={{width:`${Math.min(100,Math.max(0,x.averagePercent))}%`}}/></div><b>{pct(x.averagePercent)}</b></div>)}</div> : <p className="analytics-empty">{t.noData}</p>}
      </article>
      <article className="analytics-card"><div className="analytics-card-head"><div><h2>{t.insights}</h2><p>{t.method}</p></div><span className="analytics-ai-mark">✦</span></div>
        <p className="analytics-disclaimer">{assistant?.disclaimer || t.disclaimer}</p>
        {(assistant?.insights || []).map((x,i)=><div className={`analytics-insight ${x.severity}`} key={`${x.category}-${i}`}><b>{x.title}</b><p>{x.detail}</p><small>{x.evidence}</small></div>)}
        {!assistant?.insights?.length && <p className="analytics-empty">{t.noData}</p>}
      </article>
      <article className="analytics-card"><h2>{t.attendance}</h2><p>{lang==='fa'?'۳۰ روز اخیر':'Last 30 days'}</p>
        <div className="attendance-summary">{(data?.attendanceThisMonth || []).map(x=><div key={x.status}><b>{x.count}</b><span>{x.status}</span></div>)}</div>
        <div className="analytics-bars">{attendance.slice(-14).map(x=><div className="analytics-bar-row compact" key={x.date}><span>{x.date.slice(5)}</span><div className="analytics-track"><i style={{width:`${Math.min(100,x.absenceRate)}%`}}/></div><b>{pct(x.absenceRate)}</b></div>)}</div>
      </article>
      <article className="analytics-card"><h2>{t.finance}</h2>{finance.length ? <div className="analytics-table-wrap"><table><thead><tr><th>{lang==='fa'?'ارز':'Currency'}</th><th>{lang==='fa'?'صورتحساب':'Invoiced'}</th><th>{lang==='fa'?'دریافتی':'Received'}</th><th>{lang==='fa'?'مانده':'Outstanding'}</th></tr></thead><tbody>{finance.map(x=><tr key={x.currency}><td>{x.currency}</td><td>{Number(x.invoiced).toLocaleString()}</td><td>{Number(x.received).toLocaleString()}</td><td>{Number(x.outstanding).toLocaleString()}</td></tr>)}</tbody></table></div>:<p className="analytics-empty">{t.noData}</p>}</article>
      <article className="analytics-card"><h2>{t.atRisk}</h2><p>{lang==='fa'?'میانگین کمتر از ۶۰٪؛ نیازمند بررسی انسانی':'Average below 60%; requires human review'}</p>
        {academic?.studentsNeedingReview?.length ? <div className="analytics-table-wrap"><table><thead><tr><th>{lang==='fa'?'دانش‌آموز':'Student'}</th><th>{lang==='fa'?'پایه':'Grade'}</th><th>{lang==='fa'?'میانگین':'Average'}</th></tr></thead><tbody>{academic.studentsNeedingReview.map(x=><tr key={x.studentId}><td>{x.studentName}</td><td>{x.gradeLevel}</td><td><span className="risk-score">{pct(x.averagePercent)}</span></td></tr>)}</tbody></table></div>:<p className="analytics-empty">{t.noData}</p>}
      </article>
      <article className="analytics-card"><h2>{t.teacher}</h2>{teachers.length ? <div className="analytics-table-wrap"><table><thead><tr><th>{lang==='fa'?'معلم':'Teacher'}</th><th>{lang==='fa'?'درس':'Subject'}</th><th>{lang==='fa'?'کلاس':'Classes'}</th><th>{lang==='fa'?'دانش‌آموز':'Students'}</th></tr></thead><tbody>{teachers.map((x,i)=><tr key={`${x.teacher}-${i}`}><td>{x.teacher}</td><td>{x.subject}</td><td>{x.classes}</td><td>{x.students}</td></tr>)}</tbody></table></div>:<p className="analytics-empty">{t.noData}</p>}</article>
    </section>
    <section className="analytics-card analytics-reports"><h2>{t.reports}</h2><div className="analytics-report-links"><a href="/admin/reports/analytics-academic">{lang==='fa'?'عملکرد تحصیلی':'Academic performance'} ↗</a><a href="/admin/reports/analytics-attendance">{lang==='fa'?'روند حضور و غیاب':'Attendance trends'} ↗</a><a href="/admin/reports/analytics-finance">{lang==='fa'?'تحلیل مالی':'Financial analysis'} ↗</a><a href="/admin/reports/analytics-staff">{lang==='fa'?'ظرفیت آموزشی':'Teacher workload'} ↗</a></div></section>
    <footer className="analytics-footer">{t.generated}: {data?.generatedAtUtc ? new Date(data.generatedAtUtc).toLocaleString(lang==='fa'?'fa-IR':'en-GB') : '—'} · {t.disclaimer}</footer>
  </main>;
}
