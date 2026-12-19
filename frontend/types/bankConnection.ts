export interface BankAccount {
  id: string;
  type: string;
  name: string;
  balance: number;
}

export interface BankConnection {
  id: string;
  bankName: string;
  status: string;
  lastSyncAt: string | null;
  accounts: BankAccount[];
}

export interface CreateBankConnectionRequest {
  pluggyItemId: string;
}
