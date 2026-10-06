/**
 * GSTRadar AI - Universal Camera Service
 * Seamlessly handles Web PWA, Android, and iOS receipt/invoice camera capture
 * Zero-Egress: Images are dispatched directly to local neural OCR worker.
 */

export interface CameraScanResult {
  file?: File;
  dataUrl?: string;
  source: 'web-camera' | 'web-file' | 'native-camera' | 'sample-test';
}

/**
 * Start live camera stream on a video element (supports Android/iOS back camera & desktop webcam)
 */
export async function startLiveCamera(videoElement: HTMLVideoElement): Promise<MediaStream | null> {
  try {
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
      console.warn('getUserMedia is not supported on this browser/origin.');
      return null;
    }

    const constraints: MediaStreamConstraints = {
      video: {
        facingMode: { ideal: 'environment' },
        width: { ideal: 1280 },
        height: { ideal: 720 }
      },
      audio: false
    };

    const stream = await navigator.mediaDevices.getUserMedia(constraints);
    videoElement.srcObject = stream;
    await videoElement.play().catch(() => {});
    return stream;
  } catch (err: any) {
    console.warn('Live camera initialization note:', err?.message || err);
    return null;
  }
}

/**
 * Stop all active video tracks on a camera stream
 */
export function stopLiveCamera(stream: MediaStream | null): void {
  if (!stream) return;
  try {
    stream.getTracks().forEach((track) => {
      try {
        track.stop();
      } catch {}
    });
  } catch {}
}

/**
 * Capture high-resolution photo from the live video stream canvas
 */
export async function captureVideoFrame(videoElement: HTMLVideoElement): Promise<File | null> {
  try {
    if (!videoElement || videoElement.readyState < 2) return null;

    const width = videoElement.videoWidth || 1280;
    const height = videoElement.videoHeight || 720;

    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;

    const ctx = canvas.getContext('2d');
    if (!ctx) return null;

    ctx.drawImage(videoElement, 0, 0, width, height);

    return new Promise((resolve) => {
      canvas.toBlob(
        (blob) => {
          if (!blob) {
            resolve(null);
            return;
          }
          const file = new File([blob], `camera_scan_${Date.now()}.jpg`, { type: 'image/jpeg' });
          resolve(file);
        },
        'image/jpeg',
        0.92
      );
    });
  } catch (err) {
    console.warn('Frame capture note:', err);
    return null;
  }
}

/**
 * Load the high-contrast statutory GST sample tax invoice for instant OCR testing
 */
export async function loadSampleInvoiceFile(): Promise<File> {
  const response = await fetch('/sample_test_invoice.jpg');
  if (!response.ok) {
    throw new Error(`Failed to load sample invoice asset (status ${response.status})`);
  }
  const blob = await response.blob();
  return new File([blob], 'sample_tax_invoice_INV_2024_884.jpg', { type: 'image/jpeg' });
}

export async function triggerCameraScan(): Promise<File | null> {
  return new Promise((resolve) => {
    // Check if running inside Capacitor native environment (Android / iOS)
    const isCapacitor = typeof (window as any).Capacitor !== 'undefined';

    if (isCapacitor && (window as any).Capacitor.Plugins?.Camera) {
      const Camera = (window as any).Capacitor.Plugins.Camera;
      Camera.getPhoto({
        quality: 90,
        allowEditing: false,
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

    // Web Fallback: Safely attach to DOM so mobile browsers won't block it
    const input = document.createElement('input');
    input.type = 'file';
    input.accept = 'image/*';
    input.style.position = 'fixed';
    input.style.top = '-9999px';
    input.style.left = '-9999px';
    input.style.opacity = '0';
    document.body.appendChild(input);

    let resolved = false;
    const cleanup = () => {
      try {
        if (input.parentNode) {
          input.parentNode.removeChild(input);
        }
      } catch {}
    };

    input.onchange = (event: any) => {
      if (resolved) return;
      resolved = true;
      const file = event.target.files?.[0] || null;
      cleanup();
      resolve(file);
    };

    // Timeout safety in case user closes picker without selecting
    window.addEventListener(
      'focus',
      () => {
        setTimeout(() => {
          if (!resolved && (!input.files || input.files.length === 0)) {
            // Note: don't immediately resolve null to avoid racing on slow mobile file pickers
          }
        }, 1500);
      },
      { once: true }
    );

    input.click();
  });
}
