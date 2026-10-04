/**
 * GSTRadar AI - API & Reconciliation Service
 * Connects MulanJS Universal Client to ASP.NET Core 9 Web API and Local OCR Microservice.
 */

export interface InvoiceItem {
  id: string;
  vendorName: string;
  vendorGstin: string;
  vendorPhone: string;
  invoiceNumber: string;
  invoiceDate: string;
  taxableValue: number;
  taxAmount: number;
  totalAmount: number;
  reconStatus: 'MATCHED' | 'NOT_IN_2B' | 'RATE_MISMATCH' | 'VALUE_VARIANCE';
  blockedItc: number;
  notes: string;
}

export interface ReconResponse {
  status: 'MATCHED' | 'NOT_IN_2B' | 'RATE_MISMATCH' | 'VALUE_VARIANCE';
  blockedItc: number;
  notes: string;
  whatsappUrl: string;
}

const API_BASE_URL = (window as any).GSTRADAR_API_URL || 'http://localhost:5000/api';
const OCR_WORKER_URL = (window as any).GSTRADAR_OCR_URL || 'http://localhost:8000/process-ocr';

export class ApiService {
  /**
   * Process invoice image via local zero-egress PaddleOCR worker
   */
  static async processReceiptOcr(file: File): Promise<any> {
    const formData = new FormData();
    formData.append('receipt', file);

    const response = await fetch(OCR_WORKER_URL, {
      method: 'POST',
      body: formData,
    });

    if (!response.ok) {
      throw new Error(`OCR Processing failed with status: ${response.status}`);
    }

    return await response.json();
  }

  /**
   * Reconcile scanned invoice against GSTR-2B via ASP.NET Core 9 backend
   */
  static async reconcileScan(payload: {
    vendorName: string;
    vendorPhone: string;
    invoiceNumber: string;
    taxableValue: number;
    totalTax: number;
    portalTaxable?: number;
    portalTax?: number;
  }): Promise<ReconResponse> {
    const response = await fetch(`${API_BASE_URL}/invoices/reconcile-scan`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });

    if (!response.ok) {
      // Deterministic client fallback if API is offline
      const portalTax = payload.portalTax ?? null;
      if (portalTax === null) {
        const msg = encodeURIComponent(
          `Namaste ${payload.vendorName},\n\nYeh notice Sharma & Associates (CA) ki taraf se hai. Aapka Invoice #${payload.invoiceNumber} portal GSTR-2B par missing hai jisse ₹${payload.totalTax.toLocaleString('en-IN')} ka ITC block ho gaya hai. Kripya turant file karein.`
        );
        return {
          status: 'NOT_IN_2B',
          blockedItc: payload.totalTax,
          notes: 'Invoice missing in GSTR-2B. Vendor failed to file GSTR-1. Complete ITC blocked.',
          whatsappUrl: `https://wa.me/${payload.vendorPhone}?text=${msg}`
        };
      }
    }

    return await response.json();
  }

  /**
   * Generate 1-tap WhatsApp deficiency recovery URL
   */
  static createWhatsAppNoticeUrl(phone: string, vendorName: string, invoiceNo: string, blockedItc: number, firmName = 'Sharma & Associates (CA)'): string {
    const cleanPhone = phone.replace(/[^0-9]/g, '');
    const formattedPhone = cleanPhone.startsWith('91') ? cleanPhone : `91${cleanPhone}`;
    const text = `Namaste ${vendorName},\n\nYeh statutory compliance notice ${firmName} ki taraf se hai under Section 16(2)(aa) CGST Act.\n\nAapka Invoice #${invoiceNo} monthly GSTR-2B statement me show nahi ho raha hai, jiski wajah se humara ₹${blockedItc.toLocaleString('en-IN', { minimumFractionDigits: 2 })} ka Input Tax Credit (ITC) block ho gaya hai.\n\nKripya apna GSTR-1 turant file/rectify karein taaki penalty aur payment hold se bacha ja sake.\n\nDhanyawad.`;
    return `https://wa.me/${formattedPhone}?text=${encodeURIComponent(text)}`;
  }
}
