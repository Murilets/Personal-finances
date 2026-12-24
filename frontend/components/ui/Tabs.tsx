import { ReactNode } from 'react';
import { Pressable, ScrollView, useWindowDimensions, View } from 'react-native';
import { Text } from 'react-native-paper';
import { makeStyles, useAppTheme } from '../../context/ThemeContext';

export interface TabItem<T extends string> {
  value: T;
  label: string;
  icon?: (color: string) => ReactNode;
  count?: number;
}

export interface TabsProps<T extends string> {
  tabs: TabItem<T>[];
  value: T;
  onChange: (value: T) => void;
}

// Só a barra de abas; quem usa decide o que renderizar para cada `value`.
export default function Tabs<T extends string>({ tabs, value, onChange }: TabsProps<T>) {
  const styles = useStyles();
  const { colors } = useAppTheme();
  // no celular os ícones saem para as abas caberem sem ficar cortadas
  const compact = useWindowDimensions().width < 768;

  return (
    <View style={styles.wrapper}>
      <ScrollView
        horizontal
        showsHorizontalScrollIndicator={false}
        contentContainerStyle={styles.list}
        accessibilityRole="tablist"
      >
        {tabs.map((tab) => {
          const selected = tab.value === value;
          const color = selected ? colors.primary : colors.textSecondary;
          return (
            <Pressable
              key={tab.value}
              onPress={() => onChange(tab.value)}
              accessibilityRole="tab"
              accessibilityState={{ selected }}
              aria-selected={selected}
              style={[styles.tab, compact && styles.tabCompact, selected && styles.tabSelected]}
            >
              {!compact && tab.icon?.(color)}
              <Text style={[styles.label, { color }]}>{tab.label}</Text>
              {tab.count !== undefined && (
                <View style={styles.countChip}>
                  <Text style={styles.countText}>{tab.count}</Text>
                </View>
              )}
            </Pressable>
          );
        })}
      </ScrollView>
    </View>
  );
}

const useStyles = makeStyles((c) => ({
  wrapper: { borderBottomWidth: 1, borderBottomColor: c.border },
  list: { gap: 8 },
  tab: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    paddingVertical: 12,
    paddingHorizontal: 14,
    borderBottomWidth: 2,
    borderBottomColor: 'transparent',
  },
  tabCompact: { gap: 6, paddingHorizontal: 10 },
  tabSelected: { borderBottomColor: c.primary },
  label: { fontSize: 14, fontWeight: '600' },
  countChip: { paddingHorizontal: 8, paddingVertical: 2, borderRadius: 999, backgroundColor: c.track },
  countText: { fontSize: 12, fontWeight: '600', color: c.textSecondary },
}));
