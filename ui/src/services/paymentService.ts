/**
 * GSTRadar AI - Razorpay Payment Gateway Service
 * Integrates Razorpay Checkout SDK for ICAI CA Firm B2B Subscriptions and Surge Packs.
 */

import { apiClient } from './apiClient';

declare global {
  interface Window {
    Razorpay: any;
  }
}

export interface RazorpayOrderData {
  orderId: string;
  amountPaise: number;
  amountRupees: number;
  currency: string;
  keyId: string;
  companyName: string;
  description: string;
  planTier: string;
  firmId?: string;
}

export interface CheckoutOptions {
  planTier: string;
  amount: number;
  partnerName?: string;
  firmName?: string;
  email?: string;
  phone?: string;
  firmId?: string;
  onSuccess?: (res: any) => void;
  onFailure?: (err: any) => void;
}

export class PaymentService {
  private static scriptLoadingPromise: Promise<boolean> | null = null;

  /**
   * Dynamically loads the official Razorpay Checkout SDK script
   */
  static loadRazorpayScript(): Promise<boolean> {
    if (typeof window === 'undefined') return Promise.resolve(false);
    if (window.Razorpay) return Promise.resolve(true);

    if (this.scriptLoadingPromise) return this.scriptLoadingPromise;

    this.scriptLoadingPromise = new Promise((resolve) => {
      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.async = true;
      script.onload = () => resolve(true);
      script.onerror = () => {
        console.warn('Failed to load Razorpay Checkout script from CDN.');
        resolve(false);
      };
      document.body.appendChild(script);
    });

    return this.scriptLoadingPromise;
  }

  /**
   * Fetches public Razorpay configuration from backend
   */
  static async getConfig(): Promise<{ keyId: string; companyName: string; currency: string }> {
    try {
      return await apiClient.get('/payment/config');
    } catch {
      return {
        keyId: 'rzp_test_GSTRadarCA2026',
        companyName: 'GSTRadar AI (ICAI SaaS)',
        currency: 'INR'
      };
    }
  }

  /**
   * Creates a new Razorpay Order on the ASP.NET Core backend
   */
  static async createOrder(planTier: string, amount: number, firmId?: string): Promise<RazorpayOrderData> {
    return await apiClient.post<RazorpayOrderData>('/payment/create-order', {
      planTier,
      amount,
      firmId
    });
  }

  /**
   * Verifies the cryptographic payment signature on the backend and upgrades the subscription
   */
  static async verifyPayment(verificationData: {
    razorpayOrderId: string;
    razorpayPaymentId: string;
    razorpaySignature: string;
    planTier: string;
    firmId?: string;
  }): Promise<any> {
    return await apiClient.post('/payment/verify-payment', verificationData);
  }

  /**
   * Opens the interactive Razorpay Checkout Modal
   */
  static async startCheckout(opts: CheckoutOptions): Promise<void> {
    const isLoaded = await this.loadRazorpayScript();

    try {
      // 1. Create order on ASP.NET Core backend
      const order = await this.createOrder(opts.planTier, opts.amount, opts.firmId);

      // If Razorpay SDK loaded from CDN, open official modal
      if (isLoaded && window.Razorpay) {
        const options = {
          key: order.keyId,
          amount: order.amountPaise,
          currency: order.currency || 'INR',
          name: order.companyName || 'GSTRadar AI',
          description: order.description,
          order_id: order.orderId,
          handler: async (response: {
            razorpay_payment_id: string;
            razorpay_order_id: string;
            razorpay_signature: string;
          }) => {
            try {
              const verifyRes = await PaymentService.verifyPayment({
                razorpayOrderId: response.razorpay_order_id,
                razorpayPaymentId: response.razorpay_payment_id,
                razorpaySignature: response.razorpay_signature,
                planTier: opts.planTier,
                firmId: opts.firmId
              });
              opts.onSuccess?.(verifyRes);
            } catch (verErr: any) {
              opts.onFailure?.(verErr);
            }
          },
          prefill: {
            name: opts.partnerName || 'CA Nitin Sharma',
            email: opts.email || 'sharma.ca@firm.in',
            contact: opts.phone || '+919876543200'
          },
          theme: {
            color: '#0d9488' // GSTRadar Teal
          },
          modal: {
            ondismiss: () => {
              console.log('Razorpay checkout dismissed by user.');
            }
          }
        };

        const rzp = new window.Razorpay(options);
        rzp.open();
        return;
      }

      // 2. High-fidelity developer sandbox simulation (when offline or CDN blocked)
      const confirmed = confirm(
        `[Razorpay Gateway Gateway Simulation]\n\n` +
        `Merchant: ${order.companyName}\n` +
        `Order ID: ${order.orderId}\n` +
        `Plan Tier: ${opts.planTier}\n` +
        `Amount: ₹${opts.amount.toLocaleString('en-IN')}\n\n` +
        `Simulate successful UPI / NetBanking payment authorization?`
      );

      if (confirmed) {
        const simPaymentId = `pay_${Date.now()}`;
        const verifyRes = await PaymentService.verifyPayment({
          razorpayOrderId: order.orderId,
          razorpayPaymentId: simPaymentId,
          razorpaySignature: 'sig_test_sandbox_verified',
          planTier: opts.planTier,
          firmId: opts.firmId
        });
        opts.onSuccess?.(verifyRes);
      }
    } catch (err: any) {
      console.error('Checkout error:', err);
      opts.onFailure?.(err);
    }
  }
}
