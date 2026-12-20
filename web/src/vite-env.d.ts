/// <reference types="vite/client" />

declare module '*.vue' {
  import type { DefineComponent } from 'vue';
  const component: DefineComponent<
    Record<string, unknown>,
    Record<string, unknown>,
    unknown
  >;
  export default component;
}

declare module 'virtual:pwa-register' {
  export function registerSW(options?: {
    immediate?: boolean
    onNeedRefresh?: () => void
    onOfflineReady?: () => void
  }): (reloadPage?: boolean) => Promise<void>
}

declare const __APP_VERSION__: string;
// Traduction française d'ECharts (dates, infobulles), livrée sans types : on reprend le type attendu par registerLocale,
// qu'ECharts n'exporte pas sous un nom.
declare module 'echarts/i18n/langFR-obj.js' {
  import type { registerLocale } from 'echarts/core'
  const lang: Parameters<typeof registerLocale>[1]
  export default lang
}
