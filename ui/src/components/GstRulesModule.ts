/**
 * GstRulesModule.ts
 * Outlines statutory provisions under Section 16(2)(aa) of CGST Act 2017 & Rule 36(4).
 * Used by the Rules workspace view.
 */

export interface StatutoryRuleItem {
  section: string;
  title: string;
  effectiveDate: string;
  mandate: string;
  consequence: string;
  riskRating: 'CRITICAL' | 'HIGH' | 'MEDIUM';
}

export class GstRulesModule {
  public static rules: StatutoryRuleItem[] = [
    {
      section: 'Section 16(2)(aa)',
      title: 'Mandatory GSTR-2B Inward Communication',
      effectiveDate: '01-Jan-2022 (Finance Act 2021)',
      mandate: 'ITC can ONLY be claimed if invoice details are uploaded by the supplier in GSTR-1 and communicated in Form GSTR-2B.',
      consequence: 'Automatic rejection of ITC in GSTR-3B audit. Penal interest @18% p.a. under Section 50(3).',
      riskRating: 'CRITICAL'
    },
    {
      section: 'Rule 36(4)',
      title: 'Restriction on ITC Availment',
      effectiveDate: '01-Jan-2022 (Substituted)',
      mandate: 'No provisional 5% or 10% credit allowed. ITC entitlement is strictly 100% matched to GSTR-2B records.',
      consequence: 'Immediate cash outflow demand under Section 73/74 for excess ITC claims.',
      riskRating: 'CRITICAL'
    },
    {
      section: 'Section 38',
      title: 'Communication of Eligible & Ineligible ITC',
      effectiveDate: '01-Oct-2022 (Finance Act 2022)',
      mandate: 'GSTR-2B classifies inward supplies into eligible ITC and ineligible credit (e.g. defaulting supplier periods).',
      consequence: 'Recipient CA must segregated non-eligible invoices prior to GSTR-3B offset.',
      riskRating: 'HIGH'
    },
    {
      section: 'DPDP Act 2023',
      title: 'Digital Personal Data Protection Compliance',
      effectiveDate: 'Active Standard',
      mandate: 'Financial and identification records must not egress to unverified third-party cloud servers without consent.',
      consequence: 'GSTRadar AI executes all OCR and reconciliation strictly within local CA station memory.',
      riskRating: 'HIGH'
    }
  ];
}
