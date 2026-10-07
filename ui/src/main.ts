import { Router } from '@mulanjs/mulanjs';
import '@mulanui/mulanui/dist/mulan-ui.min.css';
import '@fontsource/plus-jakarta-sans/latin.css';
import '@fontsource/jetbrains-mono/latin.css';
import mulanUI from '@mulanui/mulanui';
import Home from './pages/Home.mujs';
import About from './pages/About.mujs';
import './style.css';

const app = document.getElementById('app');
if (app) {
    new Router([
        { path: '/', component: Home },
        { path: '/about', component: About }
    ], app);
    
    // Initialize MulanUI Web Components & Interactions
    if (typeof mulanUI !== 'undefined' && typeof mulanUI.init === 'function') {
        mulanUI.init();
    }
}