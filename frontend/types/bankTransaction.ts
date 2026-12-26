export type BankTransactionType = 'CREDIT' | 'DEBIT';

export interface BankStatement {
  // saldo das contas antes do primeiro dia do mês; null quando o mês é anterior ao histórico guardado
  openingBalance: number | null;
  transactions: BankTransaction[];
}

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
  isRdb: boolean; // aplicação ou resgate de RDB: fica fora de Entradas e Saídas
}
