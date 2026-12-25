import { useEffect, useMemo, useState } from 'react';
import { apiRequest } from './services/api';

const navItems = [['خانه','home'],['درباره ما','about'],['دوره‌ها','courses'],['اساتید','teachers'],['اخبار','news'],['تماس','contact']];
const courses = [
  {id:1,level:'ابتدایی',grades:'پایه اول تا ششم',icon:'✦',color:'mint',desc:'ساختن پایه‌ای محکم برای یادگیری مادام‌العمر و کشف استعدادهای فردی.',features:['تقویت مهارت‌های پایه','فعالیت‌های خلاقانه و گروهی','آموزش متناسب با سن دانش‌آموز']},
  {id:2,level:'متوسطه اول',grades:'پایه هفتم تا نهم',icon:'⌘',color:'violet',desc:'کمک به نوجوانان برای شناخت توانایی‌ها و عبور مطمئن از مسیر رشد.',features:['یادگیری مفهومی دروس','آزمون و بازخورد مستمر','مشاوره و برنامه‌ریزی تحصیلی']},
  {id:3,level:'متوسطه دوم',grades:'پایه دهم تا دوازدهم',icon:'◎',color:'amber',desc:'آمادگی علمی و مهارتی برای انتخاب مسیر تحصیلی و آینده شغلی.',features:['برنامه‌ریزی هدفمند','کلاس‌های تکمیلی','راهنمایی انتخاب رشته و مسیر آینده']}
];
const teachers = [
  {name:'دکتر احمدی',subject:'ریاضیات',experience:'۱۵ سال تجربه',initial:'آ',tone:'blue'},
  {name:'مهندس حسینی',subject:'فیزیک',experience:'۱۲ سال تجربه',initial:'ح',tone:'green'},
  {name:'دکتر محمدی',subject:'شیمی',experience:'۱۸ سال تجربه',initial:'م',tone:'pink'},
  {name:'خانم رضایی',subject:'زبان انگلیسی',experience:'۱۰ سال تجربه',initial:'ر',tone:'gold'}
];
const articles = [
  {tag:'رویداد',date:'۱۵ بهمن ۱۴۰۲',title:'درخشش دانش‌آموزان در مسابقات علمی',desc:'مروری بر تلاش‌ها و دستاوردهای دانش‌آموزان در رویدادهای علمی مدرسه.',icon:'🏆',tone:'blue'},
  {tag:'آموزشی',date:'۱۰ بهمن ۱۴۰۲',title:'توسعه فضای یادگیری علوم',desc:'آشنایی با تجربه‌های آموزشی و فعالیت‌های عملی در فضای یادگیری علوم.',icon:'🔬',tone:'green'},
  {tag:'اطلاعیه',date:'۵ بهمن ۱۴۰۲',title:'اطلاعیه پذیرش و ثبت‌نام',desc:'اطلاعات اولیه درباره فرایند پذیرش و راه‌های ارتباط با مدرسه.',icon:'📚',tone:'violet'}
];
const faqs = [
  ['برای ثبت‌نام چه مراحلی باید طی شود؟','برای دریافت اطلاعات دقیق درباره ظرفیت، مدارک و زمان‌بندی پذیرش، از طریق فرم درخواست مشاوره با مدرسه در ارتباط باشید.'],
  ['آیا امکان بازدید حضوری از مدرسه وجود دارد؟','برای هماهنگی بازدید و آشنایی با محیط آموزشی، با دفتر مدرسه تماس بگیرید.'],
  ['مدرسه چه پایه‌هایی را پوشش می‌دهد؟','در محتوای معرفی فعلی، دوره‌های ابتدایی، متوسطه اول و متوسطه دوم معرفی شده‌اند.']
];

function Icon({children, className=''}) { return <span aria-hidden="true" className={`icon ${className}`}>{children}</span>; }
function SectionHeading({eyebrow,title,description}) { return <div className="section-heading"><span className="eyebrow">{eyebrow}</span><h2>{title}</h2><p>{description}</p></div>; }
function App() {
  const [menuOpen,setMenuOpen] = useState(false);
  const [activeFilter,setActiveFilter] = useState('همه');
  const [faqOpen,setFaqOpen] = useState(0);
  const [modalOpen,setModalOpen] = useState(false);
  const [form,setForm] = useState({name:'',email:'',message:''});
  const [formState,setFormState] = useState('idle');
  const [formError,setFormError] = useState('');
  const [mobileScrolled,setMobileScrolled] = useState(false);
  const filteredCourses = useMemo(()=>activeFilter==='همه'?courses:courses.filter(c=>c.level===activeFilter),[activeFilter]);

  useEffect(()=>{
    const onScroll=()=>setMobileScrolled(window.scrollY>24);
    window.addEventListener('scroll',onScroll,{passive:true});
    return ()=>window.removeEventListener('scroll',onScroll);
  },[]);
  useEffect(()=>{
    document.title='مدرسه دانش | آینده را بسازیم';
    const observer=new IntersectionObserver(entries=>entries.forEach(entry=>{if(entry.isIntersecting){entry.target.classList.add('visible');observer.unobserve(entry.target);}}),{threshold:.12});
    document.querySelectorAll('.reveal').forEach(el=>observer.observe(el));
    return ()=>observer.disconnect();
  },[]);
  useEffect(()=>{
    if(!modalOpen)return;
    const onKey=e=>{if(e.key==='Escape')setModalOpen(false);};
    window.addEventListener('keydown',onKey);
    return ()=>window.removeEventListener('keydown',onKey);
  },[modalOpen]);
  const goTo=(id)=>{setMenuOpen(false);document.getElementById(id)?.scrollIntoView({behavior:'smooth'});};
  const submitContact=async(e)=>{e.preventDefault();setFormState('sending');setFormError('');try{await apiRequest('/public/contact',{method:'POST',body:JSON.stringify({fullName:form.name,email:form.email,message:form.message})});setFormState('sent');setForm({name:'',email:'',message:''});}catch(error){setFormState('error');setFormError(error.message||'ارسال پیام انجام نشد. اتصال API را بررسی کنید.');}};

  return <>
    <a className="skip-link" href="#main">رفتن به محتوای اصلی</a>
    <header className={`site-header ${mobileScrolled?'scrolled':''}`}>
      <div className="container nav-wrap">
        <a className="brand" href="#home" aria-label="مدرسه دانش، صفحه اصلی" onClick={()=>setMenuOpen(false)}>
          <span className="brand-mark"><Icon>✳</Icon></span><span><b>مدرسه دانش</b><small>آینده‌سازان فردا</small></span>
        </a>
        <nav id="mobile-navigation" className={`main-nav ${menuOpen?'open':''}`} aria-label="منوی اصلی">
          {navItems.map(([label,id])=><a key={id} href={`#${id}`} onClick={()=>setMenuOpen(false)}>{label}</a>)}
          <button className="mobile-cta" onClick={()=>{setMenuOpen(false);setModalOpen(true);}}>درخواست مشاوره <span>←</span></button>
        </nav>
        <button className="header-cta" onClick={()=>setModalOpen(true)}>درخواست مشاوره <span>←</span></button>
        <button className="menu-toggle" aria-label={menuOpen?'بستن منو':'باز کردن منو'} aria-expanded={menuOpen} aria-controls="mobile-navigation" onClick={()=>setMenuOpen(v=>!v)}><span></span><span></span></button>
      </div>
    </header>

    <main id="main">
      <section className="hero" id="home">
        <div className="hero-grid"></div><div className="hero-orb orb-one"></div><div className="hero-orb orb-two"></div>
        <div className="container hero-content">
          <div className="hero-copy reveal">
            <span className="hero-kicker"><i></i> یادگیری برای زندگی، نه فقط برای امتحان</span>
            <h1>آینده را<br/><em>با دانش</em> بسازیم.</h1>
            <p>هر دانش‌آموز دنیایی از استعداد و فرصت است. در مدرسه دانش، مسیر کشف توانایی‌ها و ساختن آینده‌ای روشن را با هم آغاز می‌کنیم.</p>
            <div className="hero-actions"><button className="btn btn-primary" onClick={()=>goTo('courses')}>کشف دوره‌ها <span>←</span></button><button className="btn btn-ghost" onClick={()=>goTo('about')}><span className="play">▶</span> آشنایی با مدرسه</button></div>
            <div className="hero-proof"><div className="proof-avatars"><span>د</span><span>م</span><span>ن</span><span>+</span></div><div><b>رشد، تجربه و یادگیری</b><small>همراهی در مسیر شکوفایی استعدادها</small></div></div>
          </div>
          <div className="hero-visual reveal">
            <div className="visual-backdrop"></div><div className="visual-card main-visual"><div className="visual-top"><span>فضای یادگیری</span><span className="live-dot">●</span></div><div className="book-art"><div className="book book-a"></div><div className="book book-b"></div><div className="book book-c"></div><div className="sun-art">✦</div></div><div className="visual-caption"><b>کنجکاوی، آغاز یادگیری است.</b><small>امروز یک قدم به فردا نزدیک‌تر شو.</small></div></div>
            <div className="floating-note note-top"><span>✦</span><div><b>یادگیری فعال</b><small>با تجربه و کشف</small></div></div><div className="floating-note note-bottom"><span>✓</span><div><b>رشد فردی</b><small>متناسب با استعدادها</small></div></div>
            <span className="decor-star star-one">✳</span><span className="decor-star star-two">✧</span>
          </div>
        </div>
        <div className="container hero-bottom"><span>مسیر یادگیری از همین‌جا آغاز می‌شود</span><a href="#about" aria-label="رفتن به بخش درباره مدرسه">↓</a><span>۰۱ / ۰۶</span></div>
      </section>

      <section className="stats-strip" aria-label="آمار مدرسه"><div className="container stats-grid"><div><b>+۱۲۰۰</b><span>دانش‌آموز</span></div><div><b>+۵۰</b><span>عضو کادر آموزشی</span></div><div><b>۲۵</b><span>سال تجربه آموزشی</span></div><div><b>۹۸٪</b><span>شاخص موفقیت اعلام‌شده</span></div></div></section>

      <section className="section about-section" id="about"><div className="container about-layout"><div className="about-art reveal"><div className="about-image"><div className="sun-window"></div><div className="plant plant-one">♧</div><div className="plant plant-two">♧</div><div className="desk"></div><div className="open-book">⌁</div></div><div className="experience-card"><b>۲۵+</b><span>سال همراهی<br/>با مسیر آموزش</span></div><span className="about-stamp">دانش<br/>برای فردا</span></div><div className="about-copy reveal"><SectionHeading eyebrow="درباره مدرسه دانش" title="مدرسه‌ای برای کشف توانایی‌ها" description="ما باور داریم آموزش باکیفیت، فقط انتقال اطلاعات نیست؛ فرصتی است برای پرسیدن، تجربه‌کردن و پرورش اعتمادبه‌نفس."/><div className="value-list"><div><span className="value-icon mint">✦</span><div><b>یادگیری خلاقانه</b><p>فضایی برای کنجکاوی، تجربه و پرورش تفکر مستقل.</p></div></div><div><span className="value-icon violet">♧</span><div><b>توجه به تفاوت‌های فردی</b><p>دیدن استعداد هر دانش‌آموز و همراهی با مسیر رشد او.</p></div></div><div><span className="value-icon amber">◎</span><div><b>همراهی مربیان</b><p>راهنمایی و بازخورد مستمر در مسیر یادگیری.</p></div></div></div><button className="text-link" onClick={()=>setModalOpen(true)}>گفت‌وگو با مشاور مدرسه <span>←</span></button></div></div></section>

      <section className="section courses-section" id="courses"><div className="container"><SectionHeading eyebrow="مسیرهای آموزشی" title="هر مقطع، یک فرصت تازه" description="برنامه‌های آموزشی متناسب با مرحله رشد دانش‌آموزان؛ از پایه‌ریزی مهارت‌ها تا آماده‌شدن برای آینده."/><div className="course-filters" role="group" aria-label="فیلتر مقاطع آموزشی">{['همه','ابتدایی','متوسطه اول','متوسطه دوم'].map(f=><button key={f} className={activeFilter===f?'active':''} onClick={()=>setActiveFilter(f)}>{f}</button>)}</div><div className="course-grid">{filteredCourses.map((course,i)=><article className={`course-card reveal ${course.color}`} key={course.id}><div className="course-card-head"><span className="course-icon">{course.icon}</span><span className="course-number">۰{i+1}</span></div><span className="course-grade">{course.grades}</span><h3>دوره {course.level}</h3><p>{course.desc}</p><ul>{course.features.map(f=><li key={f}><span>✓</span>{f}</li>)}</ul><button className="course-link" onClick={()=>setModalOpen(true)}>دریافت اطلاعات <span>←</span></button></article>)}</div></div></section>

      <section className="section teachers-section" id="teachers"><div className="container"><div className="teachers-heading"><SectionHeading eyebrow="تیم آموزشی" title="همراهانی برای مسیر رشد" description="آموزش باکیفیت، با حضور معلمانی آگاه، همراه و الهام‌بخش معنا پیدا می‌کند."/><a className="text-link desktop-only" href="#contact">ارتباط با مدرسه <span>←</span></a></div><div className="teacher-grid">{teachers.map(t=><article className="teacher-card reveal" key={t.name}><div className={`teacher-avatar ${t.tone}`}><span>{t.initial}</span><i>✦</i></div><div className="teacher-info"><h3>{t.name}</h3><span>{t.subject}</span><p>{t.experience}</p></div><span className="teacher-arrow">↙</span></article>)}</div><p className="data-note">اطلاعات و سوابق نمایش‌داده‌شده نمونه اولیه هستند و پیش از انتشار باید با اطلاعات تأییدشده مدرسه جایگزین شوند.</p></div></section>

      <section className="quote-band"><div className="container quote-inner"><span className="quote-mark">“</span><blockquote>هدف آموزش، پرکردن ذهن‌ها نیست؛<br/><em>روشن‌کردن چراغ کنجکاوی است.</em></blockquote><span className="quote-line"></span><small>نگاه ما به یادگیری</small></div></section>

      <section className="section news-section" id="news"><div className="container"><SectionHeading eyebrow="از مدرسه چه خبر؟" title="تازه‌ها و روایت‌های دانش" description="رویدادها، اطلاعیه‌ها و اتفاق‌هایی که بخشی از زندگی آموزشی ما هستند."/><div className="news-grid">{articles.map(a=><article className="news-card reveal" key={a.title}><div className={`news-art ${a.tone}`}><span>{a.icon}</span><small>{a.tag}</small></div><div className="news-content"><time>{a.date}</time><h3>{a.title}</h3><p>{a.desc}</p><a href="#contact" className="text-link">اطلاعات بیشتر <span>←</span></a></div></article>)}</div></div></section>

      <section className="faq-section section"><div className="container faq-layout"><div className="faq-intro reveal"><SectionHeading eyebrow="پرسش‌های متداول" title="پاسخ پرسش‌های شما" description="اگر پاسخ پرسش خود را پیدا نکردید، با ما در ارتباط باشید؛ خوشحال می‌شویم راهنمایی‌تان کنیم."/><button className="btn btn-primary" onClick={()=>goTo('contact')}>پرسش از مدرسه <span>←</span></button></div><div className="faq-list reveal">{faqs.map(([q,a],i)=><div className={`faq-item ${faqOpen===i?'expanded':''}`} key={q}><button aria-expanded={faqOpen===i} onClick={()=>setFaqOpen(faqOpen===i?-1:i)}><span>{q}</span><i>{faqOpen===i?'−':'+'}</i></button>{faqOpen===i&&<p>{a}</p>}</div>)}</div></div></section>

      <section className="contact-section section" id="contact"><div className="container contact-layout"><div className="contact-copy reveal"><SectionHeading eyebrow="در کنار شما هستیم" title="بیایید درباره آینده گفت‌وگو کنیم" description="برای دریافت اطلاعات بیشتر درباره دوره‌ها، شرایط پذیرش یا هماهنگی بازدید، پیام خود را برای ما بفرستید."/><div className="contact-details"><a href="tel:02112345678"><span>☎</span><div><small>تلفن مدرسه</small><b dir="ltr">۰۲۱-۱۲۳۴۵۶۷۸</b></div></a><a href="mailto:info@daneshschool.ir"><span>✉</span><div><small>پست الکترونیکی</small><b>info@daneshschool.ir</b></div></a><div><span>⌖</span><div><small>نشانی</small><b>تهران، خیابان ولیعصر، پلاک ۱۲۳</b></div></div></div></div><form className="contact-form reveal" onSubmit={submitContact}><div className="form-heading"><span>✳</span><div><h3>پیام شما</h3><p>فیلدهای ستاره‌دار الزامی هستند.</p></div></div><label>نام و نام خانوادگی <sup>*</sup><input required minLength="2" value={form.name} onChange={e=>setForm({...form,name:e.target.value})} placeholder="نام شما" autoComplete="name"/></label><label>ایمیل <sup>*</sup><input required type="email" value={form.email} onChange={e=>setForm({...form,email:e.target.value})} placeholder="example@email.com" autoComplete="email" dir="ltr"/></label><label>پیام شما <sup>*</sup><textarea required minLength="10" rows="4" value={form.message} onChange={e=>setForm({...form,message:e.target.value})} placeholder="چطور می‌توانیم راهنمایی‌تان کنیم؟"/></label><button className="btn btn-primary submit-btn" type="submit">{formState==='sending'?'در حال ارسال…':formState==='sent'?'پیام ثبت شد':'ثبت پیام'} <span>←</span></button>{formState==='sent'&&<p className="form-notice" role="status">پیام شما با موفقیت در سامانه مدرسه ثبت شد.</p>}{formError&&<p className="form-notice" role="alert">{formError}</p>}</form></div></section>

      <section className="final-cta"><div className="container final-cta-inner"><div><span>قدم اول، یک گفت‌وگوست</span><h2>برای ساختن فردایی روشن آماده‌اید؟</h2></div><button className="btn btn-light" onClick={()=>setModalOpen(true)}>درخواست مشاوره <span>←</span></button><div className="cta-spark">✳</div></div></section>
    </main>

    <footer className="site-footer"><div className="container footer-main"><div className="footer-brand"><a className="brand" href="#home"><span className="brand-mark"><Icon>✳</Icon></span><span><b>مدرسه دانش</b><small>آینده‌سازان فردا</small></span></a><p>یادگیری، فرصتی برای کشف استعدادها و ساختن آینده‌ای بهتر است.</p></div><div><h4>دسترسی سریع</h4>{navItems.slice(0,4).map(([label,id])=><a key={id} href={`#${id}`}>{label}</a>)}</div><div><h4>ارتباط با ما</h4><a href="tel:02112345678">۰۲۱-۱۲۳۴۵۶۷۸</a><a href="mailto:info@daneshschool.ir">info@daneshschool.ir</a><a href="#contact">فرم تماس</a></div><div className="footer-social"><h4>ما را دنبال کنید</h4><div><a href="#contact" aria-label="اینستاگرام">◎</a><a href="#contact" aria-label="تلگرام">➤</a><a href="#contact" aria-label="واتساپ">◉</a></div><small>نشانی شبکه‌های اجتماعی پس از تأیید درج شود.</small></div></div><div className="container footer-bottom"><span>© تمامی حقوق برای مدرسه دانش محفوظ است.</span><a href="#home">بازگشت به بالا ↑</a></div></footer>

    {modalOpen&&<div className="modal-backdrop" role="presentation" onMouseDown={e=>{if(e.target===e.currentTarget)setModalOpen(false);}}><section className="request-modal" role="dialog" aria-modal="true" aria-labelledby="modal-title"><button className="modal-close" onClick={()=>setModalOpen(false)} aria-label="بستن">×</button><span className="modal-icon">✳</span><h2 id="modal-title">درخواست مشاوره</h2><p>برای هماهنگی و دریافت اطلاعات بیشتر، از طریق راه‌های ارتباطی زیر با مدرسه تماس بگیرید.</p><a href="tel:02112345678" className="btn btn-primary">تماس با مدرسه <span>←</span></a><a href="mailto:info@daneshschool.ir" className="modal-email">info@daneshschool.ir</a></section></div>}
    <button className="back-top" onClick={()=>window.scrollTo({top:0,behavior:'smooth'})} aria-label="بازگشت به بالای صفحه">↑</button>
  </>;
}
export default App;
