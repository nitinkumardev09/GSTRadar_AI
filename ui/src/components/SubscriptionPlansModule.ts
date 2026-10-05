/**
 * SubscriptionPlansModule.ts
 * Manages CA Station subscription tiers, quotas, and Razorpay payment triggers.
 */

import { PaymentService } from '../services/paymentService';

export interface PlanTierInfo {
  id: string;
  name: string;
  badge: string;
  priceMonthly: number;
  priceFormatted: string;
  scansQuota: number;
  clientCap: string;
  isPopular?: boolean;
  features: string[];
}

export class SubscriptionPlansModule {
  public static plans: PlanTierInfo[] = [
    {
      id: 'SOLO_PRACTICE',
      name: 'Solo CA Practice',
      badge: 'Starter',
      priceMonthly: 1999,
      priceFormatted: '₹1,999 / mo',
      scansQuota: 500,
      clientCap: 'Up to 25 Taxpayers',
      features: [
        '500 Local PaddleOCR Ingestions',
        'Section 16(2)(aa) 1-Click Engine',
        'Printable PDF Notice Generation',
        'Email Defect Notices',
        'PostgreSQL 16 Local DB'
      ]
    },
    {
      id: 'FIRM_PRO',
      name: 'Firm Pro Plan',
      badge: 'Flagship Partner',
      priceMonthly: 4999,
      priceFormatted: '₹4,999 / mo',
      scansQuota: 2500,
      clientCap: 'Unlimited Clients',
      isPopular: true,
      features: [
        '2,500 High-Speed Ingestions',
        'Batch PDF Notice Generation',
        'Direct CA Email Dispatch',
        'Multi-Partner ICAI Session',
        'Audit Trail with DPDP Act Seals',
        'Priority Phone & Remote Support'
      ]
    },
    {
      id: 'ENTERPRISE_NETWORK',
      name: 'Enterprise Network',
      badge: 'Multi-Branch',
      priceMonthly: 9999,
      priceFormatted: '₹9,999 / mo',
      scansQuota: 10000,
      clientCap: 'Unlimited Across All Branches',
      features: [
        '10,000 High-Speed Ingestions',
        'Custom Letterhead with ICAI FRN',
        'Automated Monthly Client Digests',
        'Custom Statutory Disclaimers',
        'Dedicated CA Technical Specialist'
      ]
    }
  ];

  public static async initiateUpgrade(
    plan: PlanTierInfo,
    userEmail: string,
    firmName: string,
    onSuccess: (paymentId: string) => void,
    onFailure: (err: any) => void
  ) {
    try {
      await PaymentService.startCheckout({
        planTier: plan.id,
        amount: plan.priceMonthly,
        email: userEmail,
        firmName,
        onSuccess: (res: any) => {
          onSuccess(res?.razorpay_payment_id || 'pay_simulated_success');
        },
        onFailure: (err: any) => {
          onFailure(err || new Error('Payment was cancelled or failed.'));
        }
      });
    } catch (err: any) {
      onFailure(err);
    }
  }
}
