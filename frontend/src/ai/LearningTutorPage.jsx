import { useEffect, useState } from 'react';
import { apiRequest } from '../services/api';
import './learning-tutor.css';

export default function LearningTutorPage({ language = 'fa', mode = 'learner', studentId, isParent = false, isAdmin = false }) {
  const fa = language !== 'en';
  const teacher = mode === 'teacher';
  const [workspace,setWorkspace] = useState(null);
  const [children,setChildren] = useState([]);
  const [activeStudentId,setActiveStudentId] = useState(studentId ? String(studentId) : '');
  const [question,setQuestion] = useState('');
  const [messages,setMessages] = useState([]);
  const [busy,setBusy] = useState(false);
  const [error,setError] = useState('');
  const [notice,setNotice] = useState('');
  const [difficulty,setDifficulty] = useState('Foundational');
  const [exerciseTopic,setExerciseTopic] = useState('');
  const [exercise,setExercise] = useState(null);
  const [answers,setAnswers] = useState([]);
  const [queue,setQueue] = useState([]);
  const [review,setReview] = useState({});
  const [doc,setDoc] = useState({title:'',gradeLevel:'',content:'',language:fa?'fa':'en'});
  const [docs,setDocs] = useState([]);

  async function load() {
    setError('');
    try {
      if (teacher) {
        const [q,d] = await Promise.all([apiRequest('/learning/teacher/review-queue'),apiRequest('/learning/knowledge')]);
        setQueue(q); setDocs(d);
      } else setWorkspace(await apiRequest(`/learning/workspace${(activeStudentId || studentId) ? `?studentId=${activeStudentId || studentId}` : ''}`));
    } catch(e) { setError(e.message); }
  }
  useEffect(()=>{ load(); },[mode,activeStudentId]);
  useEffect(()=>{
    if(!isParent)return; let alive=true;
    apiRequest('/portal/my-students').then(list=>{if(!alive)return;setChildren(list);const initial=studentId&&list.some(x=>String(x.id)===String(studentId))?String(studentId):String(list[0]?.id||'');setActiveStudentId(initial);}).catch(e=>{if(alive)setError(e.message);});
    return()=>{alive=false;};
  },[isParent,studentId]);

  async function ask(e) {
    e.preventDefault(); if (!question.trim() || busy) return;
    const text = question.trim(); setQuestion(''); setMessages(m=>[...m,{role:'user',content:text}]); setBusy(true); setError('');
    try {
      const result = await apiRequest('/learning/tutor/chat',{method:'POST',body:JSON.stringify({question:text,studentId:Number(activeStudentId||studentId)||null,history:messages.slice(-6)})});
      setMessages(m=>[...m,{role:'assistant',content:result.answer,sources:result.sources||[],disclaimer:result.disclaimer}]);
    } catch(e) { setError(e.message); }
    finally { setBusy(false); }
  }
  async function makeExercise() {
    setBusy(true); setError('');
    try { const result=await apiRequest('/learning/exercises/generate',{method:'POST',body:JSON.stringify({studentId:Number(activeStudentId||studentId)||null,difficulty,language:fa?'fa':'en',topic:exerciseTopic.trim()||null})}); setExercise(result); setAnswers(result.questions.map(()=>'')); await load(); }
    catch(e){setError(e.message);} finally{setBusy(false);}
  }
  async function submitExercise(e) {
    e.preventDefault(); if (isParent) return; setBusy(true); setError('');
    try { await apiRequest(`/learning/exercises/${exercise.id}/submit`,{method:'POST',body:JSON.stringify({answers})}); setNotice(fa?'پاسخ‌ها برای بازبینی معلم ثبت شد.':'Your answers were submitted for teacher review.'); setExercise(null); await load(); }
    catch(e){setError(e.message);} finally{setBusy(false);}
  }
  async function createDoc(e) {
    e.preventDefault(); setBusy(true); setError('');
    try { await apiRequest('/learning/knowledge',{method:'POST',body:JSON.stringify(doc)}); setDoc({title:'',gradeLevel:'',content:'',language:fa?'fa':'en'}); await load(); setNotice(fa?'محتوا ثبت شد و پس از تأیید مدیر در دسترس دانش‌آموزان قرار می‌گیرد.':'Content saved; it will be available to learners after admin approval.'); }
    catch(e){setError(e.message);} finally{setBusy(false);}
  }
  async function approveKnowledge(id) {
    setBusy(true);setError('');try{await apiRequest(`/learning/knowledge/${id}/approve`,{method:'POST'});await load();setNotice(fa?'محتوا تأیید شد.':'Material approved.');}catch(e){setError(e.message);}finally{setBusy(false);}
  }
  async function reviewSubmission(id) {
    const item=review[id]||{}; if(!item.feedback?.trim()) return;
    setBusy(true); setError('');
    try { await apiRequest(`/learning/submissions/${id}/review`,{method:'POST',body:JSON.stringify({feedback:item.feedback,score:Number(item.score||0)})}); await load(); setNotice(fa?'بازبینی ثبت شد.':'Review saved.'); }
    catch(e){setError(e.message);} finally{setBusy(false);}
  }

  return <main className="learning-tutor-page" dir={fa?'rtl':'ltr'}>
    <header className="learning-hero"><div><span className="learning-eyebrow">{fa?'یادگیری شخصی‌سازی‌شده':'PERSONALIZED LEARNING'}</span><h1>{teacher?(fa?'استودیوی یادگیری و بازبینی':'Learning studio & review'):(fa?'معلم خصوصی هوشمند من':'My AI learning tutor')}</h1><p>{teacher?(fa?'محتوای آموزشی را مدیریت کنید و پاسخ تمرین‌ها را با قضاوت حرفه‌ای خود بازبینی کنید.':'Manage learning materials and review student work with your professional judgement.'):(fa?'سؤال بپرس، تمرین کن و قدم‌به‌قدم پیشرفت کن.':'Ask questions, practise, and make progress one step at a time.')}</p></div><span className="learning-hero-icon">✦</span></header>
    {error&&<div className="learning-alert error" role="alert">{error}</div>}{notice&&<div className="learning-alert" role="status">{notice}</div>}
    {teacher ? <>
      <section className="learning-panel"><div className="learning-panel-heading"><div><h2>{fa?'ثبت محتوای تأییدشده مدرسه':'School learning material'}</h2><p>{fa?'محتوا تا زمان تأیید مدیر برای دستیار دانش‌آموز استفاده نمی‌شود.':'Material is excluded from the tutor until approved by an administrator.'}</p></div></div>
        <form className="learning-doc-form" onSubmit={createDoc}><label>{fa?'عنوان':'Title'}<input required maxLength="200" value={doc.title} onChange={e=>setDoc({...doc,title:e.target.value})}/></label><label>{fa?'پایه تحصیلی (اختیاری)':'Grade level (optional)'}<input maxLength="40" value={doc.gradeLevel} onChange={e=>setDoc({...doc,gradeLevel:e.target.value})}/></label><label className="wide">{fa?'متن آموزشی':'Learning content'}<textarea required maxLength="12000" rows="5" value={doc.content} onChange={e=>setDoc({...doc,content:e.target.value})}/></label><button disabled={busy}>{fa?'ثبت محتوا':'Save material'}</button></form>
        <div className="learning-doc-list">{docs.map(d=><div key={d.id}><b>{d.title}</b><span>{d.gradeLevel||'—'}</span><em className={d.isApproved?'approved':'pending'}>{d.isApproved?(fa?'تأییدشده':'Approved'):(fa?'در انتظار تأیید':'Pending approval')}</em>{isAdmin&&!d.isApproved&&<button className="learning-secondary" disabled={busy} onClick={()=>approveKnowledge(d.id)}>{fa?'تأیید محتوا':'Approve'}</button>}</div>)}</div>
      </section>
      <section className="learning-panel"><div className="learning-panel-heading"><div><h2>{fa?'صف بازبینی تمرین‌ها':'Exercise review queue'}</h2><p>{fa?'نمره و بازخورد رسمی فقط توسط معلم ثبت می‌شود.':'Official score and feedback are assigned by the teacher.'}</p></div><button className="learning-secondary" onClick={load}>{fa?'بروزرسانی':'Refresh'}</button></div>
        {!queue.length&&<p className="learning-empty">{fa?'تمرینی برای بازبینی وجود ندارد.':'No submissions awaiting review.'}</p>}
        {queue.map(item=><article className="learning-review" key={item.id}><h3>{item.student} · {item.exerciseTitle}</h3><button className="learning-secondary" disabled={busy} onClick={async()=>{try{await apiRequest('/learning/plans/generate',{method:'POST',body:JSON.stringify({studentId:item.studentId})});setNotice(fa?'برنامه یادگیری ایجاد شد.':'Learning plan created.');}catch(e){setError(e.message);}}}>{fa?'ایجاد برنامه یادگیری برای دانش‌آموز':'Create student learning plan'}</button><details><summary>{fa?'مشاهده پرسش‌ها و پاسخ‌ها':'View questions and answers'}</summary><pre>{JSON.stringify({questions:JSON.parse(item.questions||'[]'),answers:JSON.parse(item.answers||'[]'),aiFormativeFeedback:item.aiFeedback||null},null,2)}</pre></details><label>{fa?'بازخورد معلم':'Teacher feedback'}<textarea rows="3" value={review[item.id]?.feedback||''} onChange={e=>setReview(r=>({...r,[item.id]:{...r[item.id],feedback:e.target.value}}))}/></label><label>{fa?'امتیاز (۰ تا ۱۰۰)':'Score (0–100)'}<input type="number" min="0" max="100" value={review[item.id]?.score??''} onChange={e=>setReview(r=>({...r,[item.id]:{...r[item.id],score:e.target.value}}))}/></label><button disabled={busy||!review[item.id]?.feedback?.trim()} onClick={()=>reviewSubmission(item.id)}>{fa?'ثبت بازبینی':'Save review'}</button></article>)}
      </section>
    </> : <>
      {isParent&&<section className="learning-panel learning-student-picker"><label>{fa?'انتخاب پرونده فرزند':'Select child profile'}<select value={activeStudentId} onChange={e=>{setActiveStudentId(e.target.value);setMessages([]);setExercise(null);setWorkspace(null);setNotice('');}}>{children.map(x=><option key={x.id} value={x.id}>{x.firstName} {x.lastName} · {x.gradeLevel}</option>)}</select></label></section>}
      <div className="learning-columns"><section className="learning-panel"><div className="learning-panel-heading"><div><h2>{fa?'گفت‌وگو با معلم خصوصی':'Chat with your tutor'}</h2><p>{fa?'پاسخ‌ها با محتوای تأییدشده مدرسه و سطح پایه تنظیم می‌شوند.':'Answers are tailored to your grade and approved school materials.'}</p></div><span className="learning-online">● {fa?'آماده':'Ready'}</span></div>
        <div className="learning-chat" aria-live="polite">{!messages.length&&<div className="learning-empty"><span>✦</span><b>{fa?'از کجا شروع کنیم؟':'Where shall we start?'}</b><p>{fa?'یک مفهوم دشوار را بپرس یا از من بخواه با مثال توضیح بدهم.':'Ask about a difficult concept or request an explanation with examples.'}</p></div>}{messages.map((m,i)=><div className={`learning-message ${m.role}`} key={i}><small>{m.role==='user'?(fa?'شما':'You'):(fa?'معلم هوشمند':'AI tutor')}</small><p>{m.content}</p>{m.sources?.length>0&&<small>{fa?'منابع مدرسه: ':'School sources: '}{m.sources.join('، ')}</small>}</div>)}{busy&&<div className="learning-typing">{fa?'در حال آماده‌سازی پاسخ…':'Preparing an answer…'}</div>}</div>
        <form className="learning-chat-form" onSubmit={ask}><textarea rows="2" maxLength="1800" value={question} onChange={e=>setQuestion(e.target.value)} placeholder={fa?'سؤالت را اینجا بنویس…':'Type your question…'}/><button disabled={busy||question.trim().length<2}>{fa?'ارسال':'Send'} ↗</button></form>
        <p className="learning-disclaimer">{fa?'راهنمایی هوش مصنوعی جایگزین معلم نیست و نمره رسمی صادر نمی‌کند.':'AI guidance does not replace a teacher and does not issue official grades.'}</p>
      </section>
      <aside className="learning-side"><section className="learning-panel"><h2>{fa?'برنامه یادگیری من':'My learning plan'}</h2>{workspace?.plan?<><b>{workspace.plan.title}</b><p>{workspace.plan.focusSummary}</p><small>{fa?'بازبینی تا: ':'Review by: '}{workspace.plan.reviewOn}</small><ul>{(JSON.parse(workspace.plan.goals||'[]')).map((g,i)=><li key={i}><b>{g.title}</b><span>{g.action}</span></li>)}</ul></>:<p className="learning-empty">{fa?'هنوز برنامه‌ای ثبت نشده است.':'No plan has been assigned yet.'}</p>}</section>
        <section className="learning-panel"><h2>{fa?'تمرین تازه':'New practice'}</h2><p>{fa?'یک تمرین کوتاه متناسب با سطح خود بساز.':'Generate a short practice set for your level.'}</p><select value={difficulty} onChange={e=>setDifficulty(e.target.value)}><option value="Foundational">{fa?'پایه‌ای':'Foundational'}</option><option value="Intermediate">{fa?'متوسط':'Intermediate'}</option><option value="Advanced">{fa?'پیشرفته':'Advanced'}</option></select><input maxLength="120" value={exerciseTopic} onChange={e=>setExerciseTopic(e.target.value)} placeholder={fa?'موضوع تمرین (اختیاری)':'Practice topic (optional)'}/><button disabled={busy} onClick={makeExercise}>{fa?'ساخت تمرین':'Generate practice'}</button></section>
        <section className="learning-panel"><h2>{fa?'تمرین‌های قبلی':'Recent exercises'}</h2>{workspace?.exercises?.length?workspace.exercises.map(x=><div className="learning-exercise-row" key={x.id}><b>{x.title}</b><span>{x.course} · {x.status}</span>{x.submission?.aiFeedback&&<p>{fa?'بازخورد تمرینی هوشمند: ':'AI practice feedback: '}{x.submission.aiFeedback}</p>}{x.submission?.teacherFeedback&&<p>{fa?'بازخورد معلم: ':'Teacher feedback: '}{x.submission.teacherFeedback} {x.submission.teacherScore!==null&&x.submission.teacherScore!==undefined?`· ${x.submission.teacherScore}/100`:''}</p>}</div>):<p className="learning-empty">{fa?'تمرینی ثبت نشده است.':'No exercises yet.'}</p>}</section></aside></div>
      {exercise&&<section className="learning-panel learning-active-exercise"><div className="learning-panel-heading"><h2>{exercise.title}</h2><button className="learning-secondary" onClick={()=>setExercise(null)}>{fa?'بستن':'Close'}</button></div><form onSubmit={submitExercise}>{exercise.questions.map((q,i)=><label className="learning-question" key={i}><b>{i+1}. {q.prompt}</b>{q.type==='choice'&&q.options?.length?<select required value={answers[i]} onChange={e=>setAnswers(a=>a.map((v,j)=>j===i?e.target.value:v))}><option value="">{fa?'انتخاب پاسخ':'Choose an answer'}</option>{q.options.map((o,j)=><option key={j} value={o}>{o}</option>)}</select>:<textarea required rows="3" value={answers[i]} onChange={e=>setAnswers(a=>a.map((v,j)=>j===i?e.target.value:v))}/>}</label>)}{isParent?<p className="learning-disclaimer">{fa?'دانش‌آموز باید با حساب خودش پاسخ‌ها را ارسال کند.':'The student must sign in to submit answers.'}</p>:<button disabled={busy}>{fa?'ارسال برای بازبینی معلم':'Submit for teacher review'}</button>}</form></section>}
    </>}
  </main>;
}
