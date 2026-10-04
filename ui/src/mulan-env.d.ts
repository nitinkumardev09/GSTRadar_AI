declare module '*.mujs' {
    import { MuComponent } from '@mulanjs/mulanjs';
    const component: new (...args: any[]) => MuComponent;
    export default component;
}

declare module '@mulanui/mulanui' {
    const content: any;
    export default content;
    export * from 'mulan-ui';
}