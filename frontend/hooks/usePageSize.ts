import AsyncStorage from '@react-native-async-storage/async-storage';
import { useSyncExternalStore } from 'react';

export const PAGE_SIZE_OPTIONS = [10, 20, 50];
const DEFAULT_PAGE_SIZE = 10;
const STORAGE_KEY = 'finchat:pageSize';

// Preferência única para todas as listas paginadas. Fica fora dos componentes porque as listas
// são desmontadas ao trocar de aba e perderiam a escolha.
let pageSize = DEFAULT_PAGE_SIZE;
let chosen = false;
const listeners = new Set<() => void>();

function update(size: number) {
  pageSize = size;
  listeners.forEach((listener) => listener());
}

AsyncStorage.getItem(STORAGE_KEY)
  .then((value) => {
    const saved = Number(value);
    // uma escolha feita antes de a leitura terminar vale mais que o valor salvo
    if (!chosen && PAGE_SIZE_OPTIONS.includes(saved)) update(saved);
  })
  .catch(() => {});

function setPageSize(size: number) {
  chosen = true;
  update(size);
  AsyncStorage.setItem(STORAGE_KEY, String(size)).catch(() => {});
}

function subscribe(listener: () => void) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

const getSnapshot = () => pageSize;

export function usePageSize() {
  return [useSyncExternalStore(subscribe, getSnapshot, getSnapshot), setPageSize] as const;
}
