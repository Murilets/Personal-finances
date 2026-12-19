import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import * as api from '../services/api';
import { CreateBankConnectionRequest } from '../types/bankConnection';

export const BANK_CONNECTION_KEY = ['bankConnection'] as const;

export function useBankConnection() {
  const queryClient = useQueryClient();

  const query = useQuery({
    queryKey: BANK_CONNECTION_KEY,
    queryFn: () => api.getBankConnection(),
  });

  const invalidate = () => queryClient.invalidateQueries({ queryKey: BANK_CONNECTION_KEY });

  const connect = useMutation({
    mutationFn: (request: CreateBankConnectionRequest) => api.createBankConnection(request),
    onSuccess: invalidate,
  });

  const sync = useMutation({
    mutationFn: () => api.syncBankConnection(),
    onSuccess: invalidate,
  });

  return {
    connection: query.data ?? null,
    isLoading: query.isLoading,
    isError: query.isError,
    error: query.error as Error | null,
    refetch: query.refetch,
    connect,
    sync,
  };
}
