import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  ActivityIndicator, Alert, FlatList, KeyboardAvoidingView, Platform, Pressable,
  RefreshControl, ScrollView, StatusBar, StyleSheet, Text, TextInput, View
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { signIn, signOut, getSession, apiRequest } from './src/api';
import { registerForPushNotifications, revokePushToken } from './src/push';

const C = { ink: '#182A35', muted: '#71818A', primary: '#176B63', primaryDark: '#10534D', mint: '#E8F4F0', paper: '#F5F7F6', white: '#FFFFFF', line: '#E3EAE7', gold: '#D5A64A', danger: '#B54747', softRed: '#FCEEEE' };
const LABELS = {
  fa: { home:'خانه', learning:'آموزش', calendar:'تقویم', inbox:'ارتباطات', assistant:'دستیار', tutor:'معلم خصوصی', profile:'حساب من', welcome:'خوش آمدید', overview:'نمای کلی', grades:'نمرات', attendance:'حضور و غیاب', classes:'کلاس‌های من', invoices:'شهریه و صورتحساب', transport:'سرویس مدرسه', exams:'آزمون‌ها', notifications:'اعلان‌ها', messages:'پیام‌ها', ask:'سؤالت را بنویس…', send:'ارسال', logout:'خروج از حساب', refresh:'به‌روزرسانی', empty:'موردی برای نمایش وجود ندارد.', loading:'در حال بارگذاری…', email:'ایمیل', password:'گذرواژه', login:'ورود به مدرسه دانش', tagline:'همراه هوشمند مدرسه، همیشه در دسترس شما', loginError:'ورود ناموفق بود', today:'امروز', unread:'خوانده‌نشده', noData:'اطلاعاتی ثبت نشده است.', language:'زبان', fa:'فارسی', en:'English', push:'اعلان‌های موبایل', pushOn:'اعلان‌ها فعال هستند', pushOff:'برای دریافت اعلان‌ها اجازه دسترسی بدهید', pushSetup:'فعال‌سازی اعلان‌ها', about:'نسخه موبایل Danesh School', retry:'تلاش مجدد', recent:'آخرین فعالیت‌ها', due:'سررسید', paid:'پرداخت‌شده', balance:'مانده', score:'نمره', date:'تاریخ', status:'وضعیت', aiIntro:'دستیار هوشمند مدرسه', aiHint:'می‌توانی درباره برنامه آموزشی، نمرات و اطلاعات مجاز حساب خودت سؤال کنی.', signOutConfirm:'آیا می‌خواهید از حساب خارج شوید؟' },
  en: { home:'Home', learning:'Learning', calendar:'Calendar', inbox:'Inbox', assistant:'AI assistant', tutor:'AI tutor', profile:'Profile', welcome:'Welcome', overview:'Overview', grades:'Grades', attendance:'Attendance', classes:'My classes', invoices:'Fees & invoices', transport:'School transport', exams:'Exams', notifications:'Notifications', messages:'Messages', ask:'Ask a question…', send:'Send', logout:'Sign out', refresh:'Refresh', empty:'Nothing to show yet.', loading:'Loading…', email:'Email', password:'Password', login:'Sign in to Danesh School', tagline:'Your school companion, wherever you are', loginError:'Sign-in failed', today:'Today', unread:'Unread', noData:'No records available.', language:'Language', fa:'فارسی', en:'English', push:'Mobile notifications', pushOn:'Notifications are enabled', pushOff:'Allow notifications to receive school updates', pushSetup:'Enable notifications', about:'Danesh School mobile app', retry:'Try again', recent:'Recent activity', due:'Due', paid:'Paid', balance:'Balance', score:'Score', date:'Date', status:'Status', aiIntro:'School AI assistant', aiHint:'Ask about your learning, schedule, and information available to your account.', signOutConfirm:'Do you want to sign out?' }
};

function Card({ children, style }) { return <View style={[styles.card, style]}>{children}</View>; }
function SectionTitle({ children, action, onAction, rtl }) { return <View style={[styles.sectionHead, rtl && styles.rowRtl]}><Text style={styles.sectionTitle}>{children}</Text>{action ? <Pressable onPress={onAction}><Text style={styles.action}>{action}</Text></Pressable> : null}</View>; }
function Pill({ children, tone='mint' }) { return <View style={[styles.pill, tone==='red'&&styles.pillRed, tone==='gold'&&styles.pillGold]}><Text style={[styles.pillText, tone==='red'&&styles.pillRedText]}>{children}</Text></View>; }
function PrimaryButton({ title, onPress, disabled, busy }) { return <Pressable disabled={disabled||busy} onPress={onPress} style={({pressed})=>[styles.primaryButton,(pressed||disabled||busy)&&{opacity:.72}]}>{busy?<ActivityIndicator color={C.white}/>:<Text style={styles.primaryButtonText}>{title}</Text>}</Pressable>; }
function Field({ label, value, onChangeText, secureTextEntry, keyboardType, autoCapitalize='none', placeholder }) { return <View style={styles.fieldWrap}><Text style={styles.fieldLabel}>{label}</Text><TextInput value={value} onChangeText={onChangeText} secureTextEntry={secureTextEntry} keyboardType={keyboardType} autoCapitalize={autoCapitalize} placeholder={placeholder||label} placeholderTextColor="#9AA7AA" style={styles.field}/></View>; }
function Metric({ label, value, detail, icon }) { return <View style={styles.metric}><Text style={styles.metricIcon}>{icon}</Text><Text style={styles.metricValue}>{value ?? '—'}</Text><Text style={styles.metricLabel}>{label}</Text>{detail?<Text style={styles.metricDetail}>{detail}</Text>:null}</View>; }
function RecordRow({ title, subtitle, trailing, tone }) { return <View style={styles.recordRow}><View style={styles.recordText}><Text style={styles.recordTitle}>{title||'—'}</Text>{subtitle?<Text style={styles.recordSubtitle}>{subtitle}</Text>:null}</View>{trailing?<Pill tone={tone}>{trailing}</Pill>:null}</View>; }

export default function App() {
  const [session, setSession] = useState(null);
  const [profile, setProfile] = useState(null);
  const [tab, setTab] = useState('home');
  const [language, setLanguage] = useState('fa');
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');
  const [data, setData] = useState({ students:[], classes:[], grades:[], attendance:[], invoices:[], transport:{assignments:[],trips:[]}, exams:[], events:[], notifications:[], messages:[] });
  const [pushToken, setPushToken] = useState(null);
  const [pushState, setPushState] = useState('unknown');
  const [question, setQuestion] = useState('');
  const [chat, setChat] = useState([]);
  const [chatBusy, setChatBusy] = useState(false);
  const [tutorMode,setTutorMode]=useState('teach'); const [tutorSubject,setTutorSubject]=useState('Mathematics'); const [tutorTopic,setTutorTopic]=useState(''); const [tutorQuestion,setTutorQuestion]=useState(''); const [tutorResult,setTutorResult]=useState(''); const [tutorBusy,setTutorBusy]=useState(false); const [tutorExercise,setTutorExercise]=useState(null); const [tutorAnswers,setTutorAnswers]=useState([]);
  const [studentId, setStudentId] = useState(null);
  const [email, setEmail] = useState('');
  const [tenantSlug, setTenantSlug] = useState('danesh-school');
  const [password, setPassword] = useState('');
  const [mfaCode, setMfaCode] = useState('');
  const [mfaRequired, setMfaRequired] = useState(false);
  const [authBusy, setAuthBusy] = useState(false);
  const [authError, setAuthError] = useState('');
  const notificationSub = useRef(null);
  const responseSub = useRef(null);
  const t = LABELS[language];
  const rtl = language === 'fa';
  const role = profile?.role || session?.user?.role || '';

  const loadData = useCallback(async (isRefresh=false) => {
    if (!session) return;
    if (isRefresh) setRefreshing(true); else setLoading(true);
    setError('');
    try {
      const p = await apiRequest('/portal/profile');
      const lang = p.language === 'en' ? 'en' : 'fa';
      setProfile(p); setLanguage(lang);
      const tasks = [
        apiRequest('/communications/notifications').catch(()=>[]),
        apiRequest('/communications/messages').catch(()=>[]),
        apiRequest('/calendar').catch(()=>[])
      ];
      if (p.role === 'Parent') tasks.push(apiRequest('/portal/my-students').catch(()=>[]));
      else if (p.role === 'Student') tasks.push(apiRequest('/portal/my-student').then(x=>[x]).catch(()=>[]));
      else if (['Teacher','Staff','Admin'].includes(p.role)) tasks.push(apiRequest('/portal/my-classes').catch(()=>[]));
      if (['Parent','Student'].includes(p.role)) {
        tasks.push(apiRequest('/billing/invoices').catch(()=>[]));
        tasks.push(apiRequest('/transport/my').catch(()=>({assignments:[],trips:[]})));
      }
      if (p.role === 'Student') tasks.push(apiRequest('/exams/available').catch(()=>[]));
      if (p.role === 'Teacher') tasks.push(apiRequest('/exams').catch(()=>[]));
      const results = await Promise.all(tasks);
      let i=0;
      const notifications=results[i++]||[]; const messages=results[i++]||[]; const events=results[i++]||[];
      const related=results[i++]||[];
      let invoices=[], transport={assignments:[],trips:[]}, exams=[];
      if (['Parent','Student'].includes(p.role)) { invoices=results[i++]||[]; transport=results[i++]||{assignments:[],trips:[]}; }
      if (p.role==='Student'||p.role==='Teacher') exams=results[i++]||[];
      const firstStudent=related[0];
      if (['Parent','Student'].includes(p.role)) setStudentId(firstStudent?.id || null);
      setData({ students:['Parent','Student'].includes(p.role)?related:[], classes:['Teacher','Staff','Admin'].includes(p.role)?related:[], grades:[], attendance:[], invoices, transport, exams, events, notifications, messages });
    } catch (e) { setError(e.message); }
    finally { setLoading(false); setRefreshing(false); }
  }, [session]);

  useEffect(() => { getSession().then(s=>{ if(s.accessToken&&s.user) setSession(s); else setLoading(false); }); }, []);
  useEffect(() => { if(session) loadData(); }, [session, loadData]);
  useEffect(() => { setTutorResult(''); setTutorExercise(null); setTutorAnswers([]); }, [studentId]);
  useEffect(() => {
    if (!session || !studentId || !['Parent','Student'].includes(profile?.role)) return;
    let active = true;
    Promise.all([
      apiRequest(`/portal/students/${studentId}/grades`).catch(()=>[]),
      apiRequest(`/portal/students/${studentId}/attendance`).catch(()=>[])
    ]).then(([grades, attendance]) => { if(active) setData(current => ({...current, grades, attendance})); });
    return () => { active = false; };
  }, [session, studentId, profile?.role]);
  useEffect(() => {
    notificationSub.current = NotificationsListener();
    return () => { notificationSub.current?.remove?.(); responseSub.current?.remove?.(); };
  }, []);

  async function handleLogin() {
    setAuthError(''); setAuthBusy(true);
    try {
      const result = await signIn(email, password, mfaCode, tenantSlug);
      const s = await getSession(); setSession(s); setTab('home');
      try {
        const push = await registerForPushNotifications();
        if (push.registered) { setPushToken(push.token); setPushState('enabled'); }
        else setPushState(push.reason || 'unavailable');
      } catch { setPushState('unavailable'); }
    } catch (e) { if(e.mfaRequired) setMfaRequired(true); setAuthError(e.message); }
    finally { setAuthBusy(false); }
  }
  function NotificationsListener() {
    const sub = require('expo-notifications').addNotificationResponseReceivedListener(() => setTab('inbox'));
    return sub;
  }
  async function enablePush() {
    try { const result=await registerForPushNotifications(); if(result.registered){setPushToken(result.token);setPushState('enabled');Alert.alert('Danesh School', rtl?'اعلان‌ها فعال شدند.':'Notifications enabled.');} else {setPushState(result.reason);Alert.alert('Danesh School', rtl?'برای فعال‌سازی، مجوز و شناسه پروژه EAS لازم است.':'Permission and an EAS project ID are required.');} }
    catch(e){Alert.alert('Notifications',e.message);}
  }
  async function handleLogout() {
    Alert.alert('Danesh School', t.signOutConfirm, [ {text:rtl?'انصراف':'Cancel',style:'cancel'}, {text:t.logout,style:'destructive',onPress:async()=>{
      try { if(pushToken) await revokePushToken(pushToken); await signOut(); } catch { await signOut(); }
      setSession(null);setProfile(null);setData({students:[],classes:[],grades:[],attendance:[],invoices:[],transport:{assignments:[],trips:[]},exams:[],events:[],notifications:[],messages:[]});setChat([]);setTutorResult('');setTutorExercise(null);setTutorAnswers([]);setTutorQuestion('');setTutorTopic('');setPushToken(null);setStudentId(null);setTab('home');setLoading(false);
    }}]);
  }
  async function runTutor() {
    if(!studentId||tutorBusy)return; if(tutorMode!=='plan'&&(!tutorSubject.trim()||!tutorTopic.trim()))return; if(tutorMode==='teach'&&!tutorQuestion.trim())return;
    setTutorBusy(true);setTutorResult('');setTutorExercise(null);
    try {
      let result;
      if(tutorMode==='practice') {
        result=await apiRequest('/learning/exercises/generate',{method:'POST',body:JSON.stringify({studentId:Number(studentId),difficulty:'Intermediate',language:rtl?'fa':'en',topic:tutorTopic})});
        setTutorExercise(result);setTutorAnswers(result.questions.map(()=>''));
      } else if(tutorMode==='teach') {
        result=await apiRequest('/learning/tutor/chat',{method:'POST',body:JSON.stringify({studentId:Number(studentId),question:`${tutorSubject} · ${tutorTopic}: ${tutorQuestion}`,history:[]})});
        setTutorResult(result.answer||'');
      } else {
        result=await apiRequest(`/learning/workspace?studentId=${Number(studentId)}`);
        const goals=result.plan?.goals?JSON.parse(result.plan.goals):[];setTutorResult(result.plan ? `${result.plan.title}\n${result.plan.focusSummary}\n${goals.map((g,i)=>`${i+1}. ${g.title}\n${g.action}\n${g.measure}`).join('\n\n')}` : (rtl?'هنوز برنامه یادگیری توسط معلم ثبت نشده است.':'No learning plan has been assigned by a teacher yet.'));
      }
    } catch(e){setTutorResult(`${rtl?'خطا: ':'Error: '}${e.message}`);} finally{setTutorBusy(false);}
  }
  async function submitTutorExercise() {
    if(!tutorExercise||role!=='Student'||tutorBusy)return;
    setTutorBusy(true);
    try { const submitted=await apiRequest(`/learning/exercises/${tutorExercise.id}/submit`,{method:'POST',body:JSON.stringify({answers:tutorAnswers})});setTutorExercise(null);setTutorResult(submitted.aiFeedback||(rtl?'پاسخ‌ها برای بازبینی معلم ثبت شد.':'Your answers were submitted for teacher review.')); }
    catch(e){setTutorResult(`${rtl?'خطا: ':'Error: '}${e.message}`);} finally{setTutorBusy(false);}
  }
  async function sendQuestion() {
    const q=question.trim(); if(!q||chatBusy)return;
    const history=chat.map(x=>({role:x.role,content:x.content}));
    setChat(old=>[...old,{role:'user',content:q}]);setQuestion('');setChatBusy(true);
    try { const result=await apiRequest('/ai/chat',{method:'POST',body:JSON.stringify({question:q,history})});setChat(old=>[...old,{role:'assistant',content:result.answer||result.response||''}]); }
    catch(e){setChat(old=>[...old,{role:'assistant',content:`${rtl?'خطا: ':'Error: '}${e.message}`}]);}
    finally{setChatBusy(false);}
  }

  if (!session) return <LoginScreen tenantSlug={tenantSlug} setTenantSlug={setTenantSlug} email={email} setEmail={setEmail} password={password} setPassword={setPassword} mfaCode={mfaCode} setMfaCode={setMfaCode} mfaRequired={mfaRequired} onLogin={handleLogin} busy={authBusy} error={authError} />;
  const tabs=[['home','⌂',t.home],['learning','▤',t.learning],...(['Student','Parent'].includes(role)?[['tutor','🎓',t.tutor]]:[]),['calendar','▦',t.calendar],['inbox','✉',t.inbox],['assistant','✧',t.assistant],['profile','○',t.profile]];
  const unread=data.notifications.filter(x=>!x.readAtUtc).length;
  return <SafeAreaView style={styles.safe} edges={['top','left','right']}>
    <StatusBar barStyle="dark-content" backgroundColor={C.paper}/>
    <View style={[styles.topBar,rtl&&styles.rowRtl]}><View style={styles.brandWrap}><View style={styles.brandMark}><Text style={styles.brandMarkText}>✦</Text></View><View><Text style={styles.brand}>DANESH SCHOOL</Text><Text style={styles.brandSub}>{profile?.fullName||session.user?.fullName||'School portal'}</Text></View></View><Pressable onPress={()=>loadData(true)} style={styles.refreshButton}><Text style={styles.refreshText}>↻</Text></Pressable></View>
    {error?<Pressable style={styles.errorBanner} onPress={()=>loadData(true)}><Text style={styles.errorText}>{error} · {t.retry}</Text></Pressable>:null}
    <View style={styles.screenArea}>
      {tab==='home'&&<HomeScreen t={t} rtl={rtl} role={role} data={data} profile={profile} loading={loading} refreshing={refreshing} onRefresh={()=>loadData(true)} onNavigate={setTab}/>}
      {tab==='learning'&&<LearningScreen t={t} rtl={rtl} role={role} data={data} loading={loading} studentId={studentId} onSelectStudent={setStudentId}/>}
      {tab==='tutor'&&<TutorScreen rtl={rtl} role={role} studentId={studentId} mode={tutorMode} setMode={setTutorMode} subject={tutorSubject} setSubject={setTutorSubject} topic={tutorTopic} setTopic={setTutorTopic} question={tutorQuestion} setQuestion={setTutorQuestion} result={tutorResult} busy={tutorBusy} onRun={runTutor} exercise={tutorExercise} answers={tutorAnswers} setAnswers={setTutorAnswers} onSubmitExercise={submitTutorExercise}/>}
      {tab==='calendar'&&<CalendarScreen t={t} rtl={rtl} events={data.events} loading={loading}/>}
      {tab==='inbox'&&<InboxScreen t={t} rtl={rtl} notifications={data.notifications} messages={data.messages} reload={()=>loadData(true)}/>}
      {tab==='assistant'&&<AssistantScreen t={t} rtl={rtl} chat={chat} setQuestion={setQuestion} question={question} sendQuestion={sendQuestion} busy={chatBusy}/>}
      {tab==='profile'&&<ProfileScreen t={t} rtl={rtl} profile={profile} pushState={pushState} onEnablePush={enablePush} onLogout={handleLogout} language={language} setLanguage={setLanguage}/>}
    </View>
    <View style={[styles.tabBar,rtl&&styles.rowRtl]}>{tabs.map(([key,icon,label])=><Pressable key={key} onPress={()=>setTab(key)} style={[styles.tabItem,tab===key&&styles.tabItemActive]}><View><Text style={[styles.tabIcon,tab===key&&styles.tabIconActive]}>{icon}</Text>{key==='inbox'&&unread>0?<View style={styles.badgeDot}/>:null}</View><Text style={[styles.tabLabel,tab===key&&styles.tabLabelActive]}>{label}</Text></Pressable>)}</View>
  </SafeAreaView>;
}

function LoginScreen({tenantSlug,setTenantSlug,email,setEmail,password,setPassword,mfaCode,setMfaCode,mfaRequired,onLogin,busy,error}) {
  const [show,setShow]=useState(false);
  return <SafeAreaView style={styles.loginSafe}><StatusBar barStyle="light-content" backgroundColor={C.primaryDark}/><KeyboardAvoidingView behavior={Platform.OS==='ios'?'padding':undefined} style={styles.loginBody}><View style={styles.loginHero}><View style={styles.loginLogo}><Text style={styles.loginLogoText}>✦</Text></View><Text style={styles.loginBrand}>DANESH SCHOOL</Text><Text style={styles.loginTitle}>مدرسه، همیشه همراه شما</Text><Text style={styles.loginSub}>Your school companion, wherever you are</Text></View><View style={styles.loginPanel}><Text style={styles.loginHeading}>ورود به حساب کاربری</Text><Text style={styles.loginHint}>برای ادامه، اطلاعات حساب مدرسه را وارد کنید.</Text><Field label="شناسه فضای کاری مدرسه" value={tenantSlug} onChangeText={setTenantSlug} placeholder="danesh-school"/><Field label="ایمیل" value={email} onChangeText={setEmail} keyboardType="email-address" placeholder="name@example.com"/><View style={styles.passwordRow}><View style={{flex:1}}><Field label="گذرواژه" value={password} onChangeText={setPassword} secureTextEntry={!show} placeholder="••••••••••••"/></View><Pressable onPress={()=>setShow(!show)} style={styles.showPassword}><Text style={styles.showPasswordText}>{show?'پنهان':'نمایش'}</Text></Pressable></View>{mfaRequired?<Field label="کد برنامه احراز هویت" value={mfaCode} onChangeText={v=>setMfaCode(v.replace(/\D/g,'').slice(0,6))} keyboardType="number-pad" placeholder="000000"/>:null}{error?<Text style={styles.loginError}>{error}</Text>:null}<PrimaryButton title="ورود امن" onPress={onLogin} busy={busy} disabled={!email.trim()||!password}/><Text style={styles.loginFoot}>اتصال امن · دسترسی متناسب با نقش کاربری</Text></View></KeyboardAvoidingView></SafeAreaView>;
}

function HomeScreen({t,rtl,role,data,profile,loading,refreshing,onRefresh,onNavigate}) {
  const student=role==='Parent'?'فرزندان':role==='Student'?'پرونده من':role==='Teacher'?'کلاس‌های من':'کلاس‌ها';
  const summary=role==='Parent'||role==='Student'?[ [t.grades,data.grades.length,'▤'],[t.attendance,data.attendance.length,'◷'],[t.invoices,data.invoices.length,'€'],[t.exams,data.exams.length,'✎'] ]:[[t.classes,data.classes.length,'▦'],[t.notifications,data.notifications.length,'♧'],[t.messages,data.messages.length,'✉'],[t.calendar,data.events.length,'◷']];
  return <ScrollView contentContainerStyle={styles.content} refreshControl={<RefreshControl refreshing={refreshing} onRefresh={onRefresh} tintColor={C.primary}/> }>
    <View style={[styles.welcomeCard,rtl&&styles.rtlText]}><Text style={styles.welcomeEyebrow}>{t.welcome}</Text><Text style={styles.welcomeTitle}>{profile?.fullName||'Danesh School'}</Text><Text style={styles.welcomeCopy}>{rtl?'همه اطلاعات آموزشی و مدرسه در یک فضای امن و یکپارچه.':'Your school information in one secure place.'}</Text><View style={styles.welcomeDecoration}><Text style={styles.welcomeStar}>✦</Text></View></View>
    <SectionTitle rtl={rtl}>{t.overview}</SectionTitle>
    {loading?<ActivityIndicator color={C.primary} style={{margin:28}}/>:<View style={styles.metricsGrid}>{summary.map(([label,value,icon])=><Metric key={label} label={label} value={value} icon={icon}/>)}</View>}
    {(role==='Parent'||role==='Student')&&<><SectionTitle rtl={rtl}>{student}</SectionTitle><Card>{data.students.map(s=><RecordRow key={s.id} title={`${s.firstName} ${s.lastName}`} subtitle={`${s.gradeLevel||''} · ${s.studentNumber||''}`}/>) }{!data.students.length?<Text style={styles.empty}>{t.noData}</Text>:null}</Card></>}
    <SectionTitle rtl={rtl}>{t.recent}</SectionTitle><Card>{data.notifications.slice(0,4).map(n=><RecordRow key={n.id} title={n.title} subtitle={n.body} trailing={!n.readAtUtc?t.unread:null} tone="gold"/>)}{!data.notifications.length?<Text style={styles.empty}>{t.empty}</Text>:null}<Pressable onPress={()=>onNavigate('inbox')}><Text style={styles.action}>{t.inbox} ←</Text></Pressable></Card>
    <SectionTitle rtl={rtl}>{rtl?'دسترسی سریع':'Quick access'}</SectionTitle><View style={styles.quickGrid}>{[['learning','▤',t.learning],['calendar','▦',t.calendar],['inbox','✉',t.inbox],['assistant','✧',t.assistant]].map(([key,icon,label])=><Pressable key={key} onPress={()=>onNavigate(key)} style={styles.quickItem}><Text style={styles.quickIcon}>{icon}</Text><Text style={styles.quickLabel}>{label}</Text></Pressable>)}</View>
  </ScrollView>;
}

function LearningScreen({t,rtl,role,data,loading,studentId,onSelectStudent}) {
  return <ScrollView contentContainerStyle={styles.content}><ScreenHeading title={t.learning} subtitle={rtl?'نمرات، حضور و غیاب و برنامه‌های آموزشی':'Grades, attendance and learning activities'}/>{loading?<ActivityIndicator color={C.primary}/>:null}
    {role==='Parent'&&data.students.length>1&&<Card><Text style={styles.recordTitle}>{rtl?'انتخاب پرونده فرزند':'Select student profile'}</Text><View style={[styles.studentChoices,rtl&&styles.rowRtl]}>{data.students.map(s=><Pressable key={s.id} onPress={()=>onSelectStudent(s.id)} style={[styles.studentChoice,studentId===s.id&&styles.studentChoiceActive]}><Text style={[styles.studentChoiceText,studentId===s.id&&styles.studentChoiceTextActive]}>{s.firstName} {s.lastName}</Text></Pressable>)}</View></Card>}
    {(role==='Parent'||role==='Student')&&<><SectionTitle rtl={rtl}>{t.grades}</SectionTitle><Card>{data.grades.map(g=><RecordRow key={g.id} title={g.course} subtitle={g.term||''} trailing={`${g.score} / ${g.maximumScore}`} tone={Number(g.score)<Number(g.maximumScore)*.6?'red':'mint'}/>) }{!data.grades.length?<Text style={styles.empty}>{t.empty}</Text>:null}</Card><SectionTitle rtl={rtl}>{t.attendance}</SectionTitle><Card>{data.attendance.slice(0,30).map(a=><RecordRow key={a.id} title={a.className} subtitle={String(a.attendanceDate)} trailing={a.status} tone={['Absent','Late'].includes(a.status)?'red':'mint'}/>) }{!data.attendance.length?<Text style={styles.empty}>{t.empty}</Text>:null}</Card><SectionTitle rtl={rtl}>{t.exams}</SectionTitle><Card>{data.exams.map(x=><RecordRow key={x.id} title={x.titleFa||x.titleEn||x.title||'Exam'} subtitle={x.course||x.className||''} trailing={x.status}/>) }{!data.exams.length?<Text style={styles.empty}>{t.empty}</Text>:null}</Card><SectionTitle rtl={rtl}>{t.invoices}</SectionTitle><Card>{data.invoices.map(x=><RecordRow key={x.id} title={x.invoiceNumber} subtitle={`${t.due}: ${x.dueDate}`} trailing={`${x.balance} ${x.currency}`} tone={Number(x.balance)>0?'gold':'mint'}/>) }{!data.invoices.length?<Text style={styles.empty}>{t.empty}</Text>:null}</Card><SectionTitle rtl={rtl}>{t.transport}</SectionTitle><Card>{data.transport.assignments.map(x=><RecordRow key={x.id} title={`${x.route} · ${x.stop}`} subtitle={`${x.driverName||''} · ${x.pickupTime||''}`} trailing={x.direction}/>) }{!data.transport.assignments.length?<Text style={styles.empty}>{t.empty}</Text>:null}</Card></>}
    {['Teacher','Staff','Admin'].includes(role)&&<><SectionTitle rtl={rtl}>{t.classes}</SectionTitle><Card>{data.classes.map(c=><RecordRow key={c.id} title={c.name} subtitle={c.gradeLevel} trailing={`${c.enrolled??0} / ${c.capacity??'—'}`}/>) }{!data.classes.length?<Text style={styles.empty}>{t.empty}</Text>:null}</Card><SectionTitle rtl={rtl}>{t.exams}</SectionTitle><Card>{data.exams.map(x=><RecordRow key={x.id} title={x.titleFa||x.titleEn||x.title||'Exam'} subtitle={x.course||''} trailing={x.status}/>) }{!data.exams.length?<Text style={styles.empty}>{t.empty}</Text>:null}</Card></>}
  </ScrollView>;
}
function ScreenHeading({title,subtitle}) { return <View style={styles.screenHeading}><Text style={styles.screenTitle}>{title}</Text><Text style={styles.screenSubtitle}>{subtitle}</Text></View>; }
function CalendarScreen({t,rtl,events,loading}) {
  const sorted=useMemo(()=>[...events].sort((a,b)=>new Date(a.startsAtUtc)-new Date(b.startsAtUtc)),[events]);
  return <ScrollView contentContainerStyle={styles.content}><ScreenHeading title={t.calendar} subtitle={rtl?'رویدادها و برنامه‌های آموزشی مدرسه':'School events and academic schedule'}/>{loading?<ActivityIndicator color={C.primary}/>:null}<Card>{sorted.map(e=><View key={e.id} style={styles.eventRow}><View style={styles.eventDate}><Text style={styles.eventDay}>{new Date(e.startsAtUtc).toLocaleDateString(rtl?'fa-IR':'en-GB',{day:'2-digit'})}</Text><Text style={styles.eventMonth}>{new Date(e.startsAtUtc).toLocaleDateString(rtl?'fa-IR':'en-GB',{month:'short'})}</Text></View><View style={styles.eventInfo}><Text style={styles.recordTitle}>{rtl?e.titleFa:e.titleEn}</Text><Text style={styles.recordSubtitle}>{new Date(e.startsAtUtc).toLocaleString(rtl?'fa-IR':'en-GB',{hour:'2-digit',minute:'2-digit',month:'short',day:'numeric'})} · {e.location||''}</Text><Pill>{e.category}</Pill></View></View>)}{!sorted.length?<Text style={styles.empty}>{t.empty}</Text>:null}</Card></ScrollView>;
}
function InboxScreen({t,rtl,notifications,messages,reload}) {
  const [mode,setMode]=useState('notifications');
  async function markRead(id){try{await apiRequest(`/communications/notifications/${id}/read`,{method:'POST'});reload();}catch(e){Alert.alert('Danesh School',e.message);}}
  return <ScrollView contentContainerStyle={styles.content}><ScreenHeading title={t.inbox} subtitle={rtl?'اعلان‌ها و پیام‌های مدرسه':'School notifications and messages'}/><View style={[styles.segment,rtl&&styles.rowRtl]}><Pressable onPress={()=>setMode('notifications')} style={[styles.segmentButton,mode==='notifications'&&styles.segmentActive]}><Text style={[styles.segmentText,mode==='notifications'&&styles.segmentTextActive]}>{t.notifications}</Text></Pressable><Pressable onPress={()=>setMode('messages')} style={[styles.segmentButton,mode==='messages'&&styles.segmentActive]}><Text style={[styles.segmentText,mode==='messages'&&styles.segmentTextActive]}>{t.messages}</Text></Pressable></View><Card>{mode==='notifications'?notifications.map(n=><View key={n.id} style={styles.inboxRow}><View style={{flex:1}}><Text style={styles.recordTitle}>{n.title}</Text><Text style={styles.recordSubtitle}>{n.body}</Text><Text style={styles.dateText}>{new Date(n.createdAtUtc).toLocaleString(rtl?'fa-IR':'en-GB')}</Text></View>{!n.readAtUtc?<Pressable onPress={()=>markRead(n.id)}><Pill tone="gold">{rtl?'خواندم':'Mark read'}</Pill></Pressable>:<Pill>{rtl?'خوانده‌شده':'Read'}</Pill>}</View>):messages.map(m=><View key={m.id} style={styles.inboxRow}><View style={{flex:1}}><Text style={styles.recordTitle}>{m.subject}</Text><Text style={styles.recordSubtitle}>{m.body}</Text><Text style={styles.dateText}>{m.isIncoming?m.senderName:m.recipientName} · {new Date(m.createdAtUtc).toLocaleString(rtl?'fa-IR':'en-GB')}</Text></View><Pill>{m.isIncoming?(rtl?'دریافتی':'Incoming'):(rtl?'ارسالی':'Sent')}</Pill></View>)}{(mode==='notifications'?!notifications.length:!messages.length)?<Text style={styles.empty}>{t.empty}</Text>:null}</Card></ScrollView>;
}
function TutorScreen({rtl,role,studentId,mode,setMode,subject,setSubject,topic,setTopic,question,setQuestion,result,busy,onRun,exercise,answers,setAnswers,onSubmitExercise}) {
  return <ScrollView contentContainerStyle={styles.content}>
    <ScreenHeading title={rtl?'معلم خصوصی هوشمند':'AI Personal Tutor'} subtitle={rtl?'تمرین و توضیح متناسب با مسیر یادگیری':'Personalized explanations and practice'}/>
    <Card>{mode!=='plan'?<><Text style={styles.fieldLabel}>{rtl?'درس':'Subject'}</Text><TextInput value={subject} onChangeText={setSubject} style={styles.field}/><Text style={styles.fieldLabel}>{rtl?'موضوع':'Topic'}</Text><TextInput value={topic} onChangeText={setTopic} style={styles.field}/></>:null}
      <View style={[styles.segment,rtl&&styles.rowRtl]}>{[['teach',rtl?'آموزش':'Teach'],['practice',rtl?'تمرین':'Practice'],['plan',rtl?'برنامه ۷ روزه':'7-day plan']].map(([key,label])=><Pressable key={key} onPress={()=>setMode(key)} style={[styles.segmentButton,mode===key&&styles.segmentActive]}><Text style={[styles.segmentText,mode===key&&styles.segmentTextActive]}>{label}</Text></Pressable>)}</View>
      {mode==='teach'?<><Text style={styles.fieldLabel}>{rtl?'سؤال':'Question'}</Text><TextInput value={question} onChangeText={setQuestion} multiline style={[styles.field,{height:90,textAlignVertical:'top'}]}/></>:null}
      <PrimaryButton title={rtl?'شروع':'Start'} onPress={onRun} busy={busy} disabled={!studentId||(mode!=='plan'&&(!subject.trim()||!topic.trim()))||(mode==='teach'&&!question.trim())}/>
    </Card>
    {exercise?<Card><Text style={styles.recordTitle}>{exercise.title}</Text>{exercise.questions.map((q,i)=><View key={i} style={{marginTop:14}}><Text style={styles.recordTitle}>{i+1}. {q.prompt}</Text>{q.type==='choice'&&q.options?.length?<View>{q.options.map((o,j)=><Pressable key={j} onPress={()=>setAnswers(a=>a.map((v,k)=>k===i?o:v))} style={[styles.studentChoice,answers[i]===o&&styles.studentChoiceActive]}><Text style={[styles.studentChoiceText,answers[i]===o&&styles.studentChoiceTextActive]}>{o}</Text></Pressable>)}</View>:<TextInput value={answers[i]} onChangeText={v=>setAnswers(a=>a.map((x,k)=>k===i?v:x))} multiline style={[styles.field,{height:75,textAlignVertical:'top',marginTop:7}]}/>}</View>)}{role==='Student'?<PrimaryButton title={rtl?'ارسال برای بازبینی معلم':'Submit for teacher review'} onPress={onSubmitExercise} busy={busy} disabled={answers.some(x=>!x.trim())}/>:<Text style={styles.recordSubtitle}>{rtl?'دانش‌آموز باید با حساب خودش پاسخ‌ها را ارسال کند.':'The student must sign in to submit answers.'}</Text>}</Card>:null}
    {result?<Card><Text style={styles.recordTitle}>{rtl?'پاسخ معلم هوشمند':'Tutor response'}</Text><Text style={styles.chatText}>{result}</Text></Card>:null}
    <Text style={styles.recordSubtitle}>{rtl?'بازخورد هوش مصنوعی آموزشی و تمرینی است؛ ارزیابی رسمی با معلم است.':'AI feedback is formative; official assessment remains with teachers.'}</Text>
  </ScrollView>;
}
function AssistantScreen({t,rtl,chat,setQuestion,question,sendQuestion,busy}) {
  return <KeyboardAvoidingView style={{flex:1}} behavior={Platform.OS==='ios'?'padding':undefined} keyboardVerticalOffset={90}><View style={styles.contentFlex}><ScreenHeading title={t.assistant} subtitle={t.aiHint}/><FlatList data={chat} keyExtractor={(_,i)=>String(i)} contentContainerStyle={styles.chatList} renderItem={({item})=><View style={[styles.chatBubble,item.role==='user'?styles.userBubble:styles.aiBubble,item.role==='user'&&rtl?{alignSelf:'flex-start'}:{alignSelf:'flex-end'}]}><Text style={[styles.chatText,item.role==='user'&&styles.userChatText]}>{item.content}</Text></View>} ListEmptyComponent={<View style={styles.aiWelcome}><Text style={styles.aiSpark}>✧</Text><Text style={styles.aiWelcomeTitle}>{t.aiIntro}</Text><Text style={styles.aiWelcomeText}>{t.aiHint}</Text></View>}/><View style={[styles.chatComposer,rtl&&styles.rowRtl]}><TextInput value={question} onChangeText={setQuestion} placeholder={t.ask} placeholderTextColor="#98A5A6" multiline style={styles.chatInput}/><Pressable onPress={sendQuestion} disabled={busy||!question.trim()} style={[styles.sendButton,(busy||!question.trim())&&{opacity:.5}]}><Text style={styles.sendButtonText}>{busy?'…':'↑'}</Text></Pressable></View></View></KeyboardAvoidingView>;
}
function ProfileScreen({t,rtl,profile,pushState,onEnablePush,onLogout,language,setLanguage}) {
  return <ScrollView contentContainerStyle={styles.content}><ScreenHeading title={t.profile} subtitle={t.about}/><Card><View style={styles.profileAvatar}><Text style={styles.profileAvatarText}>{(profile?.fullName||'D').slice(0,1)}</Text></View><Text style={styles.profileName}>{profile?.fullName||'—'}</Text><Text style={styles.profileRole}>{profile?.role||'—'}</Text></Card><SectionTitle rtl={rtl}>{t.language}</SectionTitle><Card><View style={[styles.segment,rtl&&styles.rowRtl]}><Pressable onPress={()=>setLanguage('fa')} style={[styles.segmentButton,language==='fa'&&styles.segmentActive]}><Text style={[styles.segmentText,language==='fa'&&styles.segmentTextActive]}>{t.fa}</Text></Pressable><Pressable onPress={()=>setLanguage('en')} style={[styles.segmentButton,language==='en'&&styles.segmentActive]}><Text style={[styles.segmentText,language==='en'&&styles.segmentTextActive]}>{t.en}</Text></Pressable></View></Card><SectionTitle rtl={rtl}>{t.push}</SectionTitle><Card><RecordRow title={pushState==='enabled'?t.pushOn:t.pushOff} subtitle={pushState==='enabled'?'Expo Push':pushState==='permission-denied'?'Permission denied':''}/>{pushState!=='enabled'?<PrimaryButton title={t.pushSetup} onPress={onEnablePush}/>:null}</Card><PrimaryButton title={t.logout} onPress={onLogout}/></ScrollView>;
}

const styles=StyleSheet.create({
  safe:{flex:1,backgroundColor:C.paper},screenArea:{flex:1},topBar:{height:68,paddingHorizontal:18,flexDirection:'row',alignItems:'center',justifyContent:'space-between',backgroundColor:C.paper},rowRtl:{flexDirection:'row-reverse'},brandWrap:{flexDirection:'row',alignItems:'center',gap:10},brandMark:{width:40,height:40,borderRadius:14,backgroundColor:C.primary,alignItems:'center',justifyContent:'center'},brandMarkText:{color:C.white,fontSize:23},brand:{fontSize:12,fontWeight:'900',letterSpacing:1.3,color:C.ink},brandSub:{fontSize:11,color:C.muted,marginTop:3},refreshButton:{width:38,height:38,borderRadius:13,backgroundColor:C.white,alignItems:'center',justifyContent:'center'},refreshText:{fontSize:24,color:C.primary},errorBanner:{backgroundColor:C.softRed,padding:10,marginHorizontal:16,borderRadius:12},errorText:{color:C.danger,textAlign:'center',fontSize:12},content:{padding:18,paddingBottom:30,gap:14},contentFlex:{flex:1,paddingHorizontal:18,paddingTop:14,paddingBottom:10},welcomeCard:{backgroundColor:C.primary,borderRadius:24,padding:22,minHeight:150,overflow:'hidden',justifyContent:'center'},rtlText:{alignItems:'flex-end'},welcomeEyebrow:{color:'#C5E6DC',fontSize:12,fontWeight:'700'},welcomeTitle:{color:C.white,fontSize:24,fontWeight:'800',marginTop:8},welcomeCopy:{color:'#D8EAE5',fontSize:12,marginTop:7,maxWidth:'85%',lineHeight:19},welcomeDecoration:{position:'absolute',right:-20,bottom:-45,width:145,height:145,borderRadius:80,borderWidth:1,borderColor:'#FFFFFF30',alignItems:'center',justifyContent:'center'},welcomeStar:{fontSize:80,color:'#FFFFFF28'},sectionHead:{flexDirection:'row',alignItems:'center',justifyContent:'space-between',marginTop:5},sectionTitle:{fontSize:16,fontWeight:'800',color:C.ink},action:{color:C.primary,fontSize:12,fontWeight:'700'},metricsGrid:{flexDirection:'row',flexWrap:'wrap',gap:10},metric:{width:'48%',flexGrow:1,backgroundColor:C.white,borderRadius:18,padding:15,borderWidth:1,borderColor:C.line,minHeight:105},metricIcon:{fontSize:19,color:C.primary},metricValue:{fontSize:24,fontWeight:'800',color:C.ink,marginTop:5},metricLabel:{fontSize:12,color:C.muted,marginTop:2},metricDetail:{fontSize:10,color:C.muted,marginTop:3},card:{backgroundColor:C.white,borderRadius:18,padding:15,borderWidth:1,borderColor:C.line},recordRow:{flexDirection:'row',alignItems:'center',justifyContent:'space-between',paddingVertical:11,borderBottomWidth:1,borderBottomColor:'#EFF2F1',gap:12},recordText:{flex:1},recordTitle:{fontSize:13,fontWeight:'700',color:C.ink},recordSubtitle:{fontSize:11,color:C.muted,marginTop:4,lineHeight:17},pill:{alignSelf:'flex-start',backgroundColor:C.mint,borderRadius:30,paddingHorizontal:9,paddingVertical:5},pillText:{fontSize:10,color:C.primary,fontWeight:'700'},pillRed:{backgroundColor:C.softRed},pillRedText:{color:C.danger},pillGold:{backgroundColor:'#FBF3E2'},quickGrid:{flexDirection:'row',gap:9},quickItem:{flex:1,backgroundColor:C.white,borderRadius:16,borderWidth:1,borderColor:C.line,paddingVertical:14,alignItems:'center',gap:7},quickIcon:{fontSize:23,color:C.primary},quickLabel:{fontSize:10,fontWeight:'700',color:C.ink},empty:{fontSize:12,color:C.muted,textAlign:'center',paddingVertical:18},tabBar:{height:70,backgroundColor:C.white,borderTopWidth:1,borderTopColor:C.line,flexDirection:'row',justifyContent:'space-around',alignItems:'center',paddingHorizontal:4},tabItem:{minWidth:40,alignItems:'center',justifyContent:'center',gap:4,paddingVertical:6},tabItemActive:{backgroundColor:C.mint,borderRadius:14,minWidth:44},tabIcon:{fontSize:21,color:'#8C9A9B'},tabIconActive:{color:C.primary},tabLabel:{fontSize:9,color:C.muted},tabLabelActive:{color:C.primary,fontWeight:'800'},badgeDot:{position:'absolute',right:-4,top:-2,width:7,height:7,borderRadius:5,backgroundColor:C.gold},screenHeading:{marginBottom:5},screenTitle:{fontSize:23,fontWeight:'900',color:C.ink},screenSubtitle:{fontSize:12,color:C.muted,marginTop:6,lineHeight:18},eventRow:{flexDirection:'row',gap:12,paddingVertical:12,borderBottomWidth:1,borderBottomColor:'#EFF2F1'},eventDate:{width:48,height:54,borderRadius:14,backgroundColor:C.mint,alignItems:'center',justifyContent:'center'},eventDay:{fontSize:18,fontWeight:'900',color:C.primary},eventMonth:{fontSize:10,color:C.primary},eventInfo:{flex:1,gap:5},segment:{flexDirection:'row',backgroundColor:'#EAF0ED',borderRadius:13,padding:4,marginBottom:12},segmentButton:{flex:1,alignItems:'center',paddingVertical:10,borderRadius:10},segmentActive:{backgroundColor:C.white,elevation:1},segmentText:{fontSize:12,color:C.muted,fontWeight:'700'},segmentTextActive:{color:C.primary},inboxRow:{flexDirection:'row',gap:10,alignItems:'center',paddingVertical:12,borderBottomWidth:1,borderBottomColor:'#EFF2F1'},dateText:{fontSize:10,color:C.muted,marginTop:6},chatList:{flexGrow:1,paddingVertical:12,gap:10},chatBubble:{maxWidth:'88%',padding:13,borderRadius:17},userBubble:{backgroundColor:C.primary,borderBottomRightRadius:5},aiBubble:{backgroundColor:C.white,borderWidth:1,borderColor:C.line,borderBottomLeftRadius:5},chatText:{fontSize:13,color:C.ink,lineHeight:20},userChatText:{color:C.white},aiWelcome:{flex:1,alignItems:'center',justifyContent:'center',padding:28},aiSpark:{fontSize:42,color:C.primary},aiWelcomeTitle:{fontSize:18,fontWeight:'800',color:C.ink,marginTop:10},aiWelcomeText:{fontSize:12,color:C.muted,textAlign:'center',lineHeight:19,marginTop:7},chatComposer:{flexDirection:'row',alignItems:'flex-end',gap:8,backgroundColor:C.white,borderRadius:17,borderWidth:1,borderColor:C.line,padding:7},chatInput:{flex:1,minHeight:42,maxHeight:110,paddingHorizontal:10,paddingVertical:9,fontSize:13,color:C.ink,textAlign:'auto'},sendButton:{width:40,height:40,borderRadius:13,backgroundColor:C.primary,alignItems:'center',justifyContent:'center'},sendButtonText:{fontSize:23,color:C.white},studentChoices:{flexDirection:'row',flexWrap:'wrap',gap:8,marginTop:12},studentChoice:{paddingHorizontal:12,paddingVertical:9,borderRadius:12,backgroundColor:C.paper,borderWidth:1,borderColor:C.line},studentChoiceActive:{backgroundColor:C.mint,borderColor:C.primary},studentChoiceText:{fontSize:11,color:C.muted,fontWeight:'700'},studentChoiceTextActive:{color:C.primary},profileAvatar:{width:68,height:68,borderRadius:24,backgroundColor:C.mint,alignItems:'center',justifyContent:'center',alignSelf:'center'},profileAvatarText:{fontSize:30,fontWeight:'900',color:C.primary},profileName:{fontSize:19,fontWeight:'900',color:C.ink,textAlign:'center',marginTop:12},profileRole:{fontSize:12,color:C.muted,textAlign:'center',marginTop:4},primaryButton:{backgroundColor:C.primary,borderRadius:14,minHeight:48,alignItems:'center',justifyContent:'center',paddingHorizontal:16,marginTop:10},primaryButtonText:{fontSize:14,fontWeight:'800',color:C.white},loginSafe:{flex:1,backgroundColor:C.primaryDark},loginBody:{flex:1,justifyContent:'space-between'},loginHero:{alignItems:'center',paddingTop:58,paddingBottom:35},loginLogo:{width:76,height:76,borderRadius:26,backgroundColor:'#FFFFFF20',borderWidth:1,borderColor:'#FFFFFF55',alignItems:'center',justifyContent:'center'},loginLogoText:{fontSize:42,color:C.white},loginBrand:{fontSize:13,fontWeight:'900',letterSpacing:2,color:C.white,marginTop:16},loginTitle:{fontSize:23,fontWeight:'900',color:C.white,marginTop:17},loginSub:{fontSize:12,color:'#CDE3DD',marginTop:7},loginPanel:{backgroundColor:C.paper,borderTopLeftRadius:30,borderTopRightRadius:30,padding:24,paddingBottom:35},loginHeading:{fontSize:21,fontWeight:'900',color:C.ink,textAlign:'right'},loginHint:{fontSize:12,color:C.muted,textAlign:'right',marginTop:6,marginBottom:15},fieldWrap:{marginTop:12},fieldLabel:{fontSize:12,fontWeight:'700',color:C.ink,marginBottom:7,textAlign:'right'},field:{height:49,borderRadius:13,backgroundColor:C.white,borderWidth:1,borderColor:C.line,paddingHorizontal:13,color:C.ink,textAlign:'left'},passwordRow:{flexDirection:'row',alignItems:'flex-end',gap:8},showPassword:{paddingHorizontal:8,paddingBottom:15},showPasswordText:{fontSize:11,color:C.primary,fontWeight:'700'},loginError:{fontSize:12,color:C.danger,textAlign:'right',marginTop:10},loginFoot:{fontSize:10,color:C.muted,textAlign:'center',marginTop:17}
});
