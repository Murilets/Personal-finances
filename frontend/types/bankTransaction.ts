export type BankTransactionType = 'CREDIT' | 'DEBIT';

export interface BankTransaction {
  id: string;
  bankAccountId: string;
  accountName: string;
  description: string;
  amount: number; // sempre positivo; a direção vem de `type`
  type: BankTransactionType;
  isPending: boolean;
  date: string;
  paymentMethod: string | null;
  counterpartyName: string | null;
}
