import { useState } from 'react';
import { View } from 'react-native';
import { Text } from 'react-native-paper';
import { ArrowDownLeft, ArrowUpRight } from 'lucide-react-native';
import { makeStyles, useAppTheme } from '../context/ThemeContext';
import { BankStatementState, TypeFilter } from '../hooks/useBankStatement';
import { BankTransaction, BankTransactionType } from '../types/bankTransaction';
import { formatBRL, formatMonthLabel, getCurrentPeriod } from '../utils/formatters';
import MonthYearFilter from './dashboard/MonthYearFilter';
import EmptyState from './EmptyState';
import ErrorState from './ErrorState';
import LoadingState from './LoadingState';
import { Dropdown } from './ui';

const TYPE_OPTIONS: { value: TypeFilter; label: string }[] = [
  { value: 'ALL', label: 'Todas' },
  { value: 'CREDIT', label: 'Entradas' },
  { value: 'DEBIT', label: 'Saídas' },
];

const sumByType = (transactions: BankTransaction[], type: BankTransactionType) =>
  transactions.reduce((sum, t) => (t.type === type ? sum + t.amount : sum), 0);

// o resíduo de ponto flutuante não pode virar "Faltou R$ 0,00"
const roundToCents = (value: number) => Math.round(value * 100) / 100;

function getTotals(transactions: BankTransaction[], openingBalance: number | null) {
  const rdb = transactions.filter((t) => t.isRdb);
  const others = transactions.filter((t) => !t.isRdb);
  const totalIn = sumByType(others, 'CREDIT');
  const totalOut = sumByType(others, 'DEBIT');
  const savedInRdb = roundToCents(sumByType(rdb, 'DEBIT') - sumByType(rdb, 'CREDIT'));
  return {
    totalIn,
    totalOut,
    // aplicações − resgates; null quando não houve movimentação de RDB no mês
    savedInRdb: rdb.length > 0 ? savedInRdb : null,
    // tudo o que havia para usar no mês, antes das saídas
    availableBalance: openingBalance === null ? null : roundToCents(openingBalance + totalIn),
    // o que ficou na conta no fim do mês, contando o que já havia nela antes
    closingBalance:
      openingBalance === null ? null : roundToCents(openingBalance + totalIn - totalOut - savedInRdb),
  };
}

// UTC: o backend grava o dia como meia-noite UTC
const formatDate = (iso: string) => new Date(iso).toLocaleDateString('pt-BR', { timeZone: 'UTC' });

// Alguns bancos mandam "Transferência enviada pelo Pix|NOME"; o nome às vezes só vem ali.
function splitDescription(transaction: BankTransaction) {
  const [title, ...rest] = transaction.description.split('|').map((part) => part.trim());
  return {
    title: title || transaction.description,
    counterparty: transaction.counterpartyName ?? (rest.filter(Boolean).join(' ') || null),
  };
}

function Total({ label, value, color }: { label: string; value: string; color: string }) {
  const styles = useStyles();
  return (
    <View style={styles.total}>
      <Text style={styles.totalLabel}>{label}</Text>
      <Text style={[styles.totalValue, { color }]}>{value}</Text>
    </View>
  );
}

function TransactionRow({ transaction, showAccount }: { transaction: BankTransaction; showAccount: boolean }) {
  const styles = useStyles();
  const { colors } = useAppTheme();
  const credit = transaction.type === 'CREDIT';
  const Icon = credit ? ArrowDownLeft : ArrowUpRight;
  const color = credit ? colors.positive : colors.expense;
  const { title, counterparty } = splitDescription(transaction);
  const details = [
    formatDate(transaction.date),
    counterparty,
    // "OTHER" não informa nada ao usuário
    transaction.paymentMethod === 'OTHER' ? null : transaction.paymentMethod,
    showAccount ? transaction.accountName : null,
  ].filter(Boolean);

  return (
    <View style={styles.row}>
      <View style={[styles.iconBox, { backgroundColor: credit ? colors.positiveSoft : colors.expenseSoft }]}>
        <Icon size={18} color={color} />
      </View>
      <View style={styles.info}>
        <Text style={styles.description}>{title}</Text>
        <Text style={styles.details}>{details.join(' • ')}</Text>
      </View>
      <View style={styles.valueBox}>
        <Text style={[styles.value, { color }]}>
          {credit ? '+' : '-'} {formatBRL(transaction.amount)}
        </Text>
        {transaction.isPending && <Text style={styles.pending}>Pendente</Text>}
      </View>
    </View>
  );
}

export default function BankStatement({ statement }: { statement: BankStatementState }) {
  const styles = useStyles();
  const { colors } = useAppTheme();
  const { transactions, openingBalance, pageItems, period, typeFilter, isLoading, isError, refetch } = statement;

  // a Pluggy oferece até 12 meses de histórico, que cabem no ano atual e no anterior
  const currentYear = getCurrentPeriod().year;
  const [years] = useState([currentYear, currentYear - 1]);

  // os totais são sempre do mês inteiro, sem o filtro de tipo
  const { totalIn, totalOut, availableBalance, savedInRdb, closingBalance } = getTotals(
    transactions,
    openingBalance,
  );
  const showAccount = new Set(transactions.map((t) => t.bankAccountId)).size > 1;

  return (
    <View style={styles.container}>
      <View style={styles.filters}>
        <MonthYearFilter
          value={period}
          years={years}
          onChange={statement.changePeriod}
        />
        <Dropdown
          value={typeFilter}
          options={TYPE_OPTIONS}
          onChange={statement.changeTypeFilter}
          dense
          style={styles.typeField}
        />
      </View>

      {isLoading ? (
        <LoadingState />
      ) : isError ? (
        <ErrorState message="Não foi possível carregar o extrato" onRetry={refetch} />
      ) : (
        <>
          <View style={styles.totals}>
            {openingBalance !== null && (
              <Total label="Saldo anterior" value={formatBRL(openingBalance)} color={colors.text} />
            )}
            <Total label="Entradas" value={formatBRL(totalIn)} color={colors.positive} />
            {availableBalance !== null && (
              <Total label="Saldo total do mês" value={formatBRL(availableBalance)} color={colors.text} />
            )}
            <Total label="Saídas" value={formatBRL(totalOut)} color={colors.expense} />
            {/* aqui e em "Sobrou/Faltou" o rótulo já indica a direção, então o valor vai sem sinal */}
            {savedInRdb !== null && (
              <Total
                label={savedInRdb < 0 ? 'Resgatado do RDB' : 'Guardado no RDB'}
                value={formatBRL(Math.abs(savedInRdb))}
                color={colors.primary}
              />
            )}
            {closingBalance !== null && (
              <Total
                label={closingBalance < 0 ? 'Faltou no mês' : 'Sobrou no mês'}
                value={formatBRL(Math.abs(closingBalance))}
                color={closingBalance < 0 ? colors.expense : colors.positive}
              />
            )}
          </View>

          {pageItems.length === 0 ? (
            <EmptyState message={`Nenhuma movimentação em ${formatMonthLabel(period.year, period.month)}`} />
          ) : (
            <View style={styles.list}>
              {pageItems.map((transaction) => (
                <TransactionRow key={transaction.id} transaction={transaction} showAccount={showAccount} />
              ))}
            </View>
          )}
        </>
      )}
    </View>
  );
}

const useStyles = makeStyles((c) => ({
  container: { gap: 16 },
  filters: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: 8 },
  typeField: { minWidth: 120 },
  totals: { flexDirection: 'row', flexWrap: 'wrap', columnGap: 32, rowGap: 12 },
  total: { gap: 2 },
  totalLabel: { fontSize: 12, color: c.textSecondary },
  totalValue: { fontSize: 18, fontWeight: '700' },
  list: { gap: 8 },
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    paddingVertical: 12,
    paddingHorizontal: 16,
    backgroundColor: c.surface,
    borderWidth: 1,
    borderColor: c.border,
    borderRadius: 12,
  },
  iconBox: { width: 36, height: 36, borderRadius: 10, alignItems: 'center', justifyContent: 'center' },
  info: { flex: 1, gap: 2 },
  description: { fontSize: 14, fontWeight: '600', color: c.text },
  details: { fontSize: 12, color: c.textSecondary },
  valueBox: { alignItems: 'flex-end', gap: 2 },
  value: { fontSize: 15, fontWeight: '700' },
  pending: { fontSize: 12, fontWeight: '600', color: c.warning },
}));
