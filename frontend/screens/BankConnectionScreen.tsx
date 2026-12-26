import { useState } from 'react';
import { ScrollView, View } from 'react-native';
import { Text } from 'react-native-paper';
import { CreditCard, Landmark, ReceiptText, Wallet } from 'lucide-react-native';
import { PluggyConnect } from 'react-pluggy-connect';
import BankStatement from '../components/BankStatement';
import EmptyState from '../components/EmptyState';
import ErrorState from '../components/ErrorState';
import LoadingState from '../components/LoadingState';
import Pagination from '../components/Pagination';
import { Button, Tabs } from '../components/ui';
import { makeStyles, useAppTheme } from '../context/ThemeContext';
import { useSnackbar } from '../context/SnackbarContext';
import { useBankConnection } from '../hooks/useBankConnection';
import { useBankStatement } from '../hooks/useBankStatement';
import { ApiError, getConnectToken } from '../services/api';
import { BankAccount } from '../types/bankConnection';
import { formatBRL } from '../utils/formatters';

// Na Pluggy, contas de cartão vêm com type "CREDIT" e o balance é o valor da fatura atual.
const isCreditCard = (account: BankAccount) => account.type.toUpperCase() === 'CREDIT';

function StatCard({ label, value, color, hint }: { label: string; value: string; color: string; hint: string }) {
  const styles = useStyles();
  return (
    <View style={styles.statCard}>
      <Text style={styles.statLabel}>{label}</Text>
      <Text style={[styles.statValue, { color }]}>{value}</Text>
      <Text style={styles.statHint}>{hint}</Text>
    </View>
  );
}

type AccountTab = 'accounts' | 'cards' | 'statement';

function AccountList({ accounts, emptyMessage }: { accounts: BankAccount[]; emptyMessage: string }) {
  const styles = useStyles();
  if (accounts.length === 0) return <EmptyState message={emptyMessage} />;
  return (
    <View style={styles.list}>
      {accounts.map((account) => (
        <AccountRow key={account.id} account={account} />
      ))}
    </View>
  );
}

function AccountRow({ account }: { account: BankAccount }) {
  const styles = useStyles();
  const { colors } = useAppTheme();
  const credit = isCreditCard(account);
  const Icon = credit ? CreditCard : Wallet;

  return (
    <View style={styles.accountCard}>
      <View style={[styles.iconBox, { backgroundColor: credit ? colors.invoiceSoft : colors.primarySoft }]}>
        <Icon size={22} color={credit ? colors.invoice : colors.primary} />
      </View>
      <View style={styles.accountInfo}>
        <Text style={styles.accountName}>{account.name}</Text>
        <Text style={styles.accountKind}>{credit ? 'Cartão de crédito' : 'Conta corrente'}</Text>
      </View>
      <View style={styles.accountValue}>
        <Text style={styles.valueLabel}>{credit ? 'Fatura atual' : 'Saldo disponível'}</Text>
        <Text style={[styles.valueText, { color: credit ? colors.invoice : colors.positive }]}>
          {formatBRL(account.balance)}
        </Text>
      </View>
    </View>
  );
}

export default function BankConnectionScreen() {
  const styles = useStyles();
  const { colors, isDark } = useAppTheme();
  const { showSuccess, showError } = useSnackbar();
  const { connection, isLoading, isError, refetch, connect, sync } = useBankConnection();
  const [connectToken, setConnectToken] = useState<string | null>(null);
  const [tab, setTab] = useState<AccountTab>('accounts');
  const statement = useBankStatement(tab === 'statement');
  const [tokenLoading, setTokenLoading] = useState(false);

  const handleConnectPress = async () => {
    setTokenLoading(true);
    try {
      const token = await getConnectToken();
      setConnectToken(token);
    } catch (error) {
      showError(error instanceof ApiError ? error.message : 'Não foi possível iniciar a conexão com o banco');
    } finally {
      setTokenLoading(false);
    }
  };

  const handleSync = () => {
    sync.mutate(undefined, {
      onSuccess: () => showSuccess('Dados da conta atualizados'),
      onError: (error) => showError(error instanceof ApiError ? error.message : 'Não foi possível sincronizar'),
    });
  };

  if (isLoading) return <LoadingState />;
  if (isError) return <ErrorState message="Não foi possível carregar sua conexão bancária" onRetry={refetch} />;

  const accounts = connection?.accounts.filter((a) => !isCreditCard(a)) ?? [];
  const cards = connection?.accounts.filter(isCreditCard) ?? [];
  const totalBalance = accounts.reduce((sum, a) => sum + a.balance, 0);
  const totalInvoices = cards.reduce((sum, a) => sum + a.balance, 0);

  return (
    <View style={styles.container}>
      <ScrollView contentContainerStyle={styles.content}>
        {!connection ? (
          <>
            <Text style={styles.title}>Minha Conta</Text>
            <View style={styles.emptyWrapper}>
              <EmptyState message="Nenhum banco conectado ainda" />
              <Button onPress={handleConnectPress} loading={tokenLoading} disabled={tokenLoading}>
                Conectar banco
              </Button>
            </View>
          </>
        ) : (
          <>
            <View style={styles.headerRow}>
              <View style={styles.headerInfo}>
                <Text style={styles.title}>Minha Conta</Text>
                <View style={styles.bankRow}>
                  <Text style={styles.bankName}>{connection.bankName}</Text>
                  <View style={styles.badge}>
                    <View style={styles.badgeDot} />
                    <Text style={styles.badgeText}>Conectado</Text>
                  </View>
                  <Text style={styles.lastSync}>
                    {connection.lastSyncAt
                      ? `Última sincronização: ${new Date(connection.lastSyncAt).toLocaleString('pt-BR')}`
                      : 'Ainda não sincronizado'}
                  </Text>
                </View>
              </View>
              <Button variant="secondary" onPress={handleSync} loading={sync.isPending} disabled={sync.isPending}>
                Sincronizar
              </Button>
            </View>

            <View style={styles.statsRow}>
              <StatCard
                label="Saldo em contas"
                value={formatBRL(totalBalance)}
                color={colors.positive}
                hint={`${accounts.length} ${accounts.length === 1 ? 'conta corrente' : 'contas correntes'}`}
              />
              <StatCard
                label="Fatura dos cartões"
                value={formatBRL(totalInvoices)}
                color={colors.invoice}
                hint={`${cards.length} ${cards.length === 1 ? 'cartão de crédito' : 'cartões de crédito'}`}
              />
              <StatCard
                label="Total investido"
                value={formatBRL(connection.totalInvested)}
                color={colors.primary}
                hint="Já com IR e IOF descontados"
              />
            </View>

            <Tabs<AccountTab>
              value={tab}
              onChange={setTab}
              tabs={[
                {
                  value: 'accounts',
                  label: 'Contas',
                  count: accounts.length,
                  icon: (color) => <Landmark size={18} color={color} />,
                },
                {
                  value: 'cards',
                  label: 'Cartões',
                  count: cards.length,
                  icon: (color) => <CreditCard size={18} color={color} />,
                },
                { value: 'statement', label: 'Extrato', icon: (color) => <ReceiptText size={18} color={color} /> },
              ]}
            />

            {tab === 'accounts' && <AccountList accounts={accounts} emptyMessage="Nenhuma conta encontrada" />}
            {tab === 'cards' && <AccountList accounts={cards} emptyMessage="Nenhum cartão de crédito encontrado" />}
            {tab === 'statement' && <BankStatement statement={statement} />}
          </>
        )}

        {connectToken && (
          <PluggyConnect
            connectToken={connectToken}
            theme={isDark ? 'dark' : 'light'}
            onSuccess={(data) => {
              setConnectToken(null);
              connect.mutate(
                { pluggyItemId: data.item.id },
                {
                  onSuccess: () => showSuccess('Banco conectado com sucesso'),
                  onError: (error) =>
                    showError(error instanceof ApiError ? error.message : 'Não foi possível salvar a conexão'),
                },
              );
            }}
            onError={(error) => {
              setConnectToken(null);
              showError(error.message || 'Não foi possível conectar o banco');
            }}
            onClose={() => setConnectToken(null)}
          />
        )}
      </ScrollView>
      {connection && tab === 'statement' && statement.pagination.total > 0 && (
        <Pagination {...statement.pagination} />
      )}
    </View>
  );
}

const useStyles = makeStyles((c) => ({
  container: { flex: 1, backgroundColor: c.bg },
  content: { padding: 36, gap: 24 },
  title: { fontSize: 24, fontWeight: '700', color: c.text },
  emptyWrapper: { alignItems: 'center', gap: 16 },
  headerRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 16 },
  headerInfo: { gap: 8, flexShrink: 1, maxWidth: '100%' },
  bankRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: 10 },
  bankName: { fontSize: 14, fontWeight: '600', color: c.text },
  badge: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    paddingHorizontal: 10,
    paddingVertical: 3,
    borderRadius: 999,
    backgroundColor: c.positiveSoft,
  },
  badgeDot: { width: 7, height: 7, borderRadius: 4, backgroundColor: c.positive },
  badgeText: { fontSize: 12, fontWeight: '600', color: c.text },
  lastSync: { fontSize: 13, color: c.textSecondary, flexShrink: 1 },
  statsRow: { flexDirection: 'row', flexWrap: 'wrap', gap: 16 },
  statCard: {
    flexGrow: 1,
    flexBasis: 220,
    backgroundColor: c.surface,
    borderWidth: 1,
    borderColor: c.border,
    borderRadius: 12,
    padding: 20,
    gap: 6,
  },
  statLabel: { fontSize: 13, fontWeight: '500', color: c.textSecondary },
  statValue: { fontSize: 28, fontWeight: '700' },
  statHint: { fontSize: 12, color: c.textSecondary },
  list: { gap: 12 },
  accountCard: {
    backgroundColor: c.surface,
    borderWidth: 1,
    borderColor: c.border,
    borderRadius: 12,
    paddingVertical: 16,
    paddingHorizontal: 20,
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: 16,
  },
  iconBox: { width: 44, height: 44, borderRadius: 12, alignItems: 'center', justifyContent: 'center' },
  accountInfo: { flexGrow: 1, flexBasis: 160, gap: 2 },
  accountName: { fontSize: 15, fontWeight: '600', color: c.text },
  accountKind: { fontSize: 13, color: c.textSecondary },
  accountValue: { alignItems: 'flex-end', gap: 2 },
  valueLabel: { fontSize: 12, color: c.textSecondary },
  valueText: { fontSize: 20, fontWeight: '700' },
}));
