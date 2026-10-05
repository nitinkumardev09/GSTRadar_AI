/**
 * PeerReviewsModule.ts
 * Manages CA peer reviews, ratings, and endorsements.
 */

export interface CaReviewItem {
  id: string;
  author: string;
  firm: string;
  rating: number;
  comment: string;
  date: string;
  verifiedFrn?: string;
}

export class PeerReviewsModule {
  public static initialReviews: CaReviewItem[] = [
    {
      id: 'rev-1',
      author: 'CA Rajesh Singhal',
      firm: 'Singhal & Co. (FRN: 008765N)',
      rating: 5,
      comment: 'Replaced manual 2B matching in Excel. Section 16(2)(aa) notices generated in 1 click saved us over ₹3.4L in disallowed ITC for our steel trading client.',
      date: '28-Sep-2026',
      verifiedFrn: '008765N'
    },
    {
      id: 'rev-2',
      author: 'CA Sneha Kulkarni',
      firm: 'Kulkarni & Associates (FRN: 019284W)',
      rating: 5,
      comment: 'Zero Cloud Egress is the killer feature. Our clients are extremely conscious about financial privacy, and GSTRadar complies 100% with DPDP Act 2023.',
      date: '01-Oct-2026',
      verifiedFrn: '019284W'
    },
    {
      id: 'rev-3',
      author: 'CA Vikram Mehta',
      firm: 'Mehta Tax Advisors (FRN: 012399C)',
      rating: 5,
      comment: 'The PDF notice generation with statutory reference under Rule 36(4) makes defaulting suppliers immediately respond and file their GSTR-1 returns.',
      date: '03-Oct-2026',
      verifiedFrn: '012399C'
    }
  ];

  public static renderStars(rating: number): string {
    let stars = '';
    for (let i = 1; i <= 5; i++) {
      if (i <= rating) {
        stars += '<i class="ph-fill ph-star" style="color: #f59e0b;"></i>';
      } else {
        stars += '<i class="ph-bold ph-star" style="color: #cbd5e1;"></i>';
      }
    }
    return stars;
  }
}
