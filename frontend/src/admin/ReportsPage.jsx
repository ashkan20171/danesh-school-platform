import { useEffect, useState } from 'react';
import { StimulsoftViewer } from 'stimulsoft-viewer-react';
import { apiRequest } from '../services/api';
import './reports.css';

const titles = {
  students: 'گزارش فهرست دانش‌آموزان',
  attendance: 'گزارش حضور و غیاب',
  grades: 'گزارش نمرات تحصیلی',
  enrollments: 'گزارش ثبت‌نام کلاس‌ها',
  'exam-results': 'گزارش نتایج آزمون‌ها',
  'analytics-academic': 'تحلیل عملکرد تحصیلی',
  'analytics-attendance': 'تحلیل روند حضور و غیاب',
  'analytics-finance': 'تحلیل مالی مدرسه',
  'analytics-staff': 'تحلیل ظرفیت آموزشی',
  fees: 'گزارش شهریه و دریافت‌ها'
};

export default function ReportsPage({ reportKey, onBack }) {
  const [session,setSession] = useState('');
  const [error,setError] = useState('');
  const [loading,setLoading] = useState(true);
  useEffect(() => {
    let alive = true;
    apiRequest('/reports/session', { method:'POST' })
      .then(result => { if (alive) setSession(result.token); })
      .catch(e => { if (alive) setError(e.message || 'امکان آماده‌سازی گزارش وجود ندارد.'); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [reportKey]);
  const apiBase = import.meta.env.VITE_API_BASE_URL || 'https://localhost:7001/api';
  const requestUrl = session ? `${apiBase}/reports/${encodeURIComponent(reportKey)}/{action}?session=${encodeURIComponent(session)}` : '';
  return <section className="reports-page" dir="rtl">
    <header className="reports-toolbar">
      <button onClick={onBack}>← بازگشت به داشبورد</button>
      <div><h1>{titles[reportKey] || 'گزارش آموزشی'}</h1><p>گزارش‌ساز Stimulsoft · مشاهده، چاپ و خروجی PDF / Excel</p></div>
    </header>
    {loading && <div className="reports-state">در حال آماده‌سازی گزارش…</div>}
    {error && <div className="reports-error" role="alert">{error}</div>}
    {session && <div className="stimulsoft-frame" dir="ltr"><StimulsoftViewer requestUrl={requestUrl} action="InitViewer" height="calc(100vh - 190px)" /></div>}
  </section>;
}
