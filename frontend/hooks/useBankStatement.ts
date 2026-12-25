import { useState } from 'react';
import { BankTransactionType } from '../types/bankTransaction';
import { MonthOption } from '../types/dashboard';
import { getCurrentPeriod } from '../utils/formatters';
import { useBankTransactions } from './useBankTransactions';
import { usePageSize } from './usePageSize';

export type TypeFilter = 'ALL' | BankTransactionType;

// Filtros e paginação do extrato. Fica em um hook, e não em BankStatement, porque a lista
// rola com a tela e a paginação fica no rodapé fixo, fora do ScrollView.
export function useBankStatement(enabled: boolean) {
  const [period, setPeriod] = useState<MonthOption>(getCurrentPeriod);
  const [typeFilter, setTypeFilter] = useState<TypeFilter>('ALL');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = usePageSize();
  const { transactions, openingBalance, isLoading, isError, refetch } = useBankTransactions(period, enabled);

  const filtered = typeFilter === 'ALL' ? transactions : transactions.filter((t) => t.type === typeFilter);
  const currentPage = Math.min(page, Math.max(1, Math.ceil(filtered.length / pageSize)));

  return {
    transactions,
    openingBalance,
    pageItems: filtered.slice((currentPage - 1) * pageSize, currentPage * pageSize),
    isLoading,
    isError,
    refetch,
    period,
    typeFilter,
    changePeriod: (next: MonthOption) => {
      setPeriod(next);
      setPage(1);
    },
    changeTypeFilter: (next: TypeFilter) => {
      setTypeFilter(next);
      setPage(1);
    },
    // props prontas para <Pagination />
    pagination: {
      page: currentPage,
      pageSize,
      total: filtered.length,
      onPageChange: setPage,
      onPageSizeChange: (size: number) => {
        setPageSize(size);
        setPage(1);
      },
    },
  };
}

export type BankStatementState = ReturnType<typeof useBankStatement>;
