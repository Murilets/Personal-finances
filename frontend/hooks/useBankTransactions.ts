import { useQuery } from '@tanstack/react-query';
import * as api from '../services/api';
import { MonthOption } from '../types/dashboard';

export const BANK_TRANSACTIONS_KEY = ['bankTransactions'] as const;

export function useBankTransactions(period: MonthOption, enabled = true) {
  const query = useQuery({
    queryKey: [...BANK_TRANSACTIONS_KEY, period.year, period.month],
    queryFn: () => api.getBankTransactions(period),
    enabled,
  });

  return {
    transactions: query.data?.transactions ?? [],
    openingBalance: query.data?.openingBalance ?? null,
    isLoading: query.isLoading,
    isError: query.isError,
    refetch: query.refetch,
  };
}
