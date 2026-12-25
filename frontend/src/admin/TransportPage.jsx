import { useEffect, useState } from 'react';
import { apiRequest } from '../services/api';
import './transport.css';

const today = new Date().toISOString().slice(0, 10);
export default function TransportPage({ language = 'fa' }) {
  const fa = language === 'fa';
  const [vehicles,setVehicles] = useState([]), [routes,setRoutes] = useState([]), [students,setStudents] = useState([]), [assignments,setAssignments] = useState([]), [trips,setTrips] = useState([]), [overview,setOverview] = useState(null);
  const [error,setError] = useState(''), [notice,setNotice] = useState('');
  const [vehicle,setVehicle] = useState({plateNumber:'',model:'',capacity:8,notes:''});
  const [route,setRoute] = useState({name:'',direction:'Both',driverName:'',driverPhone:'',vehicleId:'',stops:'ایستگاه اول|07:15|\nایستگاه دوم|07:30|'});
  const [assignment,setAssignment] = useState({studentId:'',routeId:'',stopId:'',direction:'Both',startsOn:today,endsOn:'',notes:''});
  const [trip,setTrip] = useState({routeId:'',tripDate:today,direction:'Pickup',notes:''});
  const [busy,setBusy] = useState(false);
  async function load() {
    try { const [v,r,s,a,t,o] = await Promise.all([apiRequest('/transport/vehicles'),apiRequest('/transport/routes'),apiRequest('/transport/students'),apiRequest('/transport/assignments'),apiRequest('/transport/trips'),apiRequest('/transport/overview')]);
      setVehicles(v); setRoutes(r); setStudents(s); setAssignments(a); setTrips(t); setOverview(o);
      if (!route.vehicleId && v.length) setRoute(x=>({...x,vehicleId:String(v[0].id)}));
      if (!assignment.routeId && r.length) setAssignment(x=>({...x,routeId:String(r[0].id),stopId:String(r[0].stops[0]?.id||'')}));
      if (!trip.routeId && r.length) setTrip(x=>({...x,routeId:String(r[0].id)}));
    } catch(e) { setError(e.message); }
  }
  useEffect(()=>{load();},[]);
  const selectedRoute = routes.find(x=>String(x.id)===String(assignment.routeId));
  async function submit(action,body,reset) { setBusy(true);setError('');setNotice('');try{await apiRequest(`/transport/${action}`,{method:'POST',body:JSON.stringify(body)});reset?.();setNotice(fa?'اطلاعات با موفقیت ثبت شد.':'Saved successfully.');await load();}catch(e){setError(e.message);}finally{setBusy(false);} }
  async function changeTripStatus(id,status){try{await apiRequest(`/transport/trips/${id}/status`,{method:'PATCH',body:JSON.stringify({status})});await load();}catch(e){setError(e.message);}}
  return <main className="transport-page" dir={fa?'rtl':'ltr'}>
    <header className="transport-header"><div><a href="/admin">← {fa?'بازگشت به مدیریت':'Back to admin'}</a><h1>{fa?'مدیریت سرویس مدارس':'School transportation'}</h1><p>{fa?'مدیریت ناوگان، مسیرها، ایستگاه‌ها و سرویس دانش‌آموزان':'Manage fleet, routes, stops and student assignments'}</p></div><button onClick={load}>↻ {fa?'بروزرسانی':'Refresh'}</button></header>
    {error&&<div className="transport-alert error">{error}</div>}{notice&&<div className="transport-alert success">{notice}</div>}
    <section className="transport-stats">{[[fa?'خودروهای فعال':'Active vehicles',overview?.vehicles??'—','🚐'],[fa?'مسیرهای فعال':'Active routes',overview?.routes??'—','🗺️'],[fa?'دانش‌آموزان تخصیص‌یافته':'Assigned students',overview?.assignedStudents??'—','🎒'],[fa?'سفرهای امروز':'Today trips',overview?.todayTrips??'—','🕒']].map(([label,value,icon])=><article key={label}><span>{icon}</span><small>{label}</small><b>{value}</b></article>)}</section>
    <div className="transport-grid">
      <section className="transport-card"><h2>{fa?'ثبت خودروی جدید':'Add vehicle'}</h2><form onSubmit={e=>{e.preventDefault();submit('vehicles',vehicle,()=>setVehicle({plateNumber:'',model:'',capacity:8,notes:''}));}}>
        <label>{fa?'شماره پلاک':'Plate number'}<input required maxLength="30" value={vehicle.plateNumber} onChange={e=>setVehicle({...vehicle,plateNumber:e.target.value})}/></label>
        <label>{fa?'مدل خودرو':'Vehicle model'}<input required value={vehicle.model} onChange={e=>setVehicle({...vehicle,model:e.target.value})}/></label>
        <label>{fa?'ظرفیت نفرات':'Seat capacity'}<input type="number" min="1" max="100" required value={vehicle.capacity} onChange={e=>setVehicle({...vehicle,capacity:Number(e.target.value)})}/></label>
        <label>{fa?'توضیحات':'Notes'}<input value={vehicle.notes} onChange={e=>setVehicle({...vehicle,notes:e.target.value})}/></label><button disabled={busy}>{fa?'ثبت خودرو':'Save vehicle'}</button>
      </form><div className="transport-list">{vehicles.map(v=><div key={v.id}><b>{v.model} · {v.plateNumber}</b><small>{v.capacity} {fa?'نفر ظرفیت':'seats'}</small></div>)}</div></section>
      <section className="transport-card"><h2>{fa?'تعریف مسیر و ایستگاه‌ها':'Create route and stops'}</h2><form onSubmit={e=>{e.preventDefault();const stops=route.stops.split('\n').map((line,i)=>{const [name,pickupTime,address='']=line.split('|').map(x=>x.trim());return{name, pickupTime, address, sequence:i+1};}).filter(x=>x.name);submit('routes',{...route,vehicleId:Number(route.vehicleId),stops},()=>setRoute({name:'',direction:'Both',driverName:'',driverPhone:'',vehicleId:'',stops:''}));}}>
        <label>{fa?'نام مسیر':'Route name'}<input required value={route.name} onChange={e=>setRoute({...route,name:e.target.value})}/></label>
        <label>{fa?'خودرو':'Vehicle'}<select required value={route.vehicleId} onChange={e=>setRoute({...route,vehicleId:e.target.value})}><option value="">{fa?'انتخاب خودرو':'Select vehicle'}</option>{vehicles.map(v=><option key={v.id} value={v.id}>{v.plateNumber} · {v.model}</option>)}</select></label>
        <div className="transport-two"><label>{fa?'نام راننده':'Driver name'}<input required value={route.driverName} onChange={e=>setRoute({...route,driverName:e.target.value})}/></label><label>{fa?'تلفن راننده':'Driver phone'}<input value={route.driverPhone} onChange={e=>setRoute({...route,driverPhone:e.target.value})}/></label></div>
        <label>{fa?'جهت سرویس':'Direction'}<select value={route.direction} onChange={e=>setRoute({...route,direction:e.target.value})}><option value="Both">{fa?'رفت و برگشت':'Both'}</option><option value="Pickup">{fa?'فقط رفت':'Pickup'}</option><option value="Dropoff">{fa?'فقط برگشت':'Dropoff'}</option></select></label>
        <label>{fa?'ایستگاه‌ها (هر خط: نام|ساعت|آدرس)':'Stops (one per line: name|time|address)'}<textarea required rows="4" value={route.stops} onChange={e=>setRoute({...route,stops:e.target.value})}/></label><button disabled={busy||!vehicles.length}>{fa?'ثبت مسیر':'Save route'}</button>
      </form><div className="transport-list">{routes.map(r=><div key={r.id}><b>{r.name} · {r.vehicle}</b><small>{r.driverName} · {r.stops.length} {fa?'ایستگاه':'stops'}</small></div>)}</div></section>
      <section className="transport-card"><h2>{fa?'تخصیص سرویس به دانش‌آموز':'Assign student to route'}</h2><form onSubmit={e=>{e.preventDefault();submit('assignments',{...assignment,studentId:Number(assignment.studentId),routeId:Number(assignment.routeId),stopId:Number(assignment.stopId),endsOn:assignment.endsOn||null},()=>setAssignment(x=>({...x,studentId:'',notes:''})));}}>
        <label>{fa?'دانش‌آموز':'Student'}<select required value={assignment.studentId} onChange={e=>setAssignment({...assignment,studentId:e.target.value})}><option value="">{fa?'انتخاب دانش‌آموز':'Select student'}</option>{students.map(s=><option key={s.id} value={s.id}>{s.name} · {s.studentNumber}</option>)}</select></label>
        <label>{fa?'مسیر':'Route'}<select required value={assignment.routeId} onChange={e=>{const r=routes.find(x=>String(x.id)===e.target.value);setAssignment({...assignment,routeId:e.target.value,stopId:String(r?.stops[0]?.id||'')});}}><option value="">{fa?'انتخاب مسیر':'Select route'}</option>{routes.map(r=><option key={r.id} value={r.id}>{r.name}</option>)}</select></label>
        <label>{fa?'ایستگاه':'Stop'}<select required value={assignment.stopId} onChange={e=>setAssignment({...assignment,stopId:e.target.value})}><option value="">{fa?'انتخاب ایستگاه':'Select stop'}</option>{selectedRoute?.stops.map(s=><option key={s.id} value={s.id}>{s.name} · {s.pickupTime}</option>)}</select></label>
        <div className="transport-two"><label>{fa?'شروع سرویس':'Start date'}<input type="date" required value={assignment.startsOn} onChange={e=>setAssignment({...assignment,startsOn:e.target.value})}/></label><label>{fa?'پایان سرویس':'End date'}<input type="date" min={assignment.startsOn} value={assignment.endsOn} onChange={e=>setAssignment({...assignment,endsOn:e.target.value})}/></label></div>
        <label>{fa?'جهت':'Direction'}<select value={assignment.direction} onChange={e=>setAssignment({...assignment,direction:e.target.value})}><option value="Both">{fa?'رفت و برگشت':'Both'}</option><option value="Pickup">{fa?'رفت':'Pickup'}</option><option value="Dropoff">{fa?'برگشت':'Dropoff'}</option></select></label><button disabled={busy||!students.length||!routes.length}>{fa?'تخصیص سرویس':'Assign'}</button>
      </form><div className="transport-list">{assignments.slice(0,8).map(a=><div key={a.id}><b>{a.student} · {a.route}</b><small>{a.stop} · {a.pickupTime} · {a.status}</small></div>)}</div></section>
      <section className="transport-card"><h2>{fa?'برنامه‌ریزی سفر روزانه':'Schedule daily trip'}</h2><form onSubmit={e=>{e.preventDefault();submit('trips', {...trip,routeId:Number(trip.routeId)},()=>setTrip(x=>({...x,notes:''})));}}>
        <label>{fa?'مسیر':'Route'}<select required value={trip.routeId} onChange={e=>setTrip({...trip,routeId:e.target.value})}><option value="">{fa?'انتخاب مسیر':'Select route'}</option>{routes.map(r=><option key={r.id} value={r.id}>{r.name}</option>)}</select></label>
        <div className="transport-two"><label>{fa?'تاریخ':'Date'}<input type="date" required value={trip.tripDate} onChange={e=>setTrip({...trip,tripDate:e.target.value})}/></label><label>{fa?'جهت':'Direction'}<select value={trip.direction} onChange={e=>setTrip({...trip,direction:e.target.value})}><option value="Pickup">{fa?'رفت':'Pickup'}</option><option value="Dropoff">{fa?'برگشت':'Dropoff'}</option></select></label></div><button disabled={busy||!routes.length}>{fa?'ایجاد سفر':'Create trip'}</button>
      </form><div className="transport-list">{trips.slice(0,10).map(t=><div key={t.id}><b>{t.route} · {t.tripDate} · {t.direction}</b><small>{({Planned:fa?'برنامه‌ریزی‌شده':'Planned',InProgress:fa?'در حال انجام':'In progress',Completed:fa?'تکمیل‌شده':'Completed',Cancelled:fa?'لغوشده':'Cancelled'})[t.status]||t.status}</small><div className="trip-actions">{t.status==='Planned'&&<button onClick={()=>changeTripStatus(t.id,'InProgress')}>{fa?'شروع سفر':'Start'}</button>}{t.status==='InProgress'&&<button onClick={()=>changeTripStatus(t.id,'Completed')}>{fa?'پایان سفر':'Complete'}</button>}</div></div>)}</div></section>
    </div>
    <section className="transport-card transport-full"><h2>{fa?'فهرست تخصیص سرویس‌ها':'Transport assignments'}</h2><div className="transport-table"><table><thead><tr><th>{fa?'دانش‌آموز':'Student'}</th><th>{fa?'مسیر':'Route'}</th><th>{fa?'ایستگاه':'Stop'}</th><th>{fa?'ساعت':'Time'}</th><th>{fa?'شروع':'Start'}</th><th>{fa?'پایان':'End'}</th><th>{fa?'وضعیت':'Status'}</th></tr></thead><tbody>{assignments.map(a=><tr key={a.id}><td>{a.student}</td><td>{a.route}</td><td>{a.stop}</td><td>{a.pickupTime}</td><td>{a.startsOn}</td><td>{a.endsOn||'—'}</td><td>{a.status}</td></tr>)}</tbody></table></div></section>
  </main>;
}
