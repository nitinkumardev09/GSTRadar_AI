/**
 * ClientsManagerModule.ts
 * Manages Taxpayer Client Portfolios, switching between clients,
 * status calculation (COMPLIANT vs ACTION_REQUIRED), and dropdown state.
 */

export interface TaxpayerClientModel {
  id: string;
  tradeName: string;
  legalName?: string;
  gstin: string;
  pan?: string;
  status: 'COMPLIANT' | 'ACTION_REQUIRED';
  pendingDiscrepancies: number;
  blockedItc: number;
  label?: string;
  badgeColor?: string;
}

export class ClientsManagerModule {
  public static initialClients: TaxpayerClientModel[] = [
    {
      id: 'c1111111-1111-1111-1111-111111111111',
      tradeName: 'Rajesh Trading Co.',
      legalName: 'Rajesh Trading Private Limited',
      gstin: '07AAAAA0000A1Z5',
      pan: 'AAAAA0000A',
      status: 'ACTION_REQUIRED',
      pendingDiscrepancies: 2,
      blockedItc: 49500,
      label: 'Rajesh Trading Co. (07AAAAA0000A1Z5)',
      badgeColor: '#f59e0b'
    },
    {
      id: 'c2222222-2222-2222-2222-222222222222',
      tradeName: 'Gupta Hardware & Plywood',
      legalName: 'Gupta Plywood Private Limited',
      gstin: '07AAACG9281M1ZR',
      pan: 'AAACG9281M',
      status: 'COMPLIANT',
      pendingDiscrepancies: 0,
      blockedItc: 0,
      label: 'Gupta Hardware & Plywood (07AAACG9281M1ZR)',
      badgeColor: '#10b981'
    }
  ];

  public static findClientById(clients: TaxpayerClientModel[], id: string): TaxpayerClientModel | undefined {
    return clients.find(c => c.id === id);
  }

  public static formatClientBadge(client: TaxpayerClientModel): { text: string; className: string } {
    if (client.status === 'COMPLIANT') {
      return { text: 'COMPLIANT', className: 'chip-emerald' };
    }
    return { text: `${client.pendingDiscrepancies} DISCREPANCIES`, className: 'chip-amber' };
  }
}
