import { useState } from 'react';
import { ScrollView, View } from 'react-native';
import { Text } from 'react-native-paper';
import { PluggyConnect } from 'react-pluggy-connect';
import EmptyState from '../components/EmptyState';
import ErrorState from '../components/ErrorState';
import LoadingState from '../components/LoadingState';
import { Button } from '../components/ui';
import { makeStyles, useAppTheme } from '../context/ThemeContext';
import { useSnackbar } from '../context/SnackbarContext';
import { useBankConnection } from '../hooks/useBankConnection';
import { ApiError, getConnectToken } from '../services/api';
import { formatBRL } from '../utils/formatters';

export default function BankConnectionScreen() {
  const styles = useStyles();
  const { isDark } = useAppTheme();
  const { showSuccess, showError } = useSnackbar();
  const { connection, isLoading, isError, refetch, connect, sync } = useBankConnection();
  const [connectToken, setConnectToken] = useState<string | null>(null);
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
      onSuccess: () => showSuccess('Saldo atualizado'),
      onError: (error) => showError(error instanceof ApiError ? error.message : 'Não foi possível sincronizar'),
    });
  };

  if (isLoading) return <LoadingState />;
  if (isError) return <ErrorState message="Não foi possível carregar sua conexão bancária" onRetry={refetch} />;

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.content}>
      <Text style={styles.title}>Minha Conta</Text>

      {!connection ? (
        <View style={styles.emptyWrapper}>
          <EmptyState message="Nenhum banco conectado ainda" />
          <Button onPress={handleConnectPress} loading={tokenLoading} disabled={tokenLoading}>
            Conectar banco
          </Button>
        </View>
      ) : (
        <View style={styles.connectedWrapper}>
          <View style={styles.headerRow}>
            <Text style={styles.bankName}>{connection.bankName}</Text>
            <Button variant="secondary" onPress={handleSync} loading={sync.isPending} disabled={sync.isPending}>
              Sincronizar
            </Button>
          </View>
          <Text style={styles.lastSync}>
            {connection.lastSyncAt
              ? `Última sincronização: ${new Date(connection.lastSyncAt).toLocaleString('pt-BR')}`
              : 'Ainda não sincronizado'}
          </Text>

          {connection.accounts.map((account) => (
            <View key={account.id} style={styles.accountCard}>
              <Text style={styles.accountName}>{account.name}</Text>
              <Text style={styles.accountBalance}>{formatBRL(account.balance)}</Text>
            </View>
          ))}
        </View>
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
  );
}

const useStyles = makeStyles((c) => ({
  container: { flex: 1, backgroundColor: c.bg },
  content: { padding: 20, gap: 16 },
  title: { fontSize: 22, fontWeight: '700', color: c.text },
  emptyWrapper: { alignItems: 'center', gap: 16 },
  connectedWrapper: { gap: 12 },
  headerRow: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  bankName: { fontSize: 18, fontWeight: '600', color: c.text },
  lastSync: { fontSize: 13, color: c.textSecondary },
  accountCard: {
    backgroundColor: c.surface,
    borderWidth: 1,
    borderColor: c.border,
    borderRadius: 12,
    padding: 16,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  accountName: { fontSize: 15, color: c.text },
  accountBalance: { fontSize: 16, fontWeight: '700', color: c.positive },
}));
