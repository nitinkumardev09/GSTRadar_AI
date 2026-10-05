/**
 * GSTRadar AI - Environment Configuration Manager
 * Loads environment variables from .env.development and .env.test.
 * Supports auto-detection of host LAN IP for seamless mobile (iOS/Android) device testing.
 */

export interface AppConfig {
  apiUrl: string;
  ocrUrl: string;
  environment: 'development' | 'test' | 'production';
  isTest: boolean;
  isDevelopment: boolean;
}

const runtimeEnv = typeof window !== 'undefined' ? (window as any) : {};

/**
 * Resolves the appropriate backend host.
 * If accessed on an iOS/Android device via local network IP (e.g. 192.168.x.x),
 * this automatically routes requests to the same machine IP instead of failing on phone's localhost.
 */
function resolveDynamicHost(port: number, path: string, fallback: string): string {
  if (typeof window !== 'undefined' && window.location && window.location.hostname) {
    const host = window.location.hostname;
    if (host !== 'localhost' && host !== '127.0.0.1' && !host.startsWith('10.0.2.2')) {
      return `${window.location.protocol}//${host}:${port}${path}`;
    }
  }
  return fallback;
}

// Development Settings (Default)
export const devConfig: AppConfig = {
  apiUrl: runtimeEnv.GSTRADAR_API_URL || resolveDynamicHost(5000, '/api', 'http://localhost:5000/api'),
  ocrUrl: runtimeEnv.GSTRADAR_OCR_URL || resolveDynamicHost(8000, '/process-ocr', 'http://localhost:8000/process-ocr'),
  environment: 'development',
  isTest: false,
  isDevelopment: true
};

// Test / QA Settings
export const testConfig: AppConfig = {
  apiUrl: runtimeEnv.GSTRADAR_API_URL_TEST || resolveDynamicHost(5001, '/api', 'http://localhost:5001/api'),
  ocrUrl: runtimeEnv.GSTRADAR_OCR_URL_TEST || resolveDynamicHost(8001, '/process-ocr', 'http://localhost:8001/process-ocr'),
  environment: 'test',
  isTest: true,
  isDevelopment: false
};

// Determine active environment based on hostname, window flag, or mode
const isTestMode = 
  runtimeEnv.APP_ENV === 'test' || 
  runtimeEnv.NODE_ENV === 'test' ||
  (typeof window !== 'undefined' && window.location.search.includes('env=test'));

export const currentConfig: AppConfig = isTestMode ? testConfig : devConfig;

export default currentConfig;
