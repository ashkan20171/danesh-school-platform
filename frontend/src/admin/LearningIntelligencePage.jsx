import { useEffect, useMemo, useState } from 'react';
import { apiRequest } from '../services/api';
import './learning-intelligence.css';

export default function LearningIntelligencePage({ language = 'fa' }) {
  const fa = language === 'fa';
  const [data, setData] = useState(null);
  const [filter, setFilter] = useState('All');
  const [query, setQuery] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  useEffect(() => {
    let active = true;
    apiRequest('/analytics/learning-intelligence')
      .then(result => { if (active) setData(result); })
      .catch(err => { if (active) setError(err.message || 'Could not load learning intelligence.'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);
  const students = useMemo(() => (data?.students || []).filter(s =>
    (filter === 'All' || s.riskLevel === filter) &&
    `${s.studentName} ${s.studentNumber} ${s.gradeLevel}`.toLowerCase().includes(query.toLowerCase())
  ), [data, filter, query]);
  const t = fa ? {
    title: 'هوشمندی یادگیری', subtitle: 'تحلیل شفاف عملکرد آموزشی و شناسایی نیازهای حمایتی', refresh: 'برای به‌روزرسانی صفحه را دوباره بارگذاری کنید',
    reviewed: 'دانش‌آموز بررسی‌شده', high: 'نیازمند بررسی فوری', moderate: 'نیازمند پایش', low: 'ریسک پایین', search: 'جست‌وجوی دانش‌آموز', all: 'همه',
    student: 'دانش‌آموز', grade: 'پایه', score: 'امتیاز غربالگری', average: 'میانگین نمره', absence: 'غیبت', evidence: 'شواهد قابل بررسی', action: 'پیشنهاد حمایتی',
    highLabel: 'زیاد', moderateLabel: 'متوسط', lowLabel: 'کم', noData: 'داده‌ای برای نمایش وجود ندارد.', capacity: 'ظرفیت کلاس‌ها', class: 'کلاس', enrolled: 'ثبت‌نام‌شده', available: 'ظرفیت خالی', utilization: 'درصد استفاده', trend: 'روند ثبت‌نام ماهانه',
    disclaimer: 'این خروجی یک ابزار غربالگری مبتنی بر قواعد شفاف است، نه مدل پیش‌بینی اعتبارسنجی‌شده یا تشخیص. تصمیم آموزشی، انضباطی، پذیرش یا محرومیت نباید به‌صورت خودکار بر اساس آن گرفته شود. شواهد باید توسط کارکنان واجد صلاحیت بررسی شوند.',
    noEvidence: 'شواهد کافی ثبت نشده است', insufficient: 'داده ناکافی', loading: 'در حال دریافت داده‌ها…'
  } : {
    title: 'Learning Intelligence', subtitle: 'Explainable academic monitoring and student support signals', refresh: 'Reload this page to refresh the analysis',
    reviewed: 'Students reviewed', high: 'Priority review', moderate: 'Monitor', low: 'Lower screening score', search: 'Search students', all: 'All',
    student: 'Student', grade: 'Grade', score: 'Screening score', average: 'Grade average', absence: 'Absence', evidence: 'Reviewable evidence', action: 'Suggested support',
    highLabel: 'High', moderateLabel: 'Moderate', lowLabel: 'Low', noData: 'No data to display.', capacity: 'Class capacity', class: 'Class', enrolled: 'Enrolled', available: 'Available seats', utilization: 'Utilization', trend: 'Monthly enrollment trend',
    disclaimer: 'This is a transparent rules-based screening aid, not a validated predictive model or diagnosis. Do not use it for automated grading, discipline, admission, exclusion, or other high-impact decisions. Qualified staff must review the evidence.',
    noEvidence: 'No sufficient evidence recorded', insufficient: 'Insufficient data', loading: 'Loading data…'
  };
  const label = level => level === 'High' ? t.highLabel : level === 'Moderate' ? t.moderateLabel : t.lowLabel;
  return <main className="learning-intelligence" dir={fa ? 'rtl' : 'ltr'}>
    <header className="li-header"><div><span className="li-eyebrow">DANESH SCHOOL · AI</span><h1>{t.title}</h1><p>{t.subtitle}</p></div><button onClick={() => window.location.reload()}>↻ {fa ? 'به‌روزرسانی' : 'Refresh'}</button></header>
    <div className="li-disclaimer" role="note">ⓘ {t.disclaimer}</div>
    {error && <div className="li-error" role="alert">{error}</div>}
    {loading && <p>{t.loading}</p>}
    {data && <>
      <section className="li-stats">
        <article><small>{t.reviewed}</small><strong>{data.summary.studentsReviewed}</strong></article>
        <article className="risk-high"><small>{t.high}</small><strong>{data.summary.high}</strong></article>
        <article className="risk-mid"><small>{t.moderate}</small><strong>{data.summary.moderate}</strong></article>
        <article className="risk-low"><small>{t.low}</small><strong>{data.summary.low}</strong></article>
      </section>
      <section className="li-panel">
        <div className="li-panel-head"><div><h2>{fa ? 'بررسی و حمایت آموزشی' : 'Academic review & support'}</h2><p>{fa ? 'امتیاز صرفاً برای اولویت‌بندی بررسی انسانی است.' : 'Scores only prioritize human review.'}</p></div>
          <div className="li-controls"><input value={query} onChange={e => setQuery(e.target.value)} placeholder={t.search}/><select value={filter} onChange={e => setFilter(e.target.value)}><option value="All">{t.all}</option><option value="High">{t.highLabel}</option><option value="Moderate">{t.moderateLabel}</option><option value="Low">{t.lowLabel}</option></select></div>
        </div>
        <div className="li-table-wrap"><table><thead><tr><th>{t.student}</th><th>{t.grade}</th><th>{t.score}</th><th>{t.average}</th><th>{t.absence}</th><th>{t.evidence}</th><th>{t.action}</th></tr></thead><tbody>
          {students.map(s => <tr key={s.studentId}><td><b>{s.studentName}</b><small>{s.studentNumber}</small></td><td>{s.gradeLevel}</td><td><span className={`li-risk ${s.riskLevel.toLowerCase()}`}>{s.riskScore}/100 · {label(s.riskLevel)}</span></td><td>{s.averageGradePercent == null ? '—' : `${s.averageGradePercent}%`}</td><td>{s.absenceRatePercent == null ? '—' : `${s.absenceRatePercent}%`}</td><td><ul>{s.evidence.map((e, i) => <li key={i}>{e}</li>)}</ul>{(s.averageGradePercent == null || s.attendanceRecords === 0) && <small className="li-muted">{t.insufficient}</small>}</td><td>{s.recommendedAction}</td></tr>)}
        </tbody></table>{students.length === 0 && <p className="li-empty">{t.noData}</p>}</div>
      </section>
      <section className="li-two-col">
        <article className="li-panel"><h2>{t.capacity}</h2><div className="li-capacity-list">{(data.classCapacity || []).map(c => <div className="li-capacity" key={c.id}><div><b>{c.name}</b><small>{t.enrolled}: {c.enrolled} · {t.available}: {c.availableSeats}</small></div><strong>{c.utilizationPercent}%</strong><div className="li-meter"><i style={{ width: `${Math.min(100, c.utilizationPercent)}%` }}/></div></div>)}</div></article>
        <article className="li-panel"><h2>{t.trend}</h2><div className="li-months">{(data.enrollmentTrend || []).map(m => <div key={m.period}><span>{m.period}</span><b>{m.count}</b></div>)}</div></article>
      </section>
    </>}
    <footer>{t.refresh}</footer>
  </main>;
}
