import { ReactNode, useState } from 'react';
import { Pressable, useWindowDimensions, View } from 'react-native';
import { Menu, Text } from 'react-native-paper';
import { ChevronLeft, ChevronRight } from 'lucide-react-native';
import { FOOTER } from '../constants/layout';
import { makeStyles, useAppTheme } from '../context/ThemeContext';
import { PAGE_SIZE_OPTIONS } from '../hooks/usePageSize';
import { AppMenu } from './ui';

function SquareButton({
  label,
  disabled = false,
  onPress,
  children,
}: {
  label: string;
  disabled?: boolean;
  onPress: () => void;
  children: ReactNode;
}) {
  const styles = useStyles();
  return (
    <Pressable
      onPress={onPress}
      disabled={disabled}
      accessibilityRole="button"
      accessibilityLabel={label}
      style={({ hovered, pressed }: { hovered?: boolean; pressed: boolean }) => [
        styles.button,
        !disabled && (hovered || pressed) && styles.buttonActive,
      ]}
    >
      {children}
    </Pressable>
  );
}

// Rodapé fixo das telas de listagem. Coloque fora do ScrollView, como último filho de uma
// View com flex: 1, para ele ficar sempre visível embaixo da lista.
export default function Pagination({
  page,
  pageSize,
  total,
  onPageChange,
  onPageSizeChange,
}: {
  page: number;
  pageSize: number;
  total: number;
  onPageChange: (page: number) => void;
  onPageSizeChange: (size: number) => void;
}) {
  const styles = useStyles();
  const { colors } = useAppTheme();
  const compact = useWindowDimensions().width < 768;
  const [menuOpen, setMenuOpen] = useState(false);
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const start = total === 0 ? 0 : (page - 1) * pageSize + 1;
  const end = Math.min(page * pageSize, total);
  const isFirst = page <= 1;
  const isLast = page >= totalPages;

  return (
    <View style={[styles.footer, compact && styles.footerCompact]}>
      <Text style={styles.info} numberOfLines={1}>
        Mostrando {start} a {end} de {total} itens
      </Text>
      <View style={styles.controls}>
        {!compact && <Text style={styles.label}>Por página</Text>}
        <AppMenu
          visible={menuOpen}
          onDismiss={() => setMenuOpen(false)}
          mode="flat"
          contentStyle={styles.menu}
          anchor={
            <SquareButton label={`Itens por página: ${pageSize}`} onPress={() => setMenuOpen(true)}>
              <Text style={styles.buttonText}>{pageSize}</Text>
            </SquareButton>
          }
        >
          {PAGE_SIZE_OPTIONS.map((size) => (
            <Menu.Item
              key={size}
              title={String(size)}
              style={[styles.menuItem, size === pageSize && styles.menuItemSelected]}
              contentStyle={styles.menuItemContent}
              titleStyle={[styles.menuItemText, size === pageSize && styles.menuItemTextSelected]}
              onPress={() => {
                onPageSizeChange(size);
                setMenuOpen(false);
              }}
            />
          ))}
        </AppMenu>
        <SquareButton label="Página anterior" disabled={isFirst} onPress={() => onPageChange(page - 1)}>
          <ChevronLeft size={16} color={isFirst ? colors.textDisabled : colors.primary} />
        </SquareButton>
        <SquareButton label="Próxima página" disabled={isLast} onPress={() => onPageChange(page + 1)}>
          <ChevronRight size={16} color={isLast ? colors.textDisabled : colors.primary} />
        </SquareButton>
      </View>
    </View>
  );
}

const useStyles = makeStyles((c) => ({
  footer: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 12,
    paddingTop: FOOTER.paddingTop,
    paddingBottom: FOOTER.paddingBottom,
    paddingHorizontal: 36,
    borderTopWidth: 1,
    borderTopColor: c.border,
    backgroundColor: c.surface,
  },
  footerCompact: { paddingTop: 8, paddingBottom: 8, paddingHorizontal: 16 },
  info: { flexShrink: 1, fontSize: 13, color: c.textSecondary },
  controls: { flexDirection: 'row', alignItems: 'center', gap: 8 },
  label: { fontSize: 13, color: c.textSecondary },
  button: {
    width: FOOTER.contentHeight,
    height: FOOTER.contentHeight,
    borderRadius: 8,
    borderWidth: 1,
    borderColor: c.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  buttonActive: { backgroundColor: c.primarySoft },
  // mesmo visual da lista do Dropdown
  menu: { paddingVertical: 4, borderRadius: 8, borderWidth: 1, borderColor: c.border, backgroundColor: c.surface },
  menuItem: { height: 34, minWidth: 56, maxWidth: 56, paddingHorizontal: 14 },
  menuItemSelected: { backgroundColor: c.primarySoft },
  menuItemContent: { minWidth: 0, maxWidth: undefined, marginLeft: 0 },
  menuItemText: { fontSize: 13, color: c.text },
  menuItemTextSelected: { color: c.primary, fontWeight: '600' },
  buttonText: { fontSize: 13, fontWeight: '600', color: c.primary },
}));
