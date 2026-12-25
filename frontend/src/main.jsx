import React from 'react';
import { createRoot } from 'react-dom/client';
import App from './App.jsx';
import AdminApp from './admin/AdminApp.jsx';
import PortalApp from './portal/PortalApp.jsx';
import './styles.css';

const path = window.location.pathname;
const page = path.startsWith('/admin') ? <AdminApp /> : path.startsWith('/portal') ? <PortalApp /> : <App />;
createRoot(document.getElementById('root')).render(<React.StrictMode>{page}</React.StrictMode>);
