/**
 * GSTRadar AI - Universal Camera Service
 * Seamlessly handles Web PWA, Android, and iOS receipt/invoice camera capture
 * Zero-Egress: Images are dispatched directly to local neural OCR worker.
 */

export interface CameraScanResult {
  file?: File;
  dataUrl?: string;
  source: 'web-camera' | 'web-file' | 'native-camera';
}

export async function triggerCameraScan(): Promise<File | null> {
  return new Promise((resolve) => {
    // Check if running inside Capacitor native environment (Android / iOS)
    const isCapacitor = typeof (window as any).Capacitor !== 'undefined';

    if (isCapacitor && (window as any).Capacitor.Plugins?.Camera) {
      const Camera = (window as any).Capacitor.Plugins.Camera;
      Camera.getPhoto({
        quality: 90,
        allowEditing: true,
        resultType: 'uri',
        source: 'CAMERA'
      }).then(async (photo: any) => {
        const response = await fetch(photo.webPath);
        const blob = await response.blob();
        const file = new File([blob], `receipt_${Date.now()}.jpg`, { type: 'image/jpeg' });
        resolve(file);
      }).catch(() => resolve(null));
      return;
    }

    // Fallback: Web PWA & HTML5 environment-facing camera
    const input = document.createElement('input');
    input.type = 'file';
    input.accept = 'image/*';
    input.setAttribute('capture', 'environment'); // Direct back camera on Android & iOS mobile browsers

    input.onchange = (event: any) => {
      const file = event.target.files?.[0] || null;
      resolve(file);
    };

    input.oncancel = () => resolve(null);
    input.click();
  });
}
