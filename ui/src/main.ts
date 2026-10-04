import { Router } from '@mulanjs/mulanjs';
import '@mulanui/mulanui/dist/mulan-ui.css';
import mulanUI from '@mulanui/mulanui';
import Home from './pages/Home.mujs';
import About from './pages/About.mujs';
import Header from './components/Header.mujs';
import './style.css';

const app = document.getElementById('app');
if (app) {
    app.innerHTML = '<div id="header-mount"></div><div id="router-mount"></div>';
    
    const headerMount = document.getElementById('header-mount');
    if (headerMount) new Header(headerMount).mount();
    
    const routerMount = document.getElementById('router-mount');
    if (routerMount) {
        new Router([
            { path: '/', component: Home },
            { path: '/about', component: About }
        ], routerMount);
    }
    
    // Initialize MulanUI Web Components & Interactions
    if (typeof mulanUI !== 'undefined' && typeof mulanUI.init === 'function') {
        mulanUI.init();
    }
}