import { createNativeStackNavigator } from '@react-navigation/native-stack';
import BankConnectionScreen from '../screens/BankConnectionScreen';
import CategoriesScreen from '../screens/CategoriesScreen';
import ChatScreen from '../screens/ChatScreen';
import DashboardScreen from '../screens/DashboardScreen';
import ExpensesScreen from '../screens/ExpensesScreen';
import { RootStackParamList } from './types';

const Stack = createNativeStackNavigator<RootStackParamList>();

export default function RootNavigator() {
  return (
    <Stack.Navigator initialRouteName="Expenses" screenOptions={{ headerShown: false }}>
      <Stack.Screen name="Expenses" component={ExpensesScreen} />
      <Stack.Screen name="Categories" component={CategoriesScreen} />
      <Stack.Screen name="Dashboard" component={DashboardScreen} />
      <Stack.Screen name="Chat" component={ChatScreen} />
      <Stack.Screen name="MinhaConta" component={BankConnectionScreen} />
    </Stack.Navigator>
  );
}
